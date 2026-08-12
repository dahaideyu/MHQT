using System.Collections.Generic;
using Godot;
using Aetherwing.Godot.Map;

namespace Aetherwing.Godot.Data
{
    /// <summary>
    /// 3D 角色模型加载。主管线 = tsm 角色（art/tsm_placeholder/chars，用户拥有完全商业版权）：
    /// 基础 FBX + fbm 贴图回填 + stand/run 动画库挂载（动画 FBX 与模型骨骼同源，直接 AddAnimationLibrary）。
    /// KayKit（art/characters/kaykit，CC0）保留作回退。变身/时装仍走 2D 立绘（SpriteLoader）。
    /// </summary>
    public static class CharacterModels
    {
        // tsm 角色映射（主管线：玩家职业 + 地图 NPC，都走同一套 stand/run 管线）。
        // xiaojiangshi(小僵尸)/shanguiyao(山鬼妖) 是怪物造型，用于 TsmMonsterMap。
        private static readonly Dictionary<string, string> TsmMap = new Dictionary<string, string>
        {
            // 逆命重构 12 角色（六派各一男一女）：男→zhanchi 女→ziyan，待 Q 版专属美术后再细分
            ["app_class_tiewufeng"] = "zhanchi",
            ["app_class_yaoqingsuo"] = "ziyan",
            ["app_class_muxingge"] = "zhanchi",
            ["app_class_chunzhique"] = "ziyan",
            ["app_class_haiguanlan"] = "zhanchi",
            ["app_class_luochaoyin"] = "ziyan",
            ["app_class_fentianjin"] = "zhanchi",
            ["app_class_yanxiaoli"] = "ziyan",
            ["app_class_yanbudong"] = "zhanchi",
            ["app_class_panlingyu"] = "ziyan",
            ["app_class_suanjiuzhang"] = "zhanchi",
            ["app_class_tianxuanji"] = "ziyan",

            // 地图 NPC（ModelLineupTest 阵列质检后指定，人物气质对应角色定位而非严格年龄/性别写实）
            ["app_npc_elder"] = "zhongkui",       // 村长·苏望
            ["app_npc_petkeeper"] = "zhongli",    // 驯灵人·阿芽
            ["app_npc_guard"] = "youren",         // 村口卫兵·铁岩
            ["app_npc_ranger"] = "guihai",        // 游侠·风岚
            ["app_npc_captain"] = "nvzhang",      // 卫队长·凌霜
            ["app_npc_merchant"] = "shiniu",      // 行商·钱小满
            ["app_npc_scholar"] = "qingniannanzi",// 星羽学者·白珩
        };

        // tsm 怪物/宠物映射（战斗 3D 化用；翼滑螟/棘背幼兔/焰尾狐崽保持 2D 萌系立绘）
        private static readonly Dictionary<string, string> TsmMonsterMap = new Dictionary<string, string>
        {
            ["app_mob_shadowscout"] = "xiaojiangshi",   // 蚀影斥候 → 小僵尸
            ["app_mob_shadowraider"] = "xiaojiangshi",  // 蚀影掠夺者 → 小僵尸
            ["app_mob_shadowwarden"] = "shanguiyao",    // 蚀影戍卫 → 山鬼妖
            ["app_mob_mosswolf"] = "shandianlang",      // 苔背狼 → 闪电狼
            ["app_mob_glowmoth"] = "hudie",             // 萤翅蛾(怪) → 蝴蝶
            ["app_mob_rockpup"] = "huanxiong",          // 岩壳幼兽(怪) → 幻熊
            ["app_mob_cloudserpent"] = "long",          // 云纹蛇(怪) → 龙
            ["app_mob_windsprite"] = "xiaoling",        // 风灵涡流 → 小灵
            ["app_sum_rockgolem"] = "shikuilei",        // 召唤物·岩偶 → 石傀儡
            // 出战飞宠（同名生物的宠物版 appearanceId，复用同一模型）
            ["app_pet_windchick"] = "pangniao",         // 风羽雏鸟 → 胖鸟
            ["app_pet_glowmoth"] = "hudie",             // 萤翅蛾(宠)
            ["app_pet_rockpup"] = "huanxiong",          // 岩壳幼兽(宠)
            ["app_pet_cloudserpent"] = "long",          // 云纹小蛇(宠)
        };

