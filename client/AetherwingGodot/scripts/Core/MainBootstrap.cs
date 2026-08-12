using Godot;
using Aetherwing.Godot.UI;

namespace Aetherwing.Godot.Core
{
    /// <summary>
    /// Main 场景入口（对应 Unity 版 LoginBootstrap）。
    /// 创建 UI 根层 + 深蓝背景 + 登录界面。
    /// </summary>
    public partial class MainBootstrap : Node
    {
        public override void _Ready()
        {
            GD.Print("[Main] Aetherwing Godot 客户端启动。");

            // 深蓝背景（铺满全屏的 ColorRect）
            var bg = new ColorRect
            {
                Name = "Background",
                Color = new Color(0.04f, 0.06f, 0.12f),
            };
            bg.AnchorRight = 1; bg.AnchorBottom = 1;
            AddChild(bg);

            // UI 根层
            var ui = new CanvasLayer { Name = "UI" };
            AddChild(ui);

            // 一个铺满的 Control 作为 UI 容器
            var root = new Control { Name = "UIRoot" };
            root.AnchorRight = 1; root.AnchorBottom = 1;
            ui.AddChild(root);

            LoginPanel.Create(root);
        }
    }
}
