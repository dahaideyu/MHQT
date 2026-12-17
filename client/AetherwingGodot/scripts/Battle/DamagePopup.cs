using Godot;

namespace Aetherwing.Godot.Battle
{
    /// <summary>世界空间伤害/治疗/状态飘字（对应 Unity 版 DamagePopup）：上飘渐隐，暴击放大变色。</summary>
    public partial class DamagePopup : Node3D
    {
        public enum Style { Normal, Crit, Heal, Dot, Status }

        private const float LifeTime = 0.68f;
        private Label3D _label;
        private float _life;

        public static void Spawn(Node parent, Vector3 worldPos, string content, Style style)
        {
            var popup = new DamagePopup();
            parent.AddChild(popup);
            popup.GlobalPosition = worldPos + new Vector3((float)GD.RandRange(-0.3, 0.3), 0, 0);
            popup.Build(content, style);
        }

        private void Build(string content, Style style)
        {
            int size; Color color; string text = content;
            switch (style)
            {
                case Style.Crit: size = 200; color = new Color(1f, 0.6f, 0.1f); text = content + "!"; break;
                case Style.Heal: size = 130; color = new Color(0.4f, 1f, 0.45f); break;
                case Style.Dot: size = 110; color = new Color(0.8f, 0.4f, 1f); break;
                case Style.Status: size = 96; color = new Color(0.9f, 0.9f, 0.6f); break;
                default: size = 130; color = Colors.White; break;
            }

            _label = new Label3D
            {
                Text = text,
                Modulate = color,
                FontSize = size,
                PixelSize = 0.006f,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                Shaded = false,
                OutlineSize = 12,
                OutlineModulate = new Color(0, 0, 0, 0.9f),
                RenderPriority = 5,
            };
            AddChild(_label);
        }

        public override void _Process(double delta)
        {
            _life += (float)delta;
            GlobalPosition += Vector3.Up * (1.6f * (float)delta);
            var c = _label.Modulate; c.A = Mathf.Clamp(1f - _life / LifeTime, 0f, 1f);
            _label.Modulate = c;
            var outline = _label.OutlineModulate;
            outline.A = 0.9f * c.A;
            _label.OutlineModulate = outline;
            if (_life >= LifeTime) QueueFree();
        }
    }
}
