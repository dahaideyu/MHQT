using Godot;
using Aetherwing.Godot.Map;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// tsm 角色动画重定向验证：加载 chars/zhanchi 基础模型（fbm 贴图回填），
    /// 把 Anim/zhanchi@run.FBX 的动画库挂到模型的 AnimationPlayer 上播放，
    /// 1.5 秒后截图 user://tsmchar_shot.png（跑步中间帧 ≠ T-pose 即重定向成功）。
    /// 运行：godot --path . scenes/TsmCharTest.tscn
    /// </summary>
    public partial class TsmCharTest : Node3D
    {
        private double _t;
        private bool _shot;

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

            var cam = new Camera3D { Position = new Vector3(0, 1.5f, 4.2f), Current = true };
            AddChild(cam);
            cam.LookAt(new Vector3(0, 1.0f, 0));

            // 基础模型（TSM_CHAR 环境变量可换角色，默认 zhanchi）
            string cn = OS.GetEnvironment("TSM_CHAR");
            if (string.IsNullOrEmpty(cn)) cn = "zhanchi";
            var scene = GD.Load<PackedScene>($"res://art/tsm_placeholder/chars/{cn}/{cn}.FBX");
            if (scene == null) { GD.PrintErr("[TsmChar] 模型加载失败"); GetTree().Quit(1); return; }
            var inst = scene.Instantiate<Node3D>();
            AddChild(inst);
            MapDecorator.NormalizeAndGround(inst, 0, 0, 1.9f, fixMaterials: false);
            MapDecorator.ApplyAlbedo(inst, MapDecorator.LoadTexture($"chars/{cn}/{cn}.fbm/{cn}"));

            var ap = CharPackShowcaseTest.FindAnimPlayer(inst);
            GD.Print("[TsmChar] 模型自带动画: " + (ap == null ? "无 AnimationPlayer" : string.Join(",", ap.GetAnimationList())));

            // 动画重定向：把 @run 的库挂到模型的 AnimationPlayer
            var runScene = GD.Load<PackedScene>($"res://art/tsm_placeholder/chars/{cn}/Anim/{cn}@run.FBX");
            var runInst = runScene?.Instantiate<Node3D>();
            var runAp = runInst != null ? CharPackShowcaseTest.FindAnimPlayer(runInst) : null;
            if (ap != null && runAp != null)
            {
                foreach (var libName in runAp.GetAnimationLibraryList())
                {
                    var lib = runAp.GetAnimationLibrary(libName);
                    var err = ap.AddAnimationLibrary("run_lib", lib);
                    GD.Print($"[TsmChar] 挂动画库 {libName}: {err}; 动画={string.Join(",", lib.GetAnimationList())}");
                    break;
                }
                var anims = ap.GetAnimationList();
                foreach (var a in anims)
                    if (a.Contains("run_lib"))
                    {
                        ap.GetAnimation(a).LoopMode = Animation.LoopModeEnum.Linear;
                        ap.Play(a);
                        GD.Print("[TsmChar] 播放 " + a);
                        break;
                    }
            }
            runInst?.QueueFree();
        }

        public override void _Process(double delta)
        {
            _t += delta;
            if (!_shot && _t >= 1.5)
            {
                _shot = true;
                var img = GetViewport().GetTexture().GetImage();
                var err = img.SavePng("user://tsmchar_shot.png");
                GD.Print($"[TsmChar] 截图保存 (err={err})");
                GetTree().Quit(0);
            }
        }
    }
}
