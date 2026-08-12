using Godot;

namespace Aetherwing.Godot.UI
{
    /// <summary>
    /// 程序化 UI 构建工具（Godot Control 版，对应 Unity 版 UiFactory）。
    /// Demo 期全部 UI 用代码搭。坐标约定：以父节点中心为原点的偏移(offset)，
    /// 贴近 Unity anchoredPosition 语义，便于从 Unity 面板逻辑平移。
    /// </summary>
    public static class UiFactory
    {
        // ── 占位 UI 皮肤（art/tsm_placeholder/ui，见该目录 README；缺失时自动回退纯色）──
        private static bool _skinInit;
        private static Texture2D _panelTex, _btnTex, _btnHoverTex, _btnPressTex;

        private static void EnsureSkin()
        {
            if (_skinInit) return;
            _skinInit = true;
            _panelTex = LoadSkinTex("BgAtlas/__u529F_u80FD_u5E95_");    // 功能底：深底橙边
            _btnTex = LoadSkinTex("ButtonAtlas/button02");              // 橙金
            _btnHoverTex = LoadSkinTex("ButtonAtlas/button04");         // 亮金
            _btnPressTex = LoadSkinTex("ButtonAtlas/BtnBlack");         // 深灰（按下/禁用）
        }

        // 原创皮肤替换表：Codex 按 docs/art-manifest.json 生成到 art/ui_skin/ 后自动优先生效，
        // 全部到位后 tsm_placeholder/ui 借用素材即可删除（出包合规）
        private static readonly System.Collections.Generic.Dictionary<string, string> SkinReplacements = new()
        {
            ["BgAtlas/__u529F_u80FD_u5E95_"] = "panel_parchment",
            ["ButtonAtlas/button02"] = "button_normal",
            ["ButtonAtlas/button04"] = "button_hover",
            ["ButtonAtlas/BtnBlack"] = "button_pressed",
            ["ButtonAtlas/__u6807_u7B7E1_"] = "tab_active",
            ["ButtonAtlas/__u6807_u7B7E2_"] = "tab_inactive",
        };

        public static Texture2D LoadSkinTex(string rel)
        {
            if (SkinReplacements.TryGetValue(rel, out var orig))
            {
                string p = $"res://art/ui_skin/{orig}.png";
                if (ResourceLoader.Exists(p)) return ResourceLoader.Load<Texture2D>(p);
            }
            string path = $"res://art/tsm_placeholder/ui/{rel}.png";
            return ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
        }

        private static StyleBoxTexture TexBox(Texture2D tex, float sideMargin)
        {
            var sb = new StyleBoxTexture { Texture = tex };
            sb.TextureMarginLeft = sb.TextureMarginRight = sideMargin;
            sb.TextureMarginTop = sb.TextureMarginBottom = 12;
            sb.ContentMarginLeft = sb.ContentMarginRight = 8;
            sb.ContentMarginTop = sb.ContentMarginBottom = 4;
            return sb;
        }

        /// <summary>给按钮套占位皮肤三态；无皮肤时返回 false（调用方自己上纯色）。</summary>
        public static bool ApplySkin(Button btn)
        {
            EnsureSkin();
            if (_btnTex == null) return false;
            btn.AddThemeStyleboxOverride("normal", TexBox(_btnTex, 25));
            btn.AddThemeStyleboxOverride("hover", TexBox(_btnHoverTex ?? _btnTex, 25));
            btn.AddThemeStyleboxOverride("pressed", TexBox(_btnPressTex ?? _btnTex, 40));
            btn.AddThemeStyleboxOverride("disabled", TexBox(_btnPressTex ?? _btnTex, 40));
            // normal/hover 底图是浅金色(button02/04)，白字看不清，需要深棕字；
            // pressed/disabled 底图是深灰(BtnBlack)，白字没问题
            var darkText = new Color(0.32f, 0.18f, 0.05f);
            btn.AddThemeColorOverride("font_color", darkText);
            btn.AddThemeColorOverride("font_hover_color", darkText);
            btn.AddThemeColorOverride("font_pressed_color", Colors.White);
            btn.AddThemeColorOverride("font_disabled_color", new Color(1, 1, 1, 0.45f));
            return true;
        }

        /// <summary>面板标题色：羊皮纸皮肤用深棕，无皮肤回退白色。</summary>
        public static Color TitleColor
        {
            get { EnsureSkin(); return _panelTex != null ? new Color(0.38f, 0.24f, 0.08f) : Colors.White; }
        }

        /// <summary>面板辅助文字色（描述/提示行）。</summary>
        public static Color SubTextColor
        {
            get { EnsureSkin(); return _panelTex != null ? new Color(0.42f, 0.3f, 0.14f, 0.9f) : new Color(1, 1, 1, 0.55f); }
        }

        /// <summary>带九宫格边框的主面板（皮肤缺失时回退深色 CreatePanel）。</summary>
        public static Control CreateFramedPanel(Node parent, string name, Vector2 size)
        {
            EnsureSkin();
            if (_panelTex == null)
                return CreatePanel(parent, name, size, new Color(0.06f, 0.08f, 0.14f, 0.97f));

            var panel = new NinePatchRect
            {
                Name = name,
                Texture = _panelTex,
                PatchMarginLeft = 28, PatchMarginRight = 28,
                PatchMarginTop = 24, PatchMarginBottom = 24,
                AnchorLeft = 0.5f, AnchorTop = 0.5f, AnchorRight = 0.5f, AnchorBottom = 0.5f,
                OffsetLeft = -size.X / 2, OffsetTop = -size.Y / 2,
                OffsetRight = size.X / 2, OffsetBottom = size.Y / 2,
            };
            parent.AddChild(panel);
            return panel;
        }

