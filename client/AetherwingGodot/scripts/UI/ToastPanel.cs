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
                AnchorLeft = 1, AnchorTop = 0, AnchorRight = 1, AnchorBottom = 0,
                OffsetLeft = -440, OffsetTop = 24, OffsetRight = -24,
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
            var sb = new StyleBoxFlat { BgColor = new Color(0.1f, 0.13f, 0.22f, 0.92f) };
            sb.CornerRadiusTopLeft = sb.CornerRadiusTopRight =
                sb.CornerRadiusBottomLeft = sb.CornerRadiusBottomRight = 6;
            sb.ContentMarginLeft = sb.ContentMarginRight = 14;
            sb.ContentMarginTop = sb.ContentMarginBottom = 8;
            box.AddThemeStyleboxOverride("panel", sb);

            var label = new Label
            {
                Text = text,
                HorizontalAlignment = HorizontalAlignment.Left,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            label.AddThemeFontSizeOverride("font_size", 18);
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
