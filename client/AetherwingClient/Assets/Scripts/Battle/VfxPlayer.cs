using UnityEngine;

namespace Aetherwing.Client.Battle
{
    /// <summary>
    /// 战斗技能特效：在世界坐标生成一个 additive Sprite，做放大 + 淡出后销毁。
    /// 注意：skills.json 里的 vfx 字段有 30+ 种，但实际美术只有 6 张特效贴图
    /// (vfx_slash/meteor/holylight/poison/summon/morph_burst)，因此按技能性质归类映射。
    /// </summary>
    public class VfxPlayer : MonoBehaviour
    {
        private const float Life = 0.45f;

        private static Material _additiveMat;
        private SpriteRenderer _sr;
        private Vector3 _baseScale;
        private float _t;

        public static void SpawnForSkill(Vector3 worldPos, Data.SkillConfig skill) =>
            Spawn(worldPos, ResolveVfx(skill));

        public static void Spawn(Vector3 worldPos, string vfxName)
        {
            var sprite = Data.SpriteLoader.Load("Vfx", vfxName);
            var go = new GameObject("Vfx_" + vfxName) { transform = { position = worldPos } };

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.material = AdditiveMat();
            sr.sortingOrder = 30;

            var p = go.AddComponent<VfxPlayer>();
            p._sr = sr;
            float h = sprite != null ? sprite.bounds.size.y : 1f;
            p._baseScale = Vector3.one * (h > 0.0001f ? 2.2f / h : 1f);
            go.transform.localScale = p._baseScale * 0.6f;
        }

        private void LateUpdate()
        {
            _t += Time.deltaTime;
            float k = Mathf.Clamp01(_t / Life);

            var cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;

            transform.localScale = Vector3.Lerp(_baseScale * 0.6f, _baseScale * 1.3f, k);
            if (_sr != null)
            {
                var c = _sr.color;
                c.a = Mathf.Lerp(1f, 0f, k);
                _sr.color = c;
            }
            if (_t >= Life) Destroy(gameObject);
        }

        private static Material AdditiveMat()
        {
            if (_additiveMat != null) return _additiveMat;
            // 黑底 additive-ready 贴图需用加法混合，黑色即透明。逐个回退寻找可用 shader。
            Shader sh = Shader.Find("Legacy Shaders/Particles/Additive")
                     ?? Shader.Find("Mobile/Particles/Additive")
                     ?? Shader.Find("Particles/Additive")
                     ?? Shader.Find("Sprites/Default");
            _additiveMat = new Material(sh);
            if (_additiveMat.HasProperty("_TintColor"))
                _additiveMat.SetColor("_TintColor", Color.white);
            return _additiveMat;
        }

        /// <summary>把任意 skill.vfx 归类到 6 张真实特效贴图之一。</summary>
        private static string ResolveVfx(Data.SkillConfig skill)
        {
            if (skill == null) return "vfx_slash"; // 普通攻击
            string v = skill.vfx ?? "";
            // 正好有同名美术则直接用
            if (v == "vfx_slash" || v == "vfx_meteor" || v == "vfx_holylight" ||
                v == "vfx_poison" || v == "vfx_summon" || v == "vfx_morph_burst")
                return v;

            switch (skill.skillType)
            {
                case "heal":
                case "buff": return "vfx_holylight";
                case "debuff": return "vfx_poison";
                case "summon": return "vfx_summon";
                default: return IsMagic(v) ? "vfx_meteor" : "vfx_slash"; // attack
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
