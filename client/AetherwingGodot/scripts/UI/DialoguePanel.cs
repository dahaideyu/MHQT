using System;
using System.Collections.Generic;
using Godot;

namespace Aetherwing.Godot.UI
{
    /// <summary>
    /// 底部对话框（对应 Unity 版 DialoguePanel）：逐句显示 NPC 台词，
    /// 最后一句后点击「继续」触发回调（接任务/交任务）。
    /// 全局单例由 MapBootstrap 创建；Show 为静态入口。
    /// </summary>
    public partial class DialoguePanel : CanvasLayer
    {
        public static DialoguePanel Instance { get; private set; }

        private Control _root;
        private Label _speaker;
        private Label _line;
        private Button _next;

        private List<string> _lines;
        private int _idx;
        private Action _onComplete;

        public override void _Ready()
        {
            Instance = this;
            Layer = 40;
            Build();
            _root.Visible = false;
        }

        public override void _ExitTree()
        {
            if (Instance == this) Instance = null;
        }

        public static void Show(string speaker, List<string> lines, Action onComplete)
        {
            if (Instance == null) return;
            Instance.Begin(speaker, lines, onComplete);
        }

        private void Build()
        {
            _root = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore };
            AddChild(_root);

            var box = new PanelContainer
            {
                AnchorLeft = 0.5f, AnchorTop = 1, AnchorRight = 0.5f, AnchorBottom = 1,
                OffsetLeft = -480, OffsetRight = 480, OffsetTop = -210, OffsetBottom = -30,
            };
            var sb = new StyleBoxFlat { BgColor = new Color(0.05f, 0.07f, 0.13f, 0.96f) };
            sb.BorderColor = new Color(0.4f, 0.55f, 0.85f);
            sb.BorderWidthLeft = sb.BorderWidthRight = sb.BorderWidthTop = sb.BorderWidthBottom = 2;
            sb.CornerRadiusTopLeft = sb.CornerRadiusTopRight =
                sb.CornerRadiusBottomLeft = sb.CornerRadiusBottomRight = 10;
            sb.ContentMarginLeft = sb.ContentMarginRight = 24;
            sb.ContentMarginTop = sb.ContentMarginBottom = 18;
            box.AddThemeStyleboxOverride("panel", sb);
            _root.AddChild(box);

            var vb = new VBoxContainer();
            vb.AddThemeConstantOverride("separation", 12);
            box.AddChild(vb);

            _speaker = new Label();
            _speaker.AddThemeFontSizeOverride("font_size", 24);
            _speaker.AddThemeColorOverride("font_color", new Color(1f, 0.85f, 0.45f));
            vb.AddChild(_speaker);

            _line = new Label
            {
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                CustomMinimumSize = new Vector2(900, 70),
                VerticalAlignment = VerticalAlignment.Top,
            };
            _line.AddThemeFontSizeOverride("font_size", 20);
            _line.AddThemeColorOverride("font_color", new Color(0.92f, 0.94f, 1f));
            vb.AddChild(_line);

            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
            vb.AddChild(row);
            _next = new Button { Text = "继续 ▶", CustomMinimumSize = new Vector2(140, 44) };
            _next.AddThemeFontSizeOverride("font_size", 20);
            _next.Pressed += Advance;
            row.AddChild(_next);
        }

        private void Begin(string speaker, List<string> lines, Action onComplete)
        {
            _lines = (lines != null && lines.Count > 0) ? lines : new List<string> { "……" };
            _idx = 0;
            _onComplete = onComplete;
            _speaker.Text = speaker;
            _root.Visible = true;
            Render();
        }

        private void Render()
        {
            _line.Text = _lines[_idx];
            bool last = _idx >= _lines.Count - 1;
            _next.Text = last ? (_onComplete != null ? "确定 ✓" : "关闭") : "继续 ▶";
        }

        private void Advance()
        {
            if (_idx < _lines.Count - 1)
            {
                _idx++;
                Render();
                return;
            }
            _root.Visible = false;
            var cb = _onComplete; _onComplete = null;
            cb?.Invoke();
        }
    }
}
