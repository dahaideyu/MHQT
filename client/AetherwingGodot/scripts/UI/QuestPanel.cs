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
        private VBoxContainer _rows;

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
            _box = HudStyle.Plate(_root, "Box", .5f, .5f, -370, -316, 740, 632, 26);
            HudStyle.Picture(_box, HudStyle.Icon(3), 24, 16, 54);
            HudStyle.Caption(_box, "任务日志", 92, 16, 360, 54, 30, HudStyle.Gold);
            var close = new Button { Name = "Close", Text = "×", Position = new Vector2(664, 17), Size = new Vector2(52, 52) };
            HudStyle.Dress(close);
            close.Pressed += Toggle;
            _box.AddChild(close);
            var scroll = new ScrollContainer
            {
                Position = new Vector2(26, 90), Size = new Vector2(688, 514),
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
            };
            _box.AddChild(scroll);
            _rows = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _rows.AddThemeConstantOverride("separation", 12);
            scroll.AddChild(_rows);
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
            foreach (var old in _rows.GetChildren()) old.QueueFree();
            int shown = 0;
            foreach (var quest in GameManager.Instance.Session.Quests)
            {
                if (!ConfigLoader.Quests.TryGetValue(quest.questId, out var def)) continue;
                string state = quest.status switch
                {
                    1 => $"进行中   {quest.progress} / {quest.required}",
                    2 => "可提交",
                    3 => "已完成",
                    _ => "未接取"
                };
                var row = new Panel { CustomMinimumSize = new Vector2(0, 118) };
                row.AddThemeStyleboxOverride("panel", HudStyle.Edge(new Color("1c3a43"), new Color("496369"), 14, 1));
                _rows.AddChild(row);
                HudStyle.Caption(row, def.name, 18, 7, 415, 38, 24, HudStyle.Text);
                HudStyle.Caption(row, state, 437, 7, 208, 38, 20,
                    quest.status == 2 ? HudStyle.Gold : HudStyle.Mint, HorizontalAlignment.Right);
                var detail = HudStyle.Caption(row, def.description, 18, 46, 628, 62, 19, HudStyle.Muted);
                detail.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                detail.MaxLinesVisible = 2;
                row.TooltipText = def.description;
                shown++;
            }
            if (shown == 0)
            {
                var empty = new Label { Text = "暂无任务记录", HorizontalAlignment = HorizontalAlignment.Center };
                empty.AddThemeFontSizeOverride("font_size", 22);
                _rows.AddChild(empty);
            }
        }
    }
}
