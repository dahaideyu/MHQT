using System.Collections.Generic;
using UnityEngine;

namespace Aetherwing.Client.UI
{
    /// <summary>底部对话框：逐句显示NPC台词，最后一句后触发回调（接任务/交任务）。</summary>
    public class DialoguePanel : MonoBehaviour
    {
        private static DialoguePanel _active;

        private List<string> _lines;
        private int _index;
        private System.Action _onFinished;
        private UnityEngine.UI.Text _bodyText;
        private UnityEngine.UI.Text _nameText;

        public static void Show(string npcName, List<string> lines, System.Action onFinished)
        {
            if (_active != null) Destroy(_active.gameObject);
            if (lines == null || lines.Count == 0) lines = new List<string> { "……" };

            var canvas = UiFactory.CreateCanvas("DialogueCanvas", 150);
            _active = canvas.gameObject.AddComponent<DialoguePanel>();
            _active._lines = lines;
            _active._onFinished = onFinished;
            _active.Build(npcName);
        }

        private void Build(string npcName)
        {
            var panel = UiFactory.CreatePanel(transform, "DialogueBox", new Vector2(1100, 200),
                new Color(0.05f, 0.07f, 0.12f, 0.92f));
            panel.anchorMin = new Vector2(0.5f, 0);
            panel.anchorMax = new Vector2(0.5f, 0);
            panel.pivot = new Vector2(0.5f, 0);
            panel.anchoredPosition = new Vector2(0, 30);

            _nameText = UiFactory.CreateText(panel, npcName, 26, new Vector2(-440, 70),
                new Vector2(200, 40), TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.4f));

            _bodyText = UiFactory.CreateText(panel, _lines[0], 24, new Vector2(0, -10),
                new Vector2(1020, 110), TextAnchor.UpperLeft);

            UiFactory.CreateButton(panel, "继续 ▸", new Vector2(470, -70), new Vector2(120, 44), Next,
                new Color(0.2f, 0.35f, 0.6f));
        }

        private void Next()
        {
            _index++;
            if (_index < _lines.Count)
            {
                _bodyText.text = _lines[_index];
                return;
            }
            var cb = _onFinished;
            Destroy(gameObject);
            _active = null;
            cb?.Invoke();
        }
    }
}
