using Godot;
using Aetherwing.Godot.Map;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 通用模型认脸质检：TSM_MODELS 环境变量传逗号分隔的 chars/ 模型名，
    /// 排成两行 + 头顶名字标签 + 播 stand 待机，1.5 秒后截图 user://lineup_shot.png。
    /// 运行：$env:TSM_MODELS="a,b,c"; godot --path . scenes/ModelLineupTest.tscn
    /// </summary>
    public partial class ModelLineupTest : Node3D
    {
        private double _t;
        private bool _shot;

        public override void _Ready()
        {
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

            string models = OS.GetEnvironment("TSM_MODELS");
            if (string.IsNullOrEmpty(models)) { GD.PrintErr("[Lineup] 未设 TSM_MODELS"); GetTree().Quit(1); return; }
            var names = models.Split(',');

            var cam = new Camera3D { Position = new Vector3(0, 2.6f, 9f), Current = true };
            AddChild(cam);
            cam.LookAt(new Vector3(0, 1.2f, 0));

            int perRow = names.Length <= 7 ? names.Length : Mathf.CeilToInt(names.Length / 2f);
            for (int i = 0; i < names.Length; i++)
            {
                string n = names[i].Trim();
                int row = i / perRow, col = i % perRow;
                var slot = new Node3D { Position = new Vector3((col - (perRow - 1) / 2f) * 2.3f, 0, row * -4.5f) };
                AddChild(slot);

                string path = $"res://art/tsm_placeholder/chars/{n}/{n}.FBX";
                var scene = ResourceLoader.Exists(path) ? GD.Load<PackedScene>(path) : null;
                var inst = scene?.Instantiate<Node3D>();
                if (inst == null) { GD.PrintErr($"[Lineup] {n} 加载失败"); continue; }
                slot.AddChild(inst);
                MapDecorator.NormalizeAndGround(inst, 0, 0, 1.9f, fixMaterials: false);
                MapDecorator.ApplyAlbedo(inst, MapDecorator.LoadTexture($"chars/{n}/{n}.fbm/{n}"));

                var ap = CharPackShowcaseTest.FindAnimPlayer(inst);
                var standScene = ResourceLoader.Exists($"res://art/tsm_placeholder/chars/{n}/Anim/{n}@stand.FBX")
                    ? GD.Load<PackedScene>($"res://art/tsm_placeholder/chars/{n}/Anim/{n}@stand.FBX") : null;
                var standInst = standScene?.Instantiate<Node3D>();
                var srcAp = standInst != null ? CharPackShowcaseTest.FindAnimPlayer(standInst) : null;
                if (ap != null && srcAp != null)
                    foreach (var lib in srcAp.GetAnimationLibraryList())
                    {
                        ap.AddAnimationLibrary("stand", srcAp.GetAnimationLibrary(lib));
                        foreach (string a in ap.GetAnimationList())
                            if (a.StartsWith("stand/")) { ap.GetAnimation(a).LoopMode = Animation.LoopModeEnum.Linear; ap.Play(a); break; }
                        break;
                    }
                standInst?.QueueFree();

                var label = new Label3D
                {
                    Text = n, FontSize = 48, PixelSize = 0.007f,
                    Position = new Vector3(0, 2.4f, 0),
                    Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                    NoDepthTest = true, Shaded = false, OutlineSize = 8,
                };
                slot.AddChild(label);
                GD.Print($"[Lineup] {n} OK");
            }
        }

        public override void _Process(double delta)
        {
            _t += delta;
            if (!_shot && _t >= 1.5)
            {
                _shot = true;
                var img = GetViewport().GetTexture().GetImage();
                var err = img.SavePng("user://lineup_shot.png");
                GD.Print($"[Lineup] 截图保存 (err={err})");
                GetTree().Quit(0);
            }
        }
    }
}
