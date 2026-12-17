using Godot;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Map;

namespace Aetherwing.Godot.Battle
{
    /// <summary>
    /// 战斗场景入口（对应 Unity 版 BattleSceneBootstrap）：战斗相机 + 地台 + 背景 + BattleDirector。
    ///
    /// 2026-08-04 视觉翻新（用户反馈"绿色草地打怪太丑"）：
    /// ① 地台不再写死草地，按玩家所在地图的 biome 取贴图（雪原打雪地、洞窟打岩地）；
    /// ② 地台改用 battle_ground.gdshader 椭圆淡出，消除"硬边绿色长方形贴在天空上"；
    /// ③ 幕布跟地图走（BiomeLibrary.Backdrop），并压暗去饱和让人物从背景里跳出来；
    /// ④ 相机拉近压低 FOV，把原来占半屏的空地面换成人物。
    /// </summary>
    public partial class BattleSceneBootstrap : Node3D
    {
        /// <summary>地台尺寸：比可视范围大一圈，让淡出带落在画面外，画面内看不到边界。</summary>
        private static readonly Vector2 StageSize = new(40, 28);

        public override void _Ready()
        {
            string mapId = Core.GameManager.Instance?.Session?.Character?.currentMapId;
            MapConfig map = mapId != null && ConfigLoader.Maps.TryGetValue(mapId, out var m) ? m : null;
            string biome = BiomeLibrary.Of(map);

            BuildEnvironment(biome);
            var cam = BuildCamera();
            BuildStage(biome);
            DressStage(biome);
            BuildBackdrop(cam, mapId, biome);

            AddChild(new BattleDirector());
        }

        /// <summary>幕布缺失/洞窟无幕布时露出来的底色，跟地图场景同一套。</summary>
        private static Color SkyColor(string biome) => biome switch
        {
            "snow" => new Color(0.62f, 0.72f, 0.85f),
            "cave" => new Color(0.10f, 0.09f, 0.15f),
            "desert" => new Color(0.72f, 0.6f, 0.42f),
            "city" => new Color(0.42f, 0.46f, 0.62f),
            _ => new Color(0.35f, 0.5f, 0.7f),
        };

        private void BuildEnvironment(string biome)
        {
            // 原来固定深紫，一旦幕布没加载出来整个战斗就是紫底，跟任何生态都不搭
            Color sky = SkyColor(biome);
            var env = new global::Godot.Environment
            {
                BackgroundMode = global::Godot.Environment.BGMode.Color,
                BackgroundColor = sky,
                // 默认 AmbientLightSource=Background 会拿背景色当环境光 → 受光模型偏色，必须显式用 Color
                AmbientLightSource = global::Godot.Environment.AmbientSource.Color,
                AmbientLightColor = Colors.White,
                AmbientLightEnergy = 1f,
            };
            ToonStyle.ApplyAdjustments(env, biome);
            // 战斗画面比地图画面更"近"：地台占了小半屏且是单一色相的大色块，
            // 地图那档 1.35 饱和度在这里会把草地推成荧光绿（用户吐槽的直接来源），压回 1.15。
            env.AdjustmentSaturation = 1.15f;
            env.AdjustmentContrast = 1.08f;
            AddChild(new WorldEnvironment { Environment = env });

            // 平行光：tsm 3D 战斗单位是受光材质；立绘/地台 Unshaded 不受影响
            var sun = new DirectionalLight3D { LightEnergy = 1.1f };
            AddChild(sun);
            sun.RotationDegrees = new Vector3(-50, -30, 0);
        }

        /// <summary>
        /// 战斗相机：原来 (0,7.5,9.5)+fov75 让画面下半屏全是空地面、人物挤在上缘一条窄带里
        /// （一只怪只有 ~170px 高）。拉近压低 + 收窄 fov 后同一套站位占到 220~300px，
        /// 前排脚底刚好停在指令栏上沿。改这三个数就是在改构图，动之前先跑截图测试对一遍。
        /// </summary>
        private Camera3D BuildCamera()
        {
            var cam = new Camera3D { Name = "BattleCamera", Current = true, Fov = 52f };
            AddChild(cam);
            cam.Position = new Vector3(0, 4.5f, 6.6f);
            cam.LookAt(new Vector3(0, 1.9f, 0), Vector3.Up);
            return cam;
        }

