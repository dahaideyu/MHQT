using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Map;
using Aetherwing.Godot.Network;

namespace Aetherwing.Godot.UI
{
    /// <summary>
    /// 地图场景常驻 HUD（对应 Unity 版 WorldHud）：角色信息 + HP/MP + 功能按钮。
    /// 骑乘按钮接 PlayerController；背包/宠物/任务/变身在阶段5 接入面板（暂占位提示）。
    /// </summary>
    public partial class WorldHud : CanvasLayer
    {
        private PlayerController _player;
        private Label _info;
        private Label _quest, _morph;
        private ProgressBar _hp, _mp;
        private Button _mountBtn;
        private bool _mounted;

        public static WorldHud Create(Node parent, PlayerController player)
        {
            var hud = new WorldHud { Name = "WorldHud", _player = player };
            parent.AddChild(hud);
            return hud;
        }

        public override void _Ready()
        {
            Layer = 30;
            BuildCharacterPanel();
            BuildQuestTracker();
            BuildMorphStatus();
            BuildButtons();
            EventBus.CharacterChanged += Refresh;
            EventBus.QuestsChanged += Refresh;
            EventBus.MorphChanged += Refresh;
            Refresh();
        }

        public override void _ExitTree()
        {
            EventBus.CharacterChanged -= Refresh;
            EventBus.QuestsChanged -= Refresh;
            EventBus.MorphChanged -= Refresh;
        }

        private void BuildQuestTracker()
        {
            var box = new PanelContainer
            {
                AnchorLeft = 0, AnchorTop = 0,
                OffsetLeft = 20, OffsetTop = 132, OffsetRight = 320, OffsetBottom = 320,
            };
            var sb = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.45f) };
            sb.CornerRadiusTopLeft = sb.CornerRadiusTopRight = sb.CornerRadiusBottomLeft = sb.CornerRadiusBottomRight = 8;
            sb.ContentMarginLeft = sb.ContentMarginRight = 12; sb.ContentMarginTop = sb.ContentMarginBottom = 8;
            box.AddThemeStyleboxOverride("panel", sb);
            AddChild(box);

            _quest = new Label { VerticalAlignment = VerticalAlignment.Top, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            _quest.AddThemeFontSizeOverride("font_size", 16);
            _quest.AddThemeColorOverride("font_color", new Color(0.95f, 0.9f, 0.7f));
            box.AddChild(_quest);
        }

