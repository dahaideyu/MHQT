using Godot;
using System.Collections.Generic;

namespace Aetherwing.Godot.Data
{
    // A billboard's vertical axis is camera-up. World Y + height/2 does not
    // put its visible bottom at the ground point when the camera is pitched.
    internal static class SpriteFootprint
    {
        private readonly record struct Bounds(float Top, float Bottom, float Width);
        private static readonly Dictionary<(ulong, int, int), Bounds> Cache = new();
        private static GradientTexture2D _contact;

        // All frames share one union to preserve intentional jumps and avoid foot jitter.
        private static Bounds Measure(Texture2D texture, int columns, int rows)
        {
            var key = (texture.GetInstanceId(), columns, rows);
            if (Cache.TryGetValue(key, out var result)) return result;
            var full = new Bounds(0, 1, 1);
            using var image = texture.GetImage();
            if (image == null || image.IsEmpty() ||
                (image.IsCompressed() && image.Decompress() != Error.Ok))
                return Cache[key] = full;

            const int w = 64, h = 96;
            image.Resize(w * columns, h * rows, Image.Interpolation.Bilinear);
            image.Convert(Image.Format.Rgba8);
            var pixels = image.GetData();
            int top = h, bottom = 0, left = w, right = 0;
            for (int y = 0; y < h * rows; ++y)
            {
                for (int cell = 0; cell < columns; ++cell)
                {
                    int start = 4 * (y * w * columns + cell * w) + 3;
                    int first = w, last = -1;
                    for (int x = 0; x < w; ++x)
                    {
                        if (pixels[start + 4 * x] < 128) continue;
                        first = Mathf.Min(first, x);
                        last = x;
                    }
                    if (last <= first) continue;
                    top = Mathf.Min(top, y % h);
                    bottom = Mathf.Max(bottom, y % h + 1);
                    left = Mathf.Min(left, first);
                    right = Mathf.Max(right, last + 1);
                }
            }
            return Cache[key] = bottom <= top ? full :
                new Bounds((float)top / h, (float)bottom / h, (float)(right - left) / w);
        }

        // Returns the visible width in world units for the shadow and occlusion test.
        public static float Anchor(Sprite3D sprite, float height)
        {
            var tex = sprite.Texture;
            if (tex == null) return height;
            var bounds = Measure(tex, sprite.Hframes, sprite.Vframes);
            float frameH = (float)tex.GetHeight() / sprite.Vframes;
            float frameW = (float)tex.GetWidth() / sprite.Hframes;
            sprite.Centered = true;
            sprite.PixelSize = height / (frameH * Mathf.Max(0.60f, bounds.Bottom - bounds.Top));
            sprite.Offset = new Vector2(0, (bounds.Bottom - 0.5f) * frameH);
            return frameW * sprite.PixelSize * bounds.Width;
        }

        public static void AddContact(Node3D parent, Vector3 ground, float width, float opacity)
        {
            if (_contact == null)
            {
                var ramp = new Gradient();
                ramp.SetColor(0, new Color(0.12f, 0.09f, 0.14f, 1));
                ramp.SetColor(1, new Color(0.12f, 0.09f, 0.14f, 0));
                ramp.AddPoint(0.34f, new Color(0.12f, 0.09f, 0.14f, 0.78f));
                _contact = new GradientTexture2D
                {
                    Gradient = ramp, Width = 128, Height = 128,
                    Fill = GradientTexture2D.FillEnum.Radial,
                    FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1, 0.5f)
                };
            }
            parent.AddChild(new Sprite3D
            {
                Name = "Contact", Texture = _contact, Shaded = false,
                Position = ground + Vector3.Up * 0.018f,
                RotationDegrees = new Vector3(-90, 0, 0),
                PixelSize = width / 128f, Scale = new Vector3(1, 0.45f, 1),
                Modulate = new Color(1, 1, 1, opacity), RenderPriority = -1
            });
        }
    }
}
