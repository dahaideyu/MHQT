using Godot;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// KayKit CC0 角色包验证：5 个 GLB 排开、各播一个动画，打印 Knight 的完整动画名清单，
    /// 1.5 秒后截图 user://charpack_shot.png（动画中间帧 ≠ T-pose 即证明骨骼动画播放正常）。
    /// 运行：godot --path . scenes/CharPackShowcaseTest.tscn
    /// </summary>
    public partial class CharPackShowcaseTest : Node3D
    {
        private double _t;
        private bool _shot;

        private static readonly (string File, string Anim)[] Cast =
        {
            ("Knight", "Walking_A"),
            ("Barbarian", "Idle"),
            ("Mage", "Spellcast_Raise"),
            ("Rogue", "Idle"),
            ("Rogue_Hooded", "Walking_A"),
        };

        public override void _Ready()
        {
            var env = new global::Godot.Environment
            {
                BackgroundMode = global::Godot.Environment.BGMode.Color,
                BackgroundColor = new Color(0.16f, 0.2f, 0.3f),
                AmbientLightColor = Colors.White,
                AmbientLightEnergy = 1.2f,
            };
            AddChild(new WorldEnvironment { Environment = env });
            var sun = new DirectionalLight3D();
            AddChild(sun);
            sun.RotationDegrees = new Vector3(-45, 30, 0);

            var cam = new Camera3D { Position = new Vector3(0, 1.6f, 5.5f), Current = true };
            AddChild(cam);
            cam.LookAt(new Vector3(0, 0.9f, 0));

            for (int i = 0; i < Cast.Length; i++)
            {
                var scene = GD.Load<PackedScene>($"res://art/characters/kaykit/{Cast[i].File}.glb");
                if (scene == null) { GD.PrintErr($"[CharPack] 加载失败: {Cast[i].File}"); continue; }
                var inst = scene.Instantiate<Node3D>();
                AddChild(inst);
                inst.Position = new Vector3((i - 2) * 1.7f, 0, 0);

                var ap = FindAnimPlayer(inst);
                if (ap == null) { GD.PrintErr($"[CharPack] {Cast[i].File} 无 AnimationPlayer"); continue; }
                if (i == 0)
                    GD.Print($"[CharPack] {Cast[i].File} 动画({ap.GetAnimationList().Length}): " +
                             string.Join(", ", ap.GetAnimationList()));

                string anim = ap.HasAnimation(Cast[i].Anim) ? Cast[i].Anim : ap.GetAnimationList()[0];
                ap.Play(anim);
                GD.Print($"[CharPack] {Cast[i].File} 播放 {anim}");
            }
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

        public override void _Process(double delta)
        {
            _t += delta;
            if (!_shot && _t >= 1.5)
            {
                _shot = true;
                var img = GetViewport().GetTexture().GetImage();
                var err = img.SavePng("user://charpack_shot.png");
                GD.Print($"[CharPack] 截图保存 (err={err})");
                GetTree().Quit(0);
            }
        }
    }
}