        private void BuildStage(string biome)
        {
            var shader = GD.Load<Shader>("res://shaders/battle_ground.gdshader");
            var tex = MapDecorator.LoadTexture(BiomeLibrary.GroundTexture(biome));

            Material stageMat;
            if (shader != null && tex != null)
            {
                var sm = new ShaderMaterial { Shader = shader, RenderPriority = -2 }; // 幕布之上、血环/投影之下
                sm.SetShaderParameter("albedo_tex", tex);
                // 平铺密度按地台尺寸算，保证每格纹理的世界尺寸与地图场景（100m / 10 格）一致
                float span = biome == "city" ? 5.3f : 10f;
                sm.SetShaderParameter("tile", StageSize / span);
                // 远端雾色取当前生态天色提亮，跟幕布的地平线附近同色才看不出接缝
                sm.SetShaderParameter("haze_color", SkyColor(biome).Lerp(Colors.White, 0.55f));
                stageMat = sm;
            }
            else
            {
                // 着色器/贴图任一缺失都回退纯色，至少不是洋红
                stageMat = new StandardMaterial3D
                {
                    AlbedoColor = BiomeLibrary.GroundColor(biome),
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                };
                GD.PrintErr($"[BattleScene] 地台资源缺失（shader={shader != null} tex={tex != null}），回退纯色");
            }

            AddChild(new MeshInstance3D
            {
                Name = "Stage",
                Mesh = new PlaneMesh { Size = StageSize },
                MaterialOverride = stageMat,
            });
        }

        /// <summary>
        /// 场地布景：站位区（|x| 2.6~5.4、z -2.1~1.3）之外摆几株生态对应的树/石/花草。
        /// 光有地台+幕布时，战斗双方之间是一大片空草皮，画面空得像测试场；
        /// 补上中远景剪影后才有"在野外某个角落打起来了"的空间感。
        /// 坐标写死不随机——截图验收要可复现，战斗场地也不需要每次不一样。
        /// 元组：(模型名, x, z, 高度米)
        /// </summary>
        private static (string m, float x, float z, float h)[] StageProps(string biome) => biome switch
        {
            "snow" => new[]
            {
                ("snow/tree_snow_033", -12.5f, -11.0f, 7.0f), ("snow/tree_snow_035", -8.0f, -13.0f, 6.0f),
                ("snow/tree_snow_035", 8.6f, -12.5f, 6.5f),   ("snow/tree_snow_033", 13.0f, -10.5f, 6.0f),
                ("snow/shitou_snow_03", -9.5f, -6.0f, 2.4f),  ("snow/shitou_snow_03", 9.8f, -6.3f, 2.0f),
                ("snow/mogu_snow_02", -7.6f, -2.6f, 1.2f),   ("snow/mogu_snow_02", 7.4f, -2.4f, 1.2f),
            },
            "cave" => new[]
            {
                ("dongxue/shizhu_dongxue_01", -12.5f, -11.0f, 7.5f), ("dongxue/shizhu_dongxue_02", -8.0f, -13.0f, 6.5f),
                ("dongxue/shizhu_dongxue_02", 8.6f, -12.5f, 7.0f),   ("dongxue/shizhu_dongxue_01", 13.0f, -10.5f, 6.0f),
                ("dongxue/shitou_dongxue_z03", -9.5f, -6.0f, 2.6f),  ("dongxue/shitou_dongxue_z03", 9.8f, -6.3f, 2.2f),
                ("dongxue/mogu_dongxue_02", -7.6f, -2.6f, 1.4f),    ("dongxue/mogu_dongxue_02", 7.4f, -2.4f, 1.4f),
            },
            "desert" => new[]
            {
                ("desert/shanshi_desert_01", -12.5f, -11.0f, 6.5f), ("desert/shanshi_desert_10", -8.0f, -13.0f, 5.5f),
                ("desert/shanshi_desert_10", 8.6f, -12.5f, 6.0f),   ("desert/shanshi_desert_01", 13.0f, -10.5f, 5.0f),
                ("desert/huacao_desert_03", -9.5f, -6.0f, 1.8f),    ("desert/huacao_desert_07", 9.8f, -6.3f, 1.6f),
                ("desert/huacao_desert_07", -7.6f, -2.6f, 1.2f),   ("desert/huacao_desert_03", 7.4f, -2.4f, 1.2f),
            },
            "city" => new[]
            {
                ("zhucheng/rongshu_zhucheng_01", -12.5f, -11.0f, 7.5f), ("zhucheng/rongshu_zhucheng_01", 12.0f, -11.5f, 7.0f),
                ("zhucheng/qizi_zhucheng_01", -11.0f, -7.0f, 3.0f),     ("zhucheng/qizi_zhucheng_01", 11.0f, -7.0f, 3.0f),
                ("zhucheng/denglong_zhucheng_01", -9.5f, -4.2f, 2.6f),  ("zhucheng/denglong_zhucheng_01", 9.8f, -4.4f, 2.6f),
                ("zhucheng/huatan_zhucheng_01", -7.4f, -1.4f, 1.6f),   ("zhucheng/huatan_zhucheng_01", 7.2f, -1.2f, 1.6f),
            },
            _ => new[] // village / forest 及其它
            {
                ("tys_dashu_01", -12.5f, -11.0f, 7.5f),        ("taohuashu_jiaowai_D01", -8.0f, -13.0f, 6.5f),
                ("tyz_liushu", 8.6f, -12.5f, 7.0f),            ("tys_dashu_01", 13.0f, -10.5f, 6.5f),
                ("guanmu_daguanshu", -9.5f, -6.0f, 1.9f),      ("guanmu_daguanshu", 9.8f, -6.3f, 1.7f),
                ("shanshi_zhongxing01", -6.4f, -8.2f, 2.2f),   ("shanshi_zhongxing01", 6.6f, -8.4f, 2.0f),
                ("huacao11", -7.6f, -2.6f, 1.0f),             ("huacao12", 7.4f, -2.4f, 1.0f),
            },
        };

