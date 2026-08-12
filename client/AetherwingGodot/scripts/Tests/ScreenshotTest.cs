using Godot;
using Aetherwing.Godot.UI;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 截图自验：窗口模式渲染登录界面，1.5秒后截图到临时目录，供 AI 读图确认 UI 渲染效果。
    /// 运行：godot --path . scenes/ScreenshotTest.tscn --quit-after 200
    /// （非 headless，需要显示驱动）
    /// </summary>
    public partial class ScreenshotTest : Node
    {
        private double _t;
        private bool _shot;
        private const double Delay = 1.5;

        public override void _Ready()
        {
            GD.Print("[ScreenshotTest] 启动，渲染登录界面…");

            var bg = new ColorRect { Color = new Color(0.04f, 0.06f, 0.12f) };
            bg.AnchorRight = 1; bg.AnchorBottom = 1;
            AddChild(bg);

            var ui = new CanvasLayer { Name = "UI" };
            AddChild(ui);
            var root = new Control();
            root.AnchorRight = 1; root.AnchorBottom = 1;
            ui.AddChild(root);

            LoginPanel.Create(root);
        }

        public override void _Process(double delta)
        {
            _t += delta;
            if (!_shot && _t >= Delay)
            {
                _shot = true;
                var img = GetViewport().GetTexture().GetImage();
                string path = "user://login_shot.png";
                var err = img.SavePng(path);
                string real = ProjectSettings.GlobalizePath(path);
                GD.Print($"[ScreenshotTest] 截图保存: {real} (err={err})");
                GetTree().Quit(0);
            }
        }
    }
}