        // KayKit 回退映射
        private static readonly Dictionary<string, string> KayMap = new Dictionary<string, string>
        {
            ["app_class_tiewufeng"] = "Knight",
            ["app_class_yaoqingsuo"] = "Rogue_Hooded",
            ["app_class_muxingge"] = "Mage",
            ["app_class_chunzhique"] = "Mage",
            ["app_class_haiguanlan"] = "Mage",
            ["app_class_luochaoyin"] = "Mage",
            ["app_class_fentianjin"] = "Mage",
            ["app_class_yanxiaoli"] = "Rogue_Hooded",
            ["app_class_yanbudong"] = "Knight",
            ["app_class_panlingyu"] = "Mage",
            ["app_class_suanjiuzhang"] = "Barbarian",
            ["app_class_tianxuanji"] = "Mage",
        };

        /// <summary>最近一次 Attach 解析出的待机/移动动画名（tsm 各角色 clip 命名不统一，须动态解析）。</summary>
        public static string LastIdleAnim { get; private set; } = "Idle";
        public static string LastWalkAnim { get; private set; } = "Walking_A";

        /// <summary>
        /// 2.5D 已转正（2026-07-20 用户定调）：默认 Attach/AttachBattle 一律返回 null，
        /// 调用方回退到 SpriteLoader 的 Q 版 2D 立绘（chibi2 批次美术）。
        /// 环境变量 PREFER_3D_MODELS=1 可切回旧的 tsm/KayKit 3D 管线（对比排查用）。
        /// </summary>
        private static readonly bool Prefer2D =
            System.Environment.GetEnvironmentVariable("PREFER_3D_MODELS") != "1";

        private static string TsmModelPath(string name) => $"res://art/tsm_placeholder/chars/{name}/{name}.FBX";

        public static bool Has(string appearanceId) =>
            appearanceId != null &&
            ((TsmMap.TryGetValue(appearanceId, out var t) && ResourceLoader.Exists(TsmModelPath(t))) ||
             (KayMap.TryGetValue(appearanceId, out var k) && ResourceLoader.Exists($"res://art/characters/kaykit/{k}.glb")));

        /// <summary>本次 Attach 用哪套动画名（true=tsm）。由 Attach 设置。</summary>
        public static bool LastAttachIsTsm { get; private set; }

        /// <summary>
        /// 实例化模型挂到 parent（须已入树），按 AABB 高度缩放到 targetHeight、脚底对齐父局部 y=0。
        /// tsm 优先，缺失回退 KayKit；无映射/加载失败返回 null（调用方回退 2D 立绘）。
        /// </summary>
        public static Node3D Attach(Node3D parent, string appearanceId, float targetHeight)
        {
            if (appearanceId == null || Prefer2D) return null;

            // ── tsm 主管线 ──
            if (TsmMap.TryGetValue(appearanceId, out var name) && ResourceLoader.Exists(TsmModelPath(name)))
            {
                var inst = GD.Load<PackedScene>(TsmModelPath(name))?.Instantiate<Node3D>();
                if (inst != null)
                {
                    parent.AddChild(inst);
                    Normalize(inst, targetHeight);
                    // fbm 贴图回填（模型引用的 *_T.tga 在源项目中缺失）；皮肤 alpha 是遮罩，必须不透明
                    MapDecorator.ApplyAlbedo(inst,
                        MapDecorator.LoadTexture($"chars/{name}/{name}.fbm/{name}"));
                    LastIdleAnim = "Idle"; LastWalkAnim = "Walking_A";
                    AttachTsmAnimLibs(inst, name, new[] { "stand", "run" });
                    LastAttachIsTsm = true;
                    return inst;
                }
            }

            // ── KayKit 回退 ──
            if (KayMap.TryGetValue(appearanceId, out var file) &&
                ResourceLoader.Exists($"res://art/characters/kaykit/{file}.glb"))
            {
                var inst = GD.Load<PackedScene>($"res://art/characters/kaykit/{file}.glb")?.Instantiate<Node3D>();
                if (inst == null) return null;
                parent.AddChild(inst);
                Normalize(inst, targetHeight);
                LastIdleAnim = "Idle"; LastWalkAnim = "Walking_A";
                LastAttachIsTsm = false;
                return inst;
            }
            return null;
        }

