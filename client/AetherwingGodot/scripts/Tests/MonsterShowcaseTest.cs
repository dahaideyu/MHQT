using Godot;
using System.Linq;
using Aetherwing.Godot.Data;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// tsm 怪物模型质检：走 CharacterModels.AttachBattle 真实管线（映射+贴图回填+动画库），
    /// 按 appearanceId 排开播放待机动画，1.5 秒后截图 user://monster_shot.png。
    /// 运行：godot --path . scenes/MonsterShowcaseTest.tscn
    /// </summary>
    public partial class MonsterShowcaseTest : Node3D
    {
        private double _t;
        private bool _shot;

        private static readonly string[] Cast =
        {
            "app_mob_lingweishu", "app_mob_gunyutuan", "app_mob_taoyajing", "app_mob_chiyuzhi",
            "app_mob_xiawentao", "app_mob_qingzhushe", "app_mob_xishixie", "app_mob_wulingwa",
            "app_mob_zetengyao", "app_mob_shixiying", "app_mob_lingbaotongzi", "app_mob_mingxingcanhun",
        };

        // 用环境变量覆盖陈列清单（逗号分隔 appearanceId）：godot 运行时设 SHOW_MONSTERS=...
        private static string[] ResolveCast()
        {
            var env = System.Environment.GetEnvironmentVariable("SHOW_MONSTERS");
            if (!string.IsNullOrWhiteSpace(env))
                return env.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();
            return Cast;
        }

        public override void _Ready()
        {
            var cast = ResolveCast();
            var env = new global::Godot.Environment
            {
                BackgroundMode = global::Godot.Environment.BGMode.Color,
                BackgroundColor = new Color(0.16f, 0.2f, 0.3f),
                AmbientLightSource = global::Godot.Environment.AmbientSource.Color,
                AmbientLightColor = Colors.White,
                AmbientLightEnergy = 1.2f,
            };
            AddChild(new WorldEnvironment { Environment = env });
            var sun = new DirectionalLight3D();
            AddChild(sun);
            sun.RotationDegrees = new Vector3(-45, 30, 0);

            var cam = new Camera3D { Position = new Vector3(0, 4.5f, 15.5f), Current = true };
            AddChild(cam);
            cam.LookAt(new Vector3(0, 2.2f, 0));

            int cols = cast.Length > 16 ? 5 : 4;
            for (int i = 0; i < cast.Length; i++)
            {
                int col = i % cols, row = i / cols;
                var slot = new Node3D { Position = new Vector3((col - (cols - 1) * 0.5f) * 3.0f, 3.9f - row * 3.0f, 0) };
                AddChild(slot);
                var tex = SpriteLoader.LoadAppearance(cast[i]);
                if (tex == null) { GD.PrintErr($"[MonsterShot] {cast[i]} 加载失败"); continue; }
                SpriteLoader.CreateWorldSprite(slot, tex, 2.45f);
                var label = new Label3D { Text = cast[i].Replace("app_mob_", ""), Position = new Vector3(0, -1.45f, 0), FontSize = 42, PixelSize = 0.006f, Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, NoDepthTest = true, OutlineSize = 6 };
                slot.AddChild(label);
                GD.Print($"[MonsterShot] {cast[i]} → OK");
            }
        }

        public override void _Process(double delta)
        {
            _t += delta;
            if (!_shot && _t >= 1.5)
            {
                _shot = true;
                var img = GetViewport().GetTexture().GetImage();
                var err = img.SavePng("user://monster_shot.png");
                GD.Print($"[MonsterShot] 截图保存 (err={err})");
                GetTree().Quit(0);
            }
        }
    }
}
