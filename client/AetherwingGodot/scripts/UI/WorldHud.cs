using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Map;
using static Aetherwing.Godot.UI.HudStyle;

namespace Aetherwing.Godot.UI
{
    public partial class WorldHud : CanvasLayer
    {
        private PlayerController _player;
        private Label _name, _level, _gold, _hpText, _mpText, _morph, _mountLabel, _coords;
        private TextureRect _portrait;
        private ProgressBar _hp, _mp;
        private bool _mounted, _collapsed;
        private Vector2I? _lastCell;
        private Panel _tracker;
        private Button _trackerToggle;
        private readonly Label[] _titles = new Label[6], _counts = new Label[6];
        private int _tracked;

        public static WorldHud Create(Node parent, PlayerController player)
        {
            var hud = new WorldHud { Name = "WorldHud", _player = player };
            parent.AddChild(hud);
            return hud;
        }

        public override void _Ready()
        {
            Layer = 30;
            BuildVitals();
            BuildLocation();
            BuildActions();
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

        public override void _Process(double delta)
        {
            if (_player == null || !IsInstanceValid(_player)) return;
            var pos = _player.GlobalPosition;
            var cell = new Vector2I(Mathf.RoundToInt(pos.X), Mathf.RoundToInt(pos.Z));
            if (_lastCell == cell) return;
            _lastCell = cell;
            _coords.Text = $"({cell.X}, {cell.Y})";
        }

        private void BuildVitals()
        {
            var box = Plate(this, "Vitals", 0, 0, 24, 22, 388, 132, 24);
            _portrait = Picture(box, null, 12, 12, 108);
            _portrait.StretchMode = TextureRect.StretchModeEnum.Scale;
            _portrait.Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/hud_portrait.gdshader") };
            _name = Caption(box, "", 134, 9, 154, 38, 27, Text);
            _level = Caption(box, "", 286, 11, 82, 36, 22, Gold, HorizontalAlignment.Right);
            _hp = Meter(box, 51, new Color("d14a49"), out _hpText);
            _mp = Meter(box, 86, new Color("227eaf"), out _mpText);
            var coins = Plate(this, "Coins", 0, 0, 29, 162, 184, 44, 20);
            Caption(coins, "金币", 15, 1, 54, 40, 20, Gold);
            _gold = Caption(coins, "", 65, 1, 104, 40, 20, Text, HorizontalAlignment.Right);
            _morph = Caption(this, "", 224, 164, 380, 42, 21, Gold);
        }

        private static ProgressBar Meter(Panel parent, int y, Color fill, out Label value)
        {
            var bar = new ProgressBar
            {
                Position = new Vector2(133, y), Size = new Vector2(236, 26),
                ShowPercentage = false, MaxValue = 1, Step = 0.001,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            bar.AddThemeStyleboxOverride("background", Edge(new Color("091b22"), new Color("547071"), 11, 1));
            bar.AddThemeStyleboxOverride("fill", Edge(fill, fill.Lightened(0.21f), 11, 1));
            parent.AddChild(bar);
            value = Caption(parent, "", 133, y - 4, 236, 33, 18, Text, HorizontalAlignment.Center);
            return bar;
        }

        private void BuildLocation()
        {
            var mapId = (GetParent() as MapBootstrap)?.MapId ?? GameManager.Instance.Session.Character?.currentMapId;
            string location = mapId != null && ConfigLoader.Maps.TryGetValue(mapId, out var map) ? map.name : "九州";
            var place = Plate(this, "Location", 1, 0, -342, 22, 318, 62, 23);
            Caption(place, location, 21, 4, 165, 52, 26, Gold);
            _coords = Caption(place, "", 175, 5, 122, 50, 21, Mint, HorizontalAlignment.Right);
            _tracker = Plate(this, "QuestTracker", 1, 0, -342, 96, 318, 58);
            _trackerToggle = new Button { Name = "Toggle", Size = new Vector2(306, 48), Position = new Vector2(6, 5),
                Alignment = HorizontalAlignment.Right, TooltipText = "展开或收起任务" };
            Dress(_trackerToggle, flat: true);
            _tracker.AddChild(_trackerToggle);
            Picture(_trackerToggle, Icon(3), 9, 4, 40);
            Caption(_trackerToggle, "任务追踪", 61, 0, 160, 47, 23, Gold);
            _trackerToggle.Pressed += () => { _collapsed = !_collapsed; LayoutTracker(); };
            for (int i = 0; i < _titles.Length; i++)
            {
                _titles[i] = Caption(_tracker, "", 21, 56 + i * 36, 188, 35, 20, Text);
                _counts[i] = Caption(_tracker, "", 208, 56 + i * 36, 90, 35, 19, Mint, HorizontalAlignment.Right);
            }
        }

        private void LayoutTracker()
        {
            int rows = _collapsed ? 0 : Mathf.Max(_tracked, 1);
            _tracker.Size = new Vector2(318, 58 + (rows > 0 ? 12 + 36 * rows : 0));
            _trackerToggle.Text = _collapsed ? $"+  {_tracked}   " : "−   ";
            for (int i = 0; i < _titles.Length; i++)
            {
                _titles[i].Visible = i < rows;
                _counts[i].Visible = i < rows && _tracked > 0;
            }
        }

        private void BuildActions()
        {
            // Keep the approach to the gate and market NPCs visible between the two groups.
            var left = Plate(this, "MenuLeft", 0, 1, 24, -126, 408, 110, 26);
            var right = Plate(this, "MenuRight", 1, 1, -432, -126, 408, 110, 26);
            string[] names = { "背包", "技能", "宠物", "任务", "变身", "时装", "秘境", "骑乘" };
            System.Action[] actions = { InventoryPanel.Toggle, SkillPanel.Toggle, PetPanel.Toggle,
                QuestPanel.Toggle, MorphPanel.Toggle, FashionPanel.Toggle, DungeonPanel.Toggle, ToggleMount };
            for (int i = 0; i < names.Length; i++)
            {
                int slot = i;
                var tray = slot < 4 ? left : right;
                int column = slot % 4;
                var button = new Button
                {
                    Name = "Slot" + slot, Position = new Vector2(12 + 97 * column, 6),
                    Size = new Vector2(93, 98), TooltipText = names[slot]
                };
                Dress(button, flat: true);
                tray.AddChild(button);
                if (column != 0) Line(tray, 10 + 97 * column, 28, 1, 54);
                var icon = Picture(button, Icon(slot), 15, 2, 63);
                var label = Caption(button, names[slot], 0, 62, 93, 34, 22, Text, HorizontalAlignment.Center);
                if (slot == 7) _mountLabel = label;
                button.MouseEntered += () => icon.Position = new Vector2(15, -3);
                button.MouseExited += () => icon.Position = new Vector2(15, 2);
                button.Pressed += () => actions[slot]();
            }
        }

        private void ToggleMount()
        {
            _mounted = !_mounted;
            _player?.SetMounted(_mounted);
            _mountLabel.Text = _mounted ? "下坐骑" : "骑乘";
            _mountLabel.GetParent<Button>().TooltipText = _mountLabel.Text;
            ToastPanel.Show(_mounted ? "骑上飞宠，移速提升！" : "已下坐骑");
        }

        private void Refresh()
        {
            var session = GameManager.Instance.Session;
            var ch = session.Character;
            if (ch == null) return;
            _name.Text = ch.name;
            _level.Text = $"Lv.{ch.level}";
            _gold.Text = ch.gold.ToString("N0");
            _gold.MouseFilter = Control.MouseFilterEnum.Pass;
            _gold.TooltipText = _gold.Text;
            var fallback = ConfigLoader.Classes.TryGetValue(ch.classId, out var cls) ? cls.appearanceId : null;
            _portrait.Texture = SpriteLoader.LoadFirstAppearance(ch.appearanceId, fallback);
            if (_portrait.Material is ShaderMaterial portrait)
                portrait.SetShaderParameter("focus", ch.appearanceId == "app_class_tiewufeng" ?
                    new Vector2(0.57f, 0.31f) : new Vector2(0.5f, 0.33f));
            var s = ch.stats;
            _hp.Value = s?.maxHp > 0 ? (double)s.hp / s.maxHp : 0;
            _mp.Value = s?.maxMp > 0 ? (double)s.mp / s.maxMp : 0;
            _hpText.Text = s == null ? "生命" : $"生命  {s.hp} / {s.maxHp}";
            _mpText.Text = s == null ? "法力" : $"法力  {s.mp} / {s.maxMp}";

            _tracked = 0;
            foreach (var q in session.Quests)
            {
                if (q.status != 1 && q.status != 2) continue;
                if (!ConfigLoader.Quests.TryGetValue(q.questId, out var def)) continue;
                _titles[_tracked].Text = def.name;
                _counts[_tracked].Text = q.status == 2 ? "可提交" : $"{q.progress} / {q.required}";
                if (++_tracked == _titles.Length) break;
            }
            if (_tracked == 0) _titles[0].Text = "暂无进行中任务";
            LayoutTracker();
            bool active = !string.IsNullOrEmpty(ch.activeMorphId);
            _morph.Text = active && ConfigLoader.Morphs.TryGetValue(ch.activeMorphId, out var morph)
                ? $"变身 · {morph.name}  {ch.morphSecondsLeft / 60} 分钟" : "";
        }
    }
}