        // ── 根层：CanvasLayer + 居中锚点 Control ──
        public static CanvasLayer CreateCanvas(string name, int layer = 0)
        {
            var cl = new CanvasLayer { Name = name, Layer = layer };
            return cl;
        }

        /// <summary>一个居中的面板（box）。size 为像素，颜色为底色。返回中心锚点的容器。</summary>
        public static Control CreatePanel(Node parent, string name, Vector2 size, Color color)
        {
            var panel = new ColorRect
            {
                Name = name,
                Color = color,
                Size = size,
                // 锚到父中心，pivot 居中
                AnchorLeft = 0.5f, AnchorTop = 0.5f, AnchorRight = 0.5f, AnchorBottom = 0.5f,
            };
            panel.OffsetLeft = -size.X / 2;
            panel.OffsetTop = -size.Y / 2;
            panel.OffsetRight = size.X / 2;
            panel.OffsetBottom = size.Y / 2;
            parent.AddChild(panel);
            return panel;
        }

        /// <summary>把一个已 CreatePanel(居中) 的控件重定位到父中心偏移处（+Y 向上，贴 Unity 语义）。</summary>
        public static void Reposition(Control panel, Vector2 size, Vector2 centerOffset)
        {
            panel.AnchorLeft = panel.AnchorTop = panel.AnchorRight = panel.AnchorBottom = 0.5f;
            panel.OffsetLeft = centerOffset.X - size.X / 2;
            panel.OffsetRight = centerOffset.X + size.X / 2;
            panel.OffsetTop = -centerOffset.Y - size.Y / 2;
            panel.OffsetBottom = -centerOffset.Y + size.Y / 2;
        }

        /// <summary>以父中心为原点的偏移定位一个子控件。</summary>
        private static void PlaceCentered(Control ctrl, Control parent, Vector2 centerOffset, Vector2 size)
        {
            ctrl.AnchorLeft = 0.5f; ctrl.AnchorTop = 0.5f; ctrl.AnchorRight = 0.5f; ctrl.AnchorBottom = 0.5f;
            ctrl.OffsetLeft = centerOffset.X - size.X / 2;
            ctrl.OffsetTop = -centerOffset.Y - size.Y / 2;   // Unity 的 +Y 向上 → Godot +Y 向下，取反
            ctrl.OffsetRight = centerOffset.X + size.X / 2;
            ctrl.OffsetBottom = -centerOffset.Y + size.Y / 2;
        }

        public static Label CreateText(Control parent, string content, int fontSize, Vector2 centerOffset,
            Vector2? rectSize = null, HorizontalAlignment hAlign = HorizontalAlignment.Center, Color? color = null)
        {
            var size = rectSize ?? new Vector2(400, 50);
            var label = new Label
            {
                Text = content,
                HorizontalAlignment = hAlign,
                VerticalAlignment = VerticalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            label.AddThemeFontSizeOverride("font_size", fontSize);
            label.AddThemeColorOverride("font_color", color ?? Colors.White);
            parent.AddChild(label);
            PlaceCentered(label, parent, centerOffset, size);
            return label;
        }

        public static Button CreateButton(Control parent, string label, Vector2 centerOffset, Vector2 size,
            System.Action onClick, Color? color = null)
        {
            var btn = new Button { Text = label };
            if (!ApplySkin(btn))
            {
                var c = color ?? new Color(0.25f, 0.5f, 0.9f);
                // 无皮肤回退：normal/hover/pressed 用 StyleBoxFlat
                btn.AddThemeStyleboxOverride("normal", StyleBox(c));
                btn.AddThemeStyleboxOverride("hover", StyleBox(c.Lightened(0.12f)));
                btn.AddThemeStyleboxOverride("pressed", StyleBox(c.Darkened(0.15f)));
            }
            btn.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(size.Y * 0.42f));
            parent.AddChild(btn);
            PlaceCentered(btn, parent, centerOffset, size);
            if (onClick != null) btn.Pressed += () => onClick();
            return btn;
        }

        public static TextureRect CreateImage(Control parent, Texture2D tex, Vector2 centerOffset, Vector2 size)
        {
            var img = new TextureRect
            {
                Texture = tex,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            };
            parent.AddChild(img);
            PlaceCentered(img, parent, centerOffset, size);
            return img;
        }

        public static LineEdit CreateInput(Control parent, string placeholder, Vector2 centerOffset, Vector2 size,
            bool isPassword = false)
        {
            var input = new LineEdit
            {
                PlaceholderText = placeholder,
                Secret = isPassword,
                Alignment = HorizontalAlignment.Left,
            };
            input.AddThemeFontSizeOverride("font_size", Mathf.RoundToInt(size.Y * 0.4f));
            parent.AddChild(input);
            PlaceCentered(input, parent, centerOffset, size);
            return input;
        }

        private static StyleBoxFlat StyleBox(Color c)
        {
            var sb = new StyleBoxFlat { BgColor = c };
            sb.CornerRadiusTopLeft = sb.CornerRadiusTopRight =
                sb.CornerRadiusBottomLeft = sb.CornerRadiusBottomRight = 6;
            sb.ContentMarginLeft = sb.ContentMarginRight = 8;
            sb.ContentMarginTop = sb.ContentMarginBottom = 4;
            return sb;
        }
    }
}
