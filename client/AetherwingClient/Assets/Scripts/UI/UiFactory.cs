using UnityEngine;
using UnityEngine.UI;

namespace Aetherwing.Client.UI
{
    /// <summary>程序化 UGUI 构建工具。Demo 期全部 UI 用代码搭，替换美术时再转 Prefab。</summary>
    public static class UiFactory
    {
        public static Font DefaultFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Canvas CreateCanvas(string name, int sortingOrder = 0)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<UnityEngine.EventSystems.EventSystem>();
            go.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        public static RectTransform CreatePanel(Transform parent, string name, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            return rt;
        }

        public static Text CreateText(Transform parent, string content, int size, Vector2 pos,
            Vector2? rectSize = null, TextAnchor anchor = TextAnchor.MiddleCenter, Color? color = null)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.text = content;
            text.font = DefaultFont;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color ?? Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = rectSize ?? new Vector2(400, 50);
            return text;
        }

        public static Button CreateButton(Transform parent, string label, Vector2 pos, Vector2 size,
            UnityEngine.Events.UnityAction onClick, Color? color = null)
        {
            var go = new GameObject("Btn_" + label);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color ?? new Color(0.25f, 0.5f, 0.9f);
            var btn = go.AddComponent<Button>();
            if (onClick != null) btn.onClick.AddListener(onClick);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            CreateText(go.transform, label, Mathf.RoundToInt(size.y * 0.45f), Vector2.zero, size);
            return btn;
        }

        public static Image CreateImage(Transform parent, Sprite sprite, Vector2 pos, Vector2 size)
        {
            var go = new GameObject("Image");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return img;
        }

        public static InputField CreateInput(Transform parent, string placeholder, Vector2 pos, Vector2 size,
            bool isPassword = false)
        {
            var go = new GameObject("Input_" + placeholder);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.12f, 0.14f, 0.2f);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var input = go.AddComponent<InputField>();
            if (isPassword) input.contentType = InputField.ContentType.Password;

            var textComp = CreateText(go.transform, "", Mathf.RoundToInt(size.y * 0.4f), Vector2.zero, size,
                TextAnchor.MiddleLeft);
            ((RectTransform)textComp.transform).offsetMin = new Vector2(12, 0);
            textComp.supportRichText = false;
            input.textComponent = textComp;

            var ph = CreateText(go.transform, placeholder, Mathf.RoundToInt(size.y * 0.4f), Vector2.zero, size,
                TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.35f));
            ((RectTransform)ph.transform).offsetMin = new Vector2(12, 0);
            input.placeholder = ph;

            return input;
        }
    }
}
