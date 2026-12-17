using Godot;
using Aetherwing.Godot.Data;

namespace Aetherwing.Godot.Battle
{
    /// <summary>
    /// 战斗技能特效（对应 Unity 版 VfxPlayer）：在世界坐标生成一个 additive 四边形，放大+淡出后销毁。
    /// Godot 用 MeshInstance3D(QuadMesh) + StandardMaterial3D(BlendMode=Add, Billboard) 实现加法混合，
    /// 黑底贴图的黑色自然不叠加=透明（无需 Unity 那套 Always Included Shaders）。
    /// skills.json 的 vfx 有 30+ 种但实际只有 6 张贴图，按技能性质归类（见 bug-020）。
    /// </summary>
    public partial class VfxPlayer : Node3D
    {
        private const float Life = 0.45f;
        private MeshInstance3D _quad;
        private StandardMaterial3D _mat;
        private float _baseSize;
        private float _t;

        // A short tapered sweep connects the leading hand to the contact point.
        // Sample it on the attack tween, not on a separate timer.
        internal static System.Action<float> MakeTrail(BattleUnitView actor, BattleUnitView target, bool close)
        {
            var camera = actor.GetViewport().GetCamera3D();
            if (camera == null || target == null || target == actor) return null;
            var start = camera.UnprojectPosition(actor.GlobalPosition + Vector3.Up * actor.CenterY);
            var end = camera.UnprojectPosition(target.GlobalPosition + Vector3.Up * target.CenterY);
            bool trackWeapon = close && actor.WeaponStrike;
            if (trackWeapon)
            {
                start = camera.UnprojectPosition(actor.BladePoint(camera, 2));
                end = camera.UnprojectPosition(actor.BladePoint(camera, 4));
            }
            var delta = end - start;
            float length = delta.Length();
            if (length < 2) return null;
            var normal = new Vector2(delta.Y, -delta.X).Normalized();
            if (normal.Y > 0) normal = -normal;
            var bend = normal * Mathf.Min(length * (close ? 0.65f : 0.12f), 110f);
            var color = actor.ChainStrike ? new Color(0.36f, 1f, 0.93f) : close ? new Color(1, 0.82f, 0.47f) :
                actor.Team == target.Team ? new Color(0.49f, 1, 0.76f) : new Color(0.46f, 0.86f, 1);
            var ramp = new Gradient();
            ramp.SetColor(0, new Color(color.R, color.G, color.B, 0));
            ramp.SetColor(1, Colors.White);
            ramp.AddPoint(0.68f, color);
            var width = new Curve();
            width.AddPoint(Vector2.Zero);
            width.AddPoint(new Vector2(0.82f, 1));
            width.AddPoint(new Vector2(1, 0.22f));
            var line = new Line2D
            {
                Width = Mathf.Clamp(length * 0.08f, 5f, 14f),
                Gradient = ramp, WidthCurve = width, Antialiased = true
            };
            actor.AddChild(line);
            for (int i = 0; i <= 12; ++i) line.AddPoint(start);
            return progress =>
            {
                if (trackWeapon)
                {
                    // Include the actor's lunge when fitting the sweep to the three tip positions.
                    delta = camera.UnprojectPosition(actor.BladePoint(camera, 4)) - start;
                    var crest = camera.UnprojectPosition(actor.BladePoint(camera, 3));
                    bend = crest - (start + delta * 0.5f);
                }
                for (int i = 0; i <= 12; ++i)
                {
                    float u = Mathf.Lerp(Mathf.Max(0, progress - 0.58f), progress, i / 12f);
                    line.SetPointPosition(i, start + delta * u + bend * (4 * u * (1 - u)));
                }
                if (progress >= 1f)
                {
                    var fade = line.CreateTween();
                    fade.TweenProperty(line, "modulate:a", 0f, 0.085);
                    fade.TweenCallback(Callable.From(line.QueueFree));
                }
            };
        }

        public static void SpawnForSkill(Node parent, Vector3 worldPos, SkillConfig skill) =>
            Spawn(parent, worldPos, ResolveVfx(skill));

        public static void Spawn(Node parent, Vector3 worldPos, string vfxName)
        {
            var tex = SpriteLoader.Load("Vfx", vfxName);
            if (tex == null) return;
            var vfx = new VfxPlayer();
            parent.AddChild(vfx);
            vfx.GlobalPosition = worldPos;
            vfx.Build(tex);
        }

        private void Build(Texture2D tex)
        {
            _mat = new StandardMaterial3D
            {
                AlbedoTexture = tex,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                BlendMode = BaseMaterial3D.BlendModeEnum.Add,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled,
                BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
                BillboardKeepScale = true,
                DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled,
            };
            _baseSize = 2.2f;
            _quad = new MeshInstance3D
            {
                Mesh = new QuadMesh { Size = new Vector2(_baseSize, _baseSize) },
                MaterialOverride = _mat,
                Scale = Vector3.One * 0.6f,
            };
            AddChild(_quad);
        }

        public override void _Process(double delta)
        {
            _t += (float)delta;
            float k = Mathf.Clamp(_t / Life, 0f, 1f);
            _quad.Scale = Vector3.One * Mathf.Lerp(0.6f, 1.3f, k);
            var c = _mat.AlbedoColor; c.A = Mathf.Lerp(1f, 0f, k);
            _mat.AlbedoColor = c;
            if (_t >= Life) QueueFree();
        }

        /// <summary>把 skill.vfx 解析为特效贴图：精确名优先(34张真实贴图)，缺失才归类型兤5张(bug-020 时代的映射，现仅作回退)。</summary>
        private static string ResolveVfx(SkillConfig skill)
        {
            if (skill == null) return "vfx_slash";
            string v = skill.vfx ?? "";
            // 精确命中：贴图已存在则直接用（SpriteLoader.Load silent 不刷警告不重建缓存）
            if (v.Length > 0 && SpriteLoader.Load("Vfx", v, silent: true) != null)
                return v;
            if (v == "vfx_slash" || v == "vfx_meteor" || v == "vfx_holylight" ||
                v == "vfx_poison" || v == "vfx_summon" || v == "vfx_morph_burst")
                return v;

            switch (skill.skillType)
            {
                case "heal":
                case "buff": return "vfx_holylight";
                case "debuff": return "vfx_poison";
                case "summon": return "vfx_summon";
                default: return IsMagic(v) ? "vfx_meteor" : "vfx_slash";
            }
        }

        private static bool IsMagic(string v)
        {
            foreach (var kw in new[]
            {
                "spark", "meteor", "bolt", "flame", "fire", "frost", "wave",
                "gale", "arc", "shadow", "fox", "dust", "screech", "claw", "breath"
            })
                if (v.Contains(kw)) return true;
            return false;
        }
    }
}