        private void DressStage(string biome)
        {
            var shader = GD.Load<Shader>("res://shaders/battle_prop.gdshader");
            var haze = SkyColor(biome).Lerp(Colors.White, 0.55f);

            foreach (var (m, x, z, h) in StageProps(biome))
            {
                string path = $"res://art/environment_q/{m.Replace("/", "_")}.png";
                if (!ResourceLoader.Exists(path))
                {
                    // 还没出 2D 图的物件走地图那套（含 3D 回退），只是吃不到雾
                    MapDecorator.DebugPlace(this, m, x, z, h);
                    continue;
                }

                var tex = ResourceLoader.Load<Texture2D>(path);
                var sprite = SpriteLoader.CreateWorldSprite(this, tex, h);
                sprite.Position = new Vector3(x, 0, z);
                SpriteFootprint.Anchor(sprite, h * 0.91f);
                if (shader == null) continue;

                var mat = new ShaderMaterial { Shader = shader };
                mat.SetShaderParameter("tex", tex);
                mat.SetShaderParameter("haze_color", haze);
                sprite.MaterialOverride = mat;
            }
        }

        private void BuildBackdrop(Camera3D cam, string mapId, string biome)
        {
            string scene = BiomeLibrary.Backdrop(mapId, biome);
            if (scene == null) return; // 洞窟：直接露幽暗背景色，跟地图一致

            var tex = SpriteLoader.Load("Scenes", scene);
            var backdrop = SpriteLoader.CreateCameraBackdrop(cam, tex, 22f);
            if (backdrop == null) return;
            backdrop.RenderPriority = -3;

            // 景深虚化：远景概念图本身又亮又满且跟前景一样锐利，人物立绘会糊在背景里。
            // 着色器缺失时退回纯 Modulate 压暗，至少保留前后景明暗差。
            if (GD.Load<Shader>("res://shaders/backdrop_blur.gdshader") is { } blur)
            {
                var mat = new ShaderMaterial { Shader = blur, RenderPriority = -3 };
                mat.SetShaderParameter("tex", tex);
                backdrop.MaterialOverride = mat;
            }
            else
            {
                backdrop.Modulate = new Color(0.78f, 0.80f, 0.86f);
            }
        }
    }
}
