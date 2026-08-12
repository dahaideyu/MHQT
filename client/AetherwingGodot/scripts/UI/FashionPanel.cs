using System.Collections.Generic;
using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Network;

namespace Aetherwing.Godot.UI
{
    /// <summary>
    /// 时装面板：全部时装列表（品质/加成/拥有状态）+ 穿戴/卸下。
    /// 解锁走背包使用时装礼盒（UseItem effect=fashion）；列表数据由服务端自包含下发。
    /// </summary>
    public partial class FashionPanel : CanvasLayer
    {
        private static FashionPanel _active;
        private Control _root, _box;
        private readonly List<Node> _rows = new List<Node>();

        public static void Toggle()
        {
            if (_active != null && GodotObject.IsInstanceValid(_active)) { _active.QueueFree(); _active = null; return; }
            _active = new FashionPanel { Name = "FashionPanel", Layer = 120 };
            GameManager.Instance.GetTree().CurrentScene.AddChild(_active);
        }

        public override void _Ready()
        {
            _root = new Control { AnchorRight = 1, AnchorBottom = 1 };
            AddChild(_root);
            _box = UiFactory.CreateFramedPanel(_root, "Box", new Vector2(660, 600));
            UiFactory.CreateText(_box, "时 装", 30, new Vector2(0, 260), new Vector2(300, 44),
                HorizontalAlignment.Center, UiFactory.TitleColor);
            UiFactory.CreateButton(_box, "×", new Vector2(300, 265), new Vector2(46, 46), () => Toggle(),
                new Color(0.6f, 0.25f, 0.25f));

            Reload();
        }

        public override void _ExitTree()
        {
            if (_active == this) _active = null;
        }

        private static string BonusText(FashionEntry f)
        {
            var parts = new List<string>();
            if (f.attackPct > 0) parts.Add($"攻击+{(int)System.Math.Round(f.attackPct * 100)}%");
            if (f.defensePct > 0) parts.Add($"防御+{(int)System.Math.Round(f.defensePct * 100)}%");
            if (f.hpPct > 0) parts.Add($"生命+{(int)System.Math.Round(f.hpPct * 100)}%");
            if (f.speedPct > 0) parts.Add($"速度+{(int)System.Math.Round(f.speedPct * 100)}%");
            return string.Join("  ", parts);
        }

        private async void Reload()
        {
            foreach (var r in _rows) r.QueueFree();
            _rows.Clear();

            var session = GameManager.Instance.Session;
            var resp = await GameApi.FashionList(session.CharacterId);
            if (!resp.Ok)
            {
                _rows.Add(UiFactory.CreateText(_box, resp.message, 20, Vector2.Zero, new Vector2(400, 36),
                    HorizontalAlignment.Center, UiFactory.SubTextColor));
                return;
            }
            var list = resp.data;

            // 当前穿戴状态
            string cur = "未穿戴时装";
            if (!string.IsNullOrEmpty(list.equippedFashionId))
            {
                var eq = list.fashions?.Find(f => f.fashionId == list.equippedFashionId);
                if (eq != null) cur = $"◈ 当前穿戴: {eq.name}";
            }
            _rows.Add(UiFactory.CreateText(_box, cur, 22, new Vector2(0, 205), new Vector2(560, 32),
                HorizontalAlignment.Center, new Color(0.85f, 0.55f, 0.2f)));

            int i = 0;
            foreach (var f in list.fashions ?? new List<FashionEntry>())
            {
                var row = UiFactory.CreatePanel(_box, "Fashion_" + f.fashionId, new Vector2(600, 100), new Color(0.12f, 0.16f, 0.26f));
                UiFactory.Reposition(row, new Vector2(600, 100), new Vector2(0, 125 - i * 112));
                _rows.Add(row);

                // 立绘：时装美术缺失时回退本角色职业立绘
                var ch = session.Character;
                string clsAppearance = ch != null && ConfigLoader.Classes.TryGetValue(ch.classId, out var cls)
                    ? cls.appearanceId : null;
                var tex = SpriteLoader.LoadFirstAppearance(f.appearanceId, clsAppearance);
                var icon = UiFactory.CreateImage(row, tex, new Vector2(-255, 0), new Vector2(76, 76));
                if (!f.owned) icon.Modulate = new Color(0.35f, 0.35f, 0.35f); // 未拥有置灰

                UiFactory.CreateText(row, $"{f.name}  {new string('★', f.quality)}", 22, new Vector2(-70, 30),
                    new Vector2(340, 28), HorizontalAlignment.Left,
                    f.quality >= 3 ? new Color(1f, 0.75f, 0.3f) : Colors.White);
                UiFactory.CreateText(row, BonusText(f), 17, new Vector2(-70, 2),
                    new Vector2(340, 24), HorizontalAlignment.Left, new Color(0.55f, 0.9f, 0.6f));
                UiFactory.CreateText(row, f.description, 13, new Vector2(-70, -28),
                    new Vector2(340, 36), HorizontalAlignment.Left, new Color(1, 1, 1, 0.45f));

                string fid = f.fashionId;
                if (f.equipped)
                    _rows.Add(UiFactory.CreateButton(row, "卸下", new Vector2(240, 0), new Vector2(96, 44),
                        () => Unequip(), new Color(0.5f, 0.35f, 0.6f)));
                else if (f.owned)
                    _rows.Add(UiFactory.CreateButton(row, "穿戴", new Vector2(240, 0), new Vector2(96, 44),
                        () => Equip(fid), new Color(0.3f, 0.55f, 0.35f)));
                else
                {
                    var btn = UiFactory.CreateButton(row, "未拥有", new Vector2(240, 0), new Vector2(96, 44),
                        null, new Color(0.3f, 0.3f, 0.3f));
                    btn.Disabled = true;
                    _rows.Add(btn);
                }
                if (++i >= 4) break;
            }

            _rows.Add(UiFactory.CreateText(_box, "提示：使用背包中的时装礼盒可解锁时装，穿戴后外观与属性立即生效", 14,
                new Vector2(0, -262), new Vector2(600, 24), HorizontalAlignment.Center, UiFactory.SubTextColor));
        }

        private async void Equip(string fashionId)
        {
            var session = GameManager.Instance.Session;
            var resp = await GameApi.FashionEquip(session.CharacterId, fashionId);
            if (!resp.Ok) { ToastPanel.Show(resp.message); return; }
            ToastPanel.Show("已穿戴时装，属性提升！");
            await session.RefreshCharacter();
            Reload();
        }

        private async void Unequip()
        {
            var session = GameManager.Instance.Session;
            var resp = await GameApi.FashionUnequip(session.CharacterId);
            if (!resp.Ok) { ToastPanel.Show(resp.message); return; }
            ToastPanel.Show("已卸下时装");
            await session.RefreshCharacter();
            Reload();
        }
    }
}
