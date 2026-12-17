using Godot;
using Aetherwing.Godot.Data;

namespace Aetherwing.Godot.UI
{
    // The same palette and focus states for exploration and turn selection.
    internal static class HudStyle
    {
        internal static readonly Color Ink = new("102730ed");
        internal static readonly Color Rim = new("cba763");
        internal static readonly Color Gold = new("ffdc91");
        internal static readonly Color Text = new("fff5dd");
        internal static readonly Color Mint = new("a3f0df");
        internal static readonly Color Muted = new("bad1d1");
        private static readonly Texture2D[] Icons = new Texture2D[8];

        internal static StyleBoxFlat Edge(Color fill, Color edge, int radius, int width = 2, bool shadow = false)
        {
            var s = new StyleBoxFlat { BgColor = fill, BorderColor = edge };
            s.SetBorderWidthAll(width);
            s.SetCornerRadiusAll(radius);
            if (shadow)
            {
                s.ShadowColor = new Color(0.015f, 0.04f, 0.07f, 0.45f);
                s.ShadowSize = 6;
                s.ShadowOffset = new Vector2(0, 4);
            }
            return s;
        }

        internal static Panel Plate(Node parent, string name, float ax, float ay,
            float x, float y, float w, float h, int radius = 18)
        {
            var plate = new Panel
            {
                Name = name, MouseFilter = Control.MouseFilterEnum.Ignore,
                AnchorLeft = ax, AnchorRight = ax, AnchorTop = ay, AnchorBottom = ay,
                OffsetLeft = x, OffsetTop = y, OffsetRight = x + w, OffsetBottom = y + h
            };
            plate.AddThemeStyleboxOverride("panel", Edge(Ink, Rim, radius, 2, true));
            parent.AddChild(plate);
            return plate;
        }

        internal static Label Caption(Node parent, string text, float x, float y, float w, float h,
            int size, Color color, HorizontalAlignment align = HorizontalAlignment.Left)
        {
            var label = new Label
            {
                Text = text, Position = new Vector2(x, y), Size = new Vector2(w, h),
                HorizontalAlignment = align, VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore, ClipText = true,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis
            };
            label.AddThemeFontSizeOverride("font_size", size);
            label.AddThemeColorOverride("font_color", color);
            label.AddThemeColorOverride("font_outline_color", new Color("07191dc0"));
            label.AddThemeConstantOverride("outline_size", 3);
            parent.AddChild(label);
            return label;
        }

        internal static Texture2D Icon(int index)
        {
            if (Icons[index] != null) return Icons[index];
            var atlas = SpriteLoader.Load("ui_skin", "menu_icons");
            if (atlas == null) return null;
            var cell = atlas.GetSize() / new Vector2(4, 2);
            var pos = new Vector2(index % 4, index / 4) * cell;
            return Icons[index] = new AtlasTexture
            {
                Atlas = atlas, Region = new Rect2(pos, cell).Grow(-3), FilterClip = true
            };
        }

        internal static TextureRect Picture(Control parent, Texture2D tex, float x, float y, float size)
        {
            var picture = new TextureRect
            {
                // Set the minimum-size policy before assigning a large atlas cell.
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                Texture = tex, MouseFilter = Control.MouseFilterEnum.Ignore,
                Position = new Vector2(x, y), Size = Vector2.One * size,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps
            };
            parent.AddChild(picture);
            return picture;
        }

        internal static void Dress(Button button, bool primary = false, bool flat = false)
        {
            button.AddThemeStyleboxOverride("normal", flat ? new StyleBoxEmpty() :
                Edge(primary ? new Color("8e451e") : new Color("1d4048"),
                    primary ? Gold : new Color("658688"), 12));
            button.AddThemeStyleboxOverride("hover", Edge(new Color("30605f"), Gold, 12));
            button.AddThemeStyleboxOverride("pressed", Edge(new Color("10232b"), Mint, 12));
            button.AddThemeStyleboxOverride("disabled", Edge(new Color("1a2a31"), new Color("42535b"), 12));
            button.AddThemeStyleboxOverride("focus", Edge(Colors.Transparent, Gold, 12));
            button.AddThemeColorOverride("font_color", Text);
            button.AddThemeColorOverride("font_hover_color", Gold);
            button.AddThemeColorOverride("font_pressed_color", Mint);
            button.AddThemeColorOverride("font_disabled_color", new Color("93a4a9"));
            button.AddThemeFontSizeOverride("font_size", 22);
            button.MouseDefaultCursorShape = button.Disabled ? Control.CursorShape.Arrow : Control.CursorShape.PointingHand;
        }

        internal static void Line(Control parent, float x, float y, float w, float h)
        {
            parent.AddChild(new ColorRect
            {
                Color = new Color("e3bf794a"), Position = new Vector2(x, y), Size = new Vector2(w, h),
                MouseFilter = Control.MouseFilterEnum.Ignore
            });
        }
    }
}
