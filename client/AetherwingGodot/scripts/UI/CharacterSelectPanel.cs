using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Data;

namespace Aetherwing.Godot.UI
{
    /// <summary>
    /// 角色选择 + 创建（逆命重构版）：数据驱动——sects.json 6 门派按钮（五行配色）→
    /// 选派后展示男/女两张角色卡（命途/人设/台词）→ 选角创建。
    /// </summary>
    public partial class CharacterSelectPanel : Control
    {
        private Control _box;
        private LineEdit _nameInput;
        private string _selectedSectId;
        private string _selectedClassId;
        private Label _status;
        private readonly List<Node> _entries = new List<Node>();
        private readonly List<Node> _cards = new List<Node>();

        /// <summary>五行配色（门派按钮/角色卡描边）。</summary>
        private static Color ElementColor(string element) => element switch
        {
            "metal" => new Color(0.72f, 0.62f, 0.28f),
            "wood" => new Color(0.3f, 0.58f, 0.3f),
            "water" => new Color(0.25f, 0.45f, 0.72f),
            "fire" => new Color(0.72f, 0.3f, 0.22f),
            "earth" => new Color(0.6f, 0.45f, 0.25f),
            _ => new Color(0.48f, 0.38f, 0.65f), // 无属性=玄紫
        };

        public static CharacterSelectPanel Create(Node parent)
        {
            var panel = new CharacterSelectPanel { Name = "CharacterSelectPanel" };
            panel.AnchorRight = 1; panel.AnchorBottom = 1;
            parent.AddChild(panel);
            panel.Build();
            return panel;
        }

        private async void Build()
        {
            _box = UiFactory.CreateFramedPanel(this, "Box", new Vector2(980, 620));
            UiFactory.CreateText(_box, "选择逆命者", 34, new Vector2(0, 270), new Vector2(400, 46),
                HorizontalAlignment.Center, UiFactory.TitleColor);
            _status = UiFactory.CreateText(_box, "加载中…", 17, new Vector2(0, 232),
                new Vector2(880, 30), HorizontalAlignment.Center, new Color(1f, 0.7f, 0.7f));

            await RefreshList();
            BuildCreateSection();
        }

        private async Task RefreshList()
        {
            foreach (var e in _entries) e.QueueFree();
            _entries.Clear();

            var resp = await GameApi.ListCharacters();
            if (!resp.Ok) { _status.Text = resp.message; return; }
            _status.Text = "";

            for (int i = 0; i < resp.data.Count && i < 3; i++)
            {
                var c = resp.data[i];
                string desc = c.classId;
                if (ConfigLoader.Classes.TryGetValue(c.classId, out var cls))
                {
                    string sectName = cls.sectId != null &&
                        ConfigLoader.Sects.TryGetValue(cls.sectId, out var sect) ? sect.name : "";
                    desc = $"{sectName}·{cls.name}";
                }
                var entry = UiFactory.CreatePanel(_box, "Char_" + c.id, new Vector2(860, 58),
                    new Color(0.12f, 0.16f, 0.26f));
                SetEntryPos(entry, new Vector2(0, 186 - i * 66), new Vector2(860, 58));
                _entries.Add(entry);

                UiFactory.CreateText(entry, $"{c.name}    {desc}  Lv.{c.level}", 22,
                    new Vector2(-120, 0), new Vector2(540, 54), HorizontalAlignment.Left);

                int id = c.id;
                UiFactory.CreateButton(entry, "进入游戏", new Vector2(330, 0), new Vector2(140, 44),
                    () => EnterGame(id), new Color(0.85f, 0.6f, 0.2f));
            }
        }

        // 把一个已 CreatePanel(居中) 的条目重定位到 box 内指定中心偏移
        private static void SetEntryPos(Control entry, Vector2 centerOffset, Vector2 size)
        {
            entry.AnchorLeft = 0.5f; entry.AnchorTop = 0.5f; entry.AnchorRight = 0.5f; entry.AnchorBottom = 0.5f;
            entry.OffsetLeft = centerOffset.X - size.X / 2;
            entry.OffsetRight = centerOffset.X + size.X / 2;
            entry.OffsetTop = -centerOffset.Y - size.Y / 2;
            entry.OffsetBottom = -centerOffset.Y + size.Y / 2;
        }

