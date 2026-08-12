using UnityEngine;
using UnityEngine.UI;

namespace Aetherwing.Client.Battle
{
    /// <summary>世界空间伤害/治疗/状态飘字：上飘渐隐，暴击放大变色。</summary>
    public class DamagePopup : MonoBehaviour
    {
        public enum Style { Normal, Crit, Heal, Dot, Status }

        private Text _text;
        private float _life;
        private const float LifeTime = 0.9f;

        public static void Spawn(Vector3 worldPos, string content, Style style)
        {
            var go = new GameObject("Popup");
            go.transform.position = worldPos + new Vector3(Random.Range(-0.3f, 0.3f), 0, 0);

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            go.transform.localScale = Vector3.one * 0.02f;
            ((RectTransform)go.transform).sizeDelta = new Vector2(200, 60);

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            var text = textGo.AddComponent<Text>();
            text.text = content;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            ((RectTransform)textGo.transform).sizeDelta = new Vector2(200, 60);

            switch (style)
            {
                case Style.Crit:
                    text.fontSize = 56;
                    text.color = new Color(1f, 0.6f, 0.1f); // 橙
                    text.text = content + "!";
                    break;
                case Style.Heal:
                    text.fontSize = 38;
                    text.color = new Color(0.4f, 1f, 0.45f); // 绿
                    break;
                case Style.Dot:
                    text.fontSize = 32;
                    text.color = new Color(0.8f, 0.4f, 1f);  // 紫
                    break;
                case Style.Status:
                    text.fontSize = 28;
                    text.color = new Color(0.9f, 0.9f, 0.6f);
                    break;
                default:
                    text.fontSize = 38;
                    text.color = Color.white;
                    break;
            }

            var popup = go.AddComponent<DamagePopup>();
            popup._text = text;

            if (Camera.main != null)
                go.transform.rotation = Camera.main.transform.rotation;
        }

        private void Update()
        {
            _life += Time.deltaTime;
            transform.position += Vector3.up * (1.6f * Time.deltaTime);
            var c = _text.color;
            c.a = Mathf.Clamp01(1f - _life / LifeTime);
            _text.color = c;
            if (_life >= LifeTime) Destroy(gameObject);
        }
    }
}
