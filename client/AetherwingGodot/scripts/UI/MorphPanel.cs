using System.Collections.Generic;
using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Network;

namespace Aetherwing.Godot.UI
{
    /// <summary>
    /// 变身面板：展示当前变身状态 + 已解锁形态列表 + 解除变身。
    /// 变身的「激活」走背包使用变身卡（UseItem effect=morph），此面板只读+解除。
    /// </summary>
    public partial class MorphPanel : CanvasLayer
    {
        private static MorphPanel _active;
        private Control _root, _box;
        private readonly List<Node> _rows = new List<Node>();

        public static void Toggle()
        {
            if (_active != null && GodotObject.IsInstanceValid(_active)) { _active.QueueFree(); _active = null; return; }
            _active = new MorphPanel { Name = "MorphPanel", Layer = 120 };
            GameManager.Instance.GetTree().CurrentScene.AddChild(_active);
        }

        public override void _Ready()
        {
            _root = new Control { AnchorRight = 1, AnchorBottom = 1 };
            AddChild(_root);
            _box = UiFactory.CreateFramedPanel(_root, "Box", new Vector2(620, 560));
            UiFactory.CreateText(_box, "变 身", 30, new Vector2(0, 240), new Vector2(300, 44),
                HorizontalAlignment.Center, UiFactory.TitleColor);
            UiFactory.CreateButton(_box, "×", new Vector2(280, 245), new Vector2(46, 46), () => Toggle(),
                new Color(0.6f, 0.25f, 0.25f));

            EventBus.MorphChanged += Reload;
            Reload();
        }

        public override void _ExitTree()
        {
            EventBus.MorphChanged -= Reload;
            if (_active == this) _active = null;
        }

        private async void Reload()
        {
            foreach (var r in _rows) r.QueueFree();
            _rows.Clear();

            var session = GameManager.Instance.Session;
            var resp = await GameApi.MorphList(session.CharacterId);
            if (!resp.Ok)
            {
                _rows.Add(UiFactory.CreateText(_box, resp.message, 20, Vector2.Zero, new Vector2(400, 36),
                    HorizontalAlignment.Center, UiFactory.SubTextColor));
                return;
            }
            var state = resp.data;

            // 当前状态
            string cur = !string.IsNullOrEmpty(state.activeMorphId) &&
                         ConfigLoader.Morphs.TryGetValue(state.activeMorphId, out var am)
                ? $"◈ 变身中: {am.name}（剩余 {state.secondsLeft / 60} 分 {state.secondsLeft % 60} 秒）"
                : "未变身";
            _rows.Add(UiFactory.CreateText(_box, cur, 22, new Vector2(0, 180), new Vector2(560, 32),
                HorizontalAlignment.Center, new Color(0.8f, 0.6f, 1f)));

            // 已解锁形态
            var unlocked = state.unlockedMorphIds ?? new List<string>();
            int i = 0;
            foreach (var morphId in unlocked)
            {
                if (!ConfigLoader.Morphs.TryGetValue(morphId, out var def)) continue;
                var row = UiFactory.CreatePanel(_box, "Morph_" + morphId, new Vector2(560, 70), new Color(0.12f, 0.16f, 0.26f));
                UiFactory.Reposition(row, new Vector2(560, 70), new Vector2(0, 120 - i * 80));
                _rows.Add(row);

                UiFactory.CreateImage(row, SpriteLoader.LoadAppearance(def.appearanceId), new Vector2(-230, 0), new Vector2(54, 54));
                UiFactory.CreateText(row, def.name, 22, new Vector2(-60, 12), new Vector2(320, 28), HorizontalAlignment.Left);
                UiFactory.CreateText(row, def.description, 14, new Vector2(-60, -14), new Vector2(320, 24),
                    HorizontalAlignment.Left, new Color(1, 1, 1, 0.45f));
                if (++i >= 4) break;
            }
            if (i == 0)
                _rows.Add(UiFactory.CreateText(_box, "尚未解锁任何变身形态", 20, new Vector2(0, 60),
                    new Vector2(420, 32), HorizontalAlignment.Center, UiFactory.SubTextColor));

            _rows.Add(UiFactory.CreateText(_box, "提示：在背包中使用变身卡可激活对应形态", 14, new Vector2(0, -170),
                new Vector2(540, 24), HorizontalAlignment.Center, UiFactory.SubTextColor));

            bool morphed = !string.IsNullOrEmpty(state.activeMorphId);
            _rows.Add(UiFactory.CreateButton(_box, morphed ? "解除变身" : "（未变身）", new Vector2(0, -215),
                new Vector2(180, 50), morphed ? Revert : null, new Color(0.5f, 0.35f, 0.6f)));
        }

        private async void Revert()
        {
            var session = GameManager.Instance.Session;
            var resp = await GameApi.RevertMorph(session.CharacterId);
            if (resp.Ok)
            {
                ToastPanel.Show("已解除变身");
                await session.RefreshCharacter();
                EventBus.RaiseMorphChanged();
            }
        }
    }
}
