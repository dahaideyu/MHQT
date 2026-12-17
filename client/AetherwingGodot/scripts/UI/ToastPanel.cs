using Godot;

namespace Aetherwing.Godot.UI
{
    /// <summary>右上角滚动提示（对应 Unity 版 ToastPanel）。任务进度、获得物品等短消息。</summary>
    public partial class ToastPanel : CanvasLayer
    {
        public static ToastPanel Instance { get; private set; }

        private VBoxContainer _stack;

        public override void _Ready()
        {
            Instance = this;
            Layer = 50;

            _stack = new VBoxContainer
            {
                AnchorLeft = 0.5f, AnchorTop = 0, AnchorRight = 0.5f, AnchorBottom = 0,
                OffsetLeft = -220, OffsetTop = 26, OffsetRight = 220, MouseFilter = Control.MouseFilterEnum.Ignore,
                Alignment = BoxContainer.AlignmentMode.Begin,
            };
            _stack.AddThemeConstantOverride("separation", 8);
            AddChild(_stack);
        }

        public override void _ExitTree()
        {
            if (Instance == this) Instance = null;
        }

        public static void Show(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            Instance?.Push(text);
            GD.Print("[Toast] " + text);
        }

        private void Push(string text)
        {
            var box = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            var sb = HudStyle.Edge(HudStyle.Ink, HudStyle.Rim, 18);
            sb.CornerRadiusTopLeft = sb.CornerRadiusTopRight =
                sb.CornerRadiusBottomLeft = sb.CornerRadiusBottomRight = 6;
            sb.ContentMarginLeft = sb.ContentMarginRight = 14;
            sb.ContentMarginTop = sb.ContentMarginBottom = 8;
            box.AddThemeStyleboxOverride("panel", sb);

            var label = new Label
            {
                Text = text,
                HorizontalAlignment = HorizontalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            label.AddThemeFontSizeOverride("font_size", 21);
            label.AddThemeColorOverride("font_color", new Color(0.95f, 0.95f, 0.8f));
            box.AddChild(label);

            _stack.AddChild(box);
            _stack.MoveChild(box, 0); // 新消息插到最上

            // 4 秒后淡出销毁
            var t = CreateTween();
            t.TweenInterval(3.2);
            t.TweenProperty(box, "modulate:a", 0.0, 0.8);
            t.TweenCallback(Callable.From(() => box.QueueFree()));
        }
    }
}