        /// <summary>
        /// 战斗单位 3D 模型：职业/蚀影怪 → tsm 模型，挂战斗动画集（stand/att01/atted/dead）。
        /// 无映射返回 null（调用方回退 2D 立绘）。
        /// </summary>
        public static Node3D AttachBattle(Node3D parent, string appearanceId, float targetHeight)
        {
            if (Prefer2D) return null;
            string name = null;
            if (appearanceId != null && !TsmMap.TryGetValue(appearanceId, out name))
                TsmMonsterMap.TryGetValue(appearanceId, out name);
            if (name == null || !ResourceLoader.Exists(TsmModelPath(name))) return null;

            var inst = GD.Load<PackedScene>(TsmModelPath(name))?.Instantiate<Node3D>();
            if (inst == null) return null;
            parent.AddChild(inst);
            Normalize(inst, targetHeight);
            MapDecorator.ApplyAlbedo(inst, MapDecorator.LoadTexture($"chars/{name}/{name}.fbm/{name}"));
            AttachTsmAnimLibs(inst, name, new[] { "stand", "att01", "atted", "dead" });
            return inst;
        }

        /// <summary>把指定 clip 的动画 FBX 库挂到模型的 AnimationPlayer（骨骼同源，直接可播）。</summary>
        private static void AttachTsmAnimLibs(Node3D model, string name, string[] clips)
        {
            var ap = FindAnimPlayer(model);
            if (ap == null) return;
            foreach (var clip in clips)
            {
                string path = $"res://art/tsm_placeholder/chars/{name}/Anim/{name}@{clip}.FBX";
                if (!ResourceLoader.Exists(path)) continue;
                var inst = GD.Load<PackedScene>(path)?.Instantiate<Node3D>();
                var srcAp = inst != null ? FindAnimPlayer(inst) : null;
                if (srcAp != null)
                    foreach (var libName in srcAp.GetAnimationLibraryList())
                    {
                        var lib = srcAp.GetAnimationLibrary(libName);
                        ap.AddAnimationLibrary(clip, lib);
                        // 各角色 clip 内动画名不统一(Take 001 / xxx_run 等)，取库内第一个动态解析
                        var names = lib.GetAnimationList();
                        if (names.Count > 0)
                        {
                            if (clip == "stand") LastIdleAnim = $"stand/{names[0]}";
                            else if (clip == "run") LastWalkAnim = $"run/{names[0]}";
                        }
                        break;
                    }
                inst?.QueueFree();
            }
        }

        private static void Normalize(Node3D inst, float targetHeight)
        {
            // 按最大维度归一化（tsm FBX 的 AABB 高度不可靠，按高度归一会爆炸放大，同 bug-046）
            var aabb = ComputeAabb(inst);
            float maxDim = Mathf.Max(aabb.Size.Y, Mathf.Max(aabb.Size.X, aabb.Size.Z));
            if (maxDim > 0.0001f)
            {
                float s = targetHeight / maxDim;
                inst.Scale = Vector3.One * s;
                inst.Position = new Vector3(0, -aabb.Position.Y * s, 0);
            }
        }

        /// <summary>合并所有 MeshInstance3D 的包围盒（相对 root 局部空间，root 须已入树）。</summary>
        private static Aabb ComputeAabb(Node3D root)
        {
            var inv = root.GlobalTransform.AffineInverse();
            Aabb result = default;
            bool first = true;
            foreach (var mi in EnumerateMeshes(root))
            {
                var box = (inv * mi.GlobalTransform) * mi.GetAabb();
                if (first) { result = box; first = false; }
                else result = result.Merge(box);
            }
            return result;
        }

        private static IEnumerable<MeshInstance3D> EnumerateMeshes(Node node)
        {
            if (node is MeshInstance3D mi) yield return mi;
            foreach (var child in node.GetChildren())
                foreach (var m in EnumerateMeshes(child))
                    yield return m;
        }

        public static AnimationPlayer FindAnimPlayer(Node node)
        {
            if (node is AnimationPlayer ap) return ap;
            foreach (var child in node.GetChildren())
            {
                var found = FindAnimPlayer(child);
                if (found != null) return found;
            }
            return null;
        }
    }
}
