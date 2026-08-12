using System.Linq;
using Godot;
using Aetherwing.Godot.Map;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 装饰模型认脸质检：TSM_DIR 环境变量传 tsm_placeholder 子目录名（如 desert），
    /// 把该目录全部 FBX 摆成网格 + 名字标签，2 秒后顶视截图 user://decor_lineup.png。
    /// 运行：godot --path . scenes/DecorLineupTest.tscn
    /// </summary>
    public partial class DecorLineupTest : Node3D
    {
        private double _t;
        private bool _shot;

        public override void _Ready()
        {
            var env = new global::Godot.Environment
            {
                BackgroundMode = global::Godot.Environment.BGMode.Color,
                BackgroundColor = new Color(0.2f, 0.25f, 0.3f),
                AmbientLightSource = global::Godot.Environment.AmbientSource.Color,
                AmbientLightColor = Colors.White,
                AmbientLightEnergy = 1f,
            };
            AddChild(new WorldEnvironment { Environment = env });

            string sub = OS.GetEnvironment("TSM_DIR");
            if (string.IsNullOrEmpty(sub)) sub = "desert";

            string absDir = ProjectSettings.GlobalizePath($"res://art/tsm_placeholder/{sub}");
            var files = System.IO.Directory.GetFiles(absDir, "*.FBX").Select(System.IO.Path.GetFileNameWithoutExtension).OrderBy(x => x).ToList();
            GD.Print($"[DecorLineup] {sub}: {files.Count} 个模型");

            int cols = 7;
            for (int i = 0; i < files.Count; i++)
            {
                float x = (i % cols) * 7f - cols * 3.5f;
                float z = (i / cols) * 7f - 14f;
                MapDecorator.DebugPlace(this, $"{sub}/{files[i]}", x, z, 4f);
                var label = new Label3D
                {
                    Text = files[i], FontSize = 40, PixelSize = 0.008f,
                    Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                    NoDepthTest = true, Shaded = false, OutlineSize = 8,
                    Position = new Vector3(x, 5f, z),
                };
                AddChild(label);
            }

            var cam = new Camera3D { Current = true, Position = new Vector3(0, 34, 20) };
            AddChild(cam);
            cam.LookAt(new Vector3(0, 0, -4));
        }

        public override void _Process(double delta)
        {
            _t += delta;
            if (_shot || _t < 2.0) return;
            _shot = true;
            var img = GetViewport().GetTexture().GetImage();
            var err = img.SavePng("user://decor_lineup.png");
            GD.Print($"[DecorLineup] 截图: {ProjectSettings.GlobalizePath("user://decor_lineup.png")} (err={err})");
            GetTree().Quit(0);
        }
    }
}
