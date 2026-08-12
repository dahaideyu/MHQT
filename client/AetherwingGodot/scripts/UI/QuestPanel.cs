using System.Collections.Generic;
using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Data;

namespace Aetherwing.Godot.UI
{
    /// <summary>任务面板（对应 Unity 版 QuestPanel）：进行中/可提交/已完成列表。</summary>
    public partial class QuestPanel : CanvasLayer
    {
        private static QuestPanel _active;
        private Control _root, _box;
        private readonly List<Node> _rows = new List<Node>();

        public static void Toggle()
        {
            if (_active != null && GodotObject.IsInstanceValid(_active)) { _active.QueueFree(); _active = null; return; }
            _active = new QuestPanel { Name = "QuestPanel", Layer = 120 };
            GameManager.Instance.GetTree().CurrentScene.AddChild(_active);
        }

        public override void _Ready()
        {
            _root = new Control { AnchorRight = 1, AnchorBottom = 1 };
            AddChild(_root);
            _box = UiFactory.CreateFramedPanel(_root, "Box", new Vector2(700, 640));
            UiFactory.CreateText(_box, "任务日志", 30, new Vector2(0, 280), new Vector2(300, 44),
                HorizontalAlignment.Center, UiFactory.TitleColor);
            UiFactory.CreateButton(_box, "×", new Vector2(320, 285), new Vector2(46, 46), () => Toggle(),
                new Color(0.6f, 0.25f, 0.25f));

            EventBus.QuestsChanged += Refresh;
            Refresh();
        }

        public override void _ExitTree()
        {
            EventBus.QuestsChanged -= Refresh;
            if (_active == this) _active = null;
        }

        private void Refresh()
        {
            foreach (var r in _rows) r.QueueFree();
            _rows.Clear();

            var session = GameManager.Instance.Session;
            int i = 0;
            foreach (var q in session.Quests)
            {
                if (!ConfigLoader.Quests.TryGetValue(q.questId, out var def)) continue;

                string stateText = q.status switch
                {
                    1 => $"进行中 ({q.progress}/{q.required})",
                    2 => "可提交 ✓",
                    3 => "已完成",
                    _ => "?",
                };
                Color stateColor = q.status switch
                {
                    2 => new Color(0.5f, 1f, 0.5f),
                    3 => new Color(1, 1, 1, 0.35f),
                    _ => new Color(1f, 0.9f, 0.6f),
                };

                var row = UiFactory.CreatePanel(_box, "Quest_" + q.questId, new Vector2(640, 84),
                    new Color(0.12f, 0.16f, 0.26f, q.status == 3 ? 0.5f : 1f));
                UiFactory.Reposition(row, new Vector2(640, 84), new Vector2(0, 200 - i * 94));
                _rows.Add(row);

                UiFactory.CreateText(row, def.name, 22, new Vector2(-120, 22), new Vector2(380, 30), HorizontalAlignment.Left);
                UiFactory.CreateText(row, def.description, 15, new Vector2(-120, -14), new Vector2(380, 42),
                    HorizontalAlignment.Left, new Color(1, 1, 1, 0.55f));
                UiFactory.CreateText(row, stateText, 18, new Vector2(230, 22), new Vector2(160, 30),
                    HorizontalAlignment.Right, stateColor);

                if (++i >= 6) break;
            }

            if (i == 0)
                _rows.Add(UiFactory.CreateText(_box, "暂无任务记录", 22, Vector2.Zero,
                    new Vector2(300, 40), HorizontalAlignment.Center, UiFactory.SubTextColor));
        }
    }
}