        private void BuildMorphStatus()
        {
            _morph = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                AnchorLeft = 0.5f, AnchorTop = 0, AnchorRight = 0.5f,
                OffsetLeft = -260, OffsetRight = 260, OffsetTop = 16, OffsetBottom = 52,
            };
            _morph.AddThemeFontSizeOverride("font_size", 22);
            _morph.AddThemeColorOverride("font_color", new Color(0.8f, 0.6f, 1f));
            AddChild(_morph);
        }

        private void BuildCharacterPanel()
        {
            var box = new PanelContainer
            {
                AnchorLeft = 0, AnchorTop = 0,
                OffsetLeft = 20, OffsetTop = 20, OffsetRight = 320, OffsetBottom = 120,
            };
            var sb = new StyleBoxFlat { BgColor = new Color(0.06f, 0.08f, 0.14f, 0.85f) };
            sb.CornerRadiusTopLeft = sb.CornerRadiusTopRight =
                sb.CornerRadiusBottomLeft = sb.CornerRadiusBottomRight = 8;
            sb.ContentMarginLeft = sb.ContentMarginRight = 14;
            sb.ContentMarginTop = sb.ContentMarginBottom = 10;
            box.AddThemeStyleboxOverride("panel", sb);
            AddChild(box);

            var vb = new VBoxContainer();
            vb.AddThemeConstantOverride("separation", 6);
            box.AddChild(vb);

            _info = new Label();
            _info.AddThemeFontSizeOverride("font_size", 20);
            _info.AddThemeColorOverride("font_color", Colors.White);
            vb.AddChild(_info);

            _hp = MakeBar(vb, new Color(0.85f, 0.25f, 0.25f));
            _mp = MakeBar(vb, new Color(0.25f, 0.45f, 0.9f));
        }

        private static ProgressBar MakeBar(Node parent, Color color)
        {
            var bar = new ProgressBar { CustomMinimumSize = new Vector2(280, 18), ShowPercentage = false, MaxValue = 1 };
            var bg = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.5f) };
            var fg = new StyleBoxFlat { BgColor = color };
            bg.CornerRadiusTopLeft = bg.CornerRadiusTopRight = bg.CornerRadiusBottomLeft = bg.CornerRadiusBottomRight = 4;
            fg.CornerRadiusTopLeft = fg.CornerRadiusTopRight = fg.CornerRadiusBottomLeft = fg.CornerRadiusBottomRight = 4;
            bar.AddThemeStyleboxOverride("background", bg);
            bar.AddThemeStyleboxOverride("fill", fg);
            parent.AddChild(bar);
            return bar;
        }

        private void BuildButtons()
        {
            var row = new HBoxContainer
            {
                AnchorLeft = 1, AnchorTop = 1, AnchorRight = 1, AnchorBottom = 1,
                OffsetLeft = -900, OffsetTop = -70, OffsetRight = -20, OffsetBottom = -20,
                Alignment = BoxContainer.AlignmentMode.End,
            };
            row.AddThemeConstantOverride("separation", 10);
            AddChild(row);

            AddButton(row, "背包", InventoryPanel.Toggle);
            AddButton(row, "技能", SkillPanel.Toggle);
            AddButton(row, "宠物", PetPanel.Toggle);
            AddButton(row, "任务", QuestPanel.Toggle);
            AddButton(row, "变身", MorphPanel.Toggle);
            AddButton(row, "时装", FashionPanel.Toggle);
            AddButton(row, "秘境", DungeonPanel.Toggle);
            _mountBtn = AddButton(row, "骑乘", ToggleMount);
        }

        private static Button AddButton(Node parent, string text, System.Action onClick)
        {
            var btn = new Button { Text = text, CustomMinimumSize = new Vector2(96, 48) };
            btn.AddThemeFontSizeOverride("font_size", 20);
            if (!UiFactory.ApplySkin(btn))
            {
                var c = new Color(0.2f, 0.32f, 0.55f);
                var sb = new StyleBoxFlat { BgColor = c };
                sb.CornerRadiusTopLeft = sb.CornerRadiusTopRight = sb.CornerRadiusBottomLeft = sb.CornerRadiusBottomRight = 6;
                btn.AddThemeStyleboxOverride("normal", sb);
            }
            btn.Pressed += () => onClick();
            parent.AddChild(btn);
            return btn;
        }

        private void ToggleMount()
        {
            _mounted = !_mounted;
            _player?.SetMounted(_mounted);
            _mountBtn.Text = _mounted ? "下坐骑" : "骑乘";
            ToastPanel.Show(_mounted ? "骑上飞宠，移速提升！" : "已下坐骑");
        }

        private void Refresh()
        {
            var ch = GameManager.Instance.Session.Character;
            if (ch == null) return;
            string cls = Data.ConfigLoader.Classes.TryGetValue(ch.classId, out var c) ? c.name : ch.classId;
            _info.Text = $"{ch.name}   {cls} Lv.{ch.level}   金币 {ch.gold}";
            var s = ch.stats;
            if (s != null)
            {
                _hp.Value = s.maxHp > 0 ? (double)s.hp / s.maxHp : 0;
                _mp.Value = s.maxMp > 0 ? (double)s.mp / s.maxMp : 0;
            }

            // 任务追踪
            var session = GameManager.Instance.Session;
            var sb = new System.Text.StringBuilder("【任务】\n");
            int shown = 0;
            foreach (var q in session.Quests)
            {
                if (q.status != 1 && q.status != 2) continue;
                if (!Data.ConfigLoader.Quests.TryGetValue(q.questId, out var def)) continue;
                string state = q.status == 2 ? "[可提交]" : $"({q.progress}/{q.required})";
                sb.Append($"· {def.name} {state}\n");
                if (++shown >= 6) break;
            }
            if (shown == 0) sb.Append("（无进行中任务，找村里的 NPC 聊聊吧）");
            _quest.Text = sb.ToString();

            // 变身状态
            _morph.Text = !string.IsNullOrEmpty(ch.activeMorphId) &&
                          Data.ConfigLoader.Morphs.TryGetValue(ch.activeMorphId, out var morph)
                ? $"◈ 变身中: {morph.name}（剩余 {ch.morphSecondsLeft / 60} 分钟）"
                : "";
        }
    }
}
