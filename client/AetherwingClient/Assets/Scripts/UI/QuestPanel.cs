using System.Collections.Generic;
using UnityEngine;

namespace Aetherwing.Client.UI
{
    /// <summary>任务面板：进行中/可提交/已完成列表。</summary>
    public class QuestPanel : MonoBehaviour
    {
        private static QuestPanel _active;
        private RectTransform _box;
        private readonly List<GameObject> _rows = new List<GameObject>();

        public static void Toggle()
        {
            if (_active != null) { Destroy(_active.gameObject); _active = null; return; }
            var canvas = UiFactory.CreateCanvas("QuestCanvas", 120);
            _active = canvas.gameObject.AddComponent<QuestPanel>();
            _active.Build();
        }

        private void Build()
        {
            _box = UiFactory.CreatePanel(transform, "Box", new Vector2(700, 640),
                new Color(0.06f, 0.08f, 0.14f, 0.96f));
            UiFactory.CreateText(_box, "任务日志", 30, new Vector2(0, 280), new Vector2(300, 44));
            UiFactory.CreateButton(_box, "×", new Vector2(320, 285), new Vector2(46, 46),
                () => Toggle(), new Color(0.6f, 0.25f, 0.25f));

            Core.EventBus.QuestsChanged += Refresh;
            Refresh();
        }

        private void Refresh()
        {
            foreach (var r in _rows) Destroy(r);
            _rows.Clear();

            var session = Core.GameManager.Instance.Session;
            int i = 0;
            foreach (var q in session.Quests)
            {
                if (!Data.ConfigLoader.Quests.TryGetValue(q.questId, out var def)) continue;

                string stateText = q.status switch
                {
                    1 => $"进行中 ({q.progress}/{q.required})",
                    2 => "可提交 ✓",
                    3 => "已完成",
                    _ => "?"
                };
                Color stateColor = q.status switch
                {
                    2 => new Color(0.5f, 1f, 0.5f),
                    3 => new Color(1, 1, 1, 0.35f),
                    _ => new Color(1f, 0.9f, 0.6f)
                };

                var row = UiFactory.CreatePanel(_box, "Quest_" + q.questId, new Vector2(640, 84),
                    new Color(0.12f, 0.16f, 0.26f, q.status == 3 ? 0.5f : 1f));
                row.anchoredPosition = new Vector2(0, 200 - i * 94);
                _rows.Add(row.gameObject);

                UiFactory.CreateText(row, def.name, 22, new Vector2(-120, 22),
                    new Vector2(380, 30), TextAnchor.MiddleLeft);
                UiFactory.CreateText(row, def.description, 15, new Vector2(-120, -14),
                    new Vector2(380, 42), TextAnchor.UpperLeft, new Color(1, 1, 1, 0.55f));
                UiFactory.CreateText(row, stateText, 18, new Vector2(230, 22),
                    new Vector2(160, 30), TextAnchor.MiddleRight, stateColor);

                if (++i >= 6) break;
            }

            if (i == 0)
                _rows.Add(UiFactory.CreateText(_box, "暂无任务记录", 22, Vector2.zero,
                    new Vector2(300, 40), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.4f)).gameObject);
        }

        private void OnDestroy()
        {
            Core.EventBus.QuestsChanged -= Refresh;
            if (_active == this) _active = null;
        }
    }
}
