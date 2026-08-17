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