        private void BuildCreateSection()
        {
            UiFactory.CreateText(_box, "—— 择一门派，写下命运的第一笔 ——", 19, new Vector2(0, -12),
                new Vector2(500, 32), HorizontalAlignment.Center, new Color(1, 1, 1, 0.55f));

            // 6 门派按钮（五行配色，数据驱动）
            var sects = ConfigLoader.Sects.Values.ToList();
            float startX = -(sects.Count - 1) * 0.5f * 150f;
            for (int i = 0; i < sects.Count; i++)
            {
                var sect = sects[i];
                UiFactory.CreateButton(_box, sect.name, new Vector2(startX + i * 150f, -58),
                    new Vector2(138, 46), () => SelectSect(sect.id), ElementColor(sect.element));
            }

            _nameInput = UiFactory.CreateInput(_box, "角色名", new Vector2(-220, -272), new Vector2(280, 46));
            UiFactory.CreateButton(_box, "创建角色", new Vector2(200, -272), new Vector2(160, 46), OnCreate,
                new Color(0.3f, 0.6f, 0.4f));

            // 默认选中第一个门派
            if (sects.Count > 0) SelectSect(sects[0].id);
        }

        /// <summary>选派 → 展示该派男/女两张角色卡。</summary>
        private void SelectSect(string sectId)
        {
            _selectedSectId = sectId;
            foreach (var c in _cards) c.QueueFree();
            _cards.Clear();

            var sect = ConfigLoader.Sects[sectId];
            var members = ConfigLoader.Classes.Values
                .Where(c => c.sectId == sectId)
                .OrderBy(c => c.gender) // f 在前
                .ToList();

            for (int i = 0; i < members.Count && i < 2; i++)
            {
                var m = members[i];
                float x = members.Count > 1 ? (i == 0 ? -225 : 225) : 0;
                var card = UiFactory.CreatePanel(_box, "Card_" + m.id, new Vector2(430, 150),
                    ElementColor(sect.element) * new Color(1, 1, 1, 0.35f));
                SetEntryPos(card, new Vector2(x, -158), new Vector2(430, 150));
                _cards.Add(card);

                string genderMark = m.gender == "f" ? "♀" : "♂";
                UiFactory.CreateText(card, $"{m.name} {genderMark}", 24, new Vector2(-60, 52),
                    new Vector2(280, 34), HorizontalAlignment.Left, UiFactory.TitleColor);
                UiFactory.CreateText(card, m.routeName ?? "", 17, new Vector2(-60, 22),
                    new Vector2(280, 26), HorizontalAlignment.Left, new Color(1f, 0.9f, 0.6f));
                var lore = UiFactory.CreateText(card, m.lore ?? "", 14, new Vector2(0, -22),
                    new Vector2(400, 58), HorizontalAlignment.Left, new Color(1, 1, 1, 0.85f));
                lore.AutowrapMode = TextServer.AutowrapMode.WordSmart;

                string classId = m.id;
                string display = m.name;
                UiFactory.CreateButton(card, "选TA", new Vector2(165, 48), new Vector2(84, 40),
                    () =>
                    {
                        _selectedClassId = classId;
                        _status.Text = $"已选: {sect.name}·{display}（{m.routeName}）";
                    }, new Color(0.85f, 0.6f, 0.2f));
            }

            // 默认选中第一张卡
            if (members.Count > 0)
            {
                _selectedClassId = members[0].id;
                _status.Text = $"已选: {sect.name}·{members[0].name}（{members[0].routeName}）";
            }
        }

        private async void OnCreate()
        {
            if (string.IsNullOrEmpty(_selectedClassId)) { _status.Text = "请先选择角色"; return; }
            var resp = await GameApi.CreateCharacter(_nameInput.Text.Trim(), _selectedClassId);
            if (!resp.Ok) { _status.Text = resp.message; return; }
            _status.Text = $"角色「{resp.data.name}」创建成功";
            await RefreshList();
        }

        private async void EnterGame(int characterId)
        {
            var resp = await GameApi.SelectCharacter(characterId);
            if (!resp.Ok) { _status.Text = resp.message; return; }

            var session = GameManager.Instance.Session;
            session.Character = resp.data;
            await session.RefreshAll();

            QueueFree();
            GameManager.Instance.EnterMap(resp.data.currentMapId);
        }
    }
}
