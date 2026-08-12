using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Aetherwing.Client.UI
{
    /// <summary>右上角滚动提示（任务进度、获得物品等）。</summary>
    public class ToastPanel : MonoBehaviour
    {
        private static ToastPanel _instance;
        private readonly Queue<string> _pending = new Queue<string>();
        private Transform _container;

        public static void Show(string message)
        {
            if (_instance == null)
            {
                var canvas = UiFactory.CreateCanvas("ToastCanvas", 200);
                _instance = canvas.gameObject.AddComponent<ToastPanel>();
                Object.DontDestroyOnLoad(canvas.gameObject);

                var containerGo = new GameObject("Container");
                containerGo.transform.SetParent(canvas.transform, false);
                var rt = (RectTransform)containerGo.transform;
                rt.anchorMin = new Vector2(1, 1);
                rt.anchorMax = new Vector2(1, 1);
                rt.pivot = new Vector2(1, 1);
                rt.anchoredPosition = new Vector2(-20, -80);
                var layout = containerGo.AddComponent<VerticalLayoutGroup>();
                layout.spacing = 6;
                layout.childAlignment = TextAnchor.UpperRight;
                layout.childControlWidth = false;
                layout.childControlHeight = false;
                _instance._container = containerGo.transform;
            }
            _instance.StartCoroutine(_instance.ShowOne(message));
        }

        private IEnumerator ShowOne(string message)
        {
            var panel = UiFactory.CreatePanel(_container, "Toast", new Vector2(420, 44),
                new Color(0, 0, 0, 0.7f));
            UiFactory.CreateText(panel, message, 20, Vector2.zero, new Vector2(400, 44));
            yield return new WaitForSeconds(3f);
            if (panel != null) Destroy(panel.gameObject);
        }
    }
}
