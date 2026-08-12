using System.Collections.Generic;
using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Network;

namespace Aetherwing.Godot.UI
{
    /// <summary>背包面板（对应 Unity 版 InventoryPanel）：物品列表 + 使用/丢弃。自挂当前场景。</summary>
    public partial class InventoryPanel : CanvasLayer
    {
        private static InventoryPanel _active;
        private Control _root, _box;
        private readonly List<Node> _rows = new List<Node>();

        public static void Toggle()
        {
            if (_active != null && GodotObject.IsInstanceValid(_active)) { _active.QueueFree(); _active = null; return; }
            _active = new InventoryPanel { Name = "InventoryPanel", Layer = 120 };
            GameManager.Instance.GetTree().CurrentScene.AddChild(_active);
        }

        public override void _Ready()
        {
            _root = new Control { AnchorRight = 1, AnchorBottom = 1 };
            AddChild(_root);
            _box = UiFactory.CreateFramedPanel(_root, "Box", new Vector2(620, 640));
            UiFactory.CreateText(_box, "背 包", 30, new Vector2(0, 280), new Vector2(300, 44),
                HorizontalAlignment.Center, UiFactory.TitleColor);
            UiFactory.CreateButton(_box, "×", new Vector2(280, 285), new Vector2(46, 46), () => Toggle(),
                new Color(0.6f, 0.25f, 0.25f));

            EventBus.InventoryChanged += Refresh;
            Refresh();
        }

        public override void _ExitTree()
        {
            EventBus.InventoryChanged -= Refresh;
            if (_active == this) _active = null;
        }

        private void Refresh()
        {
            foreach (var r in _rows) r.QueueFree();
            _rows.Clear();

            var session = GameManager.Instance.Session;
            int i = 0;
            foreach (var item in session.Inventory)
            {
                if (!ConfigLoader.Items.TryGetValue(item.itemDefId, out var def)) continue;
                var row = UiFactory.CreatePanel(_box, "Item_" + item.id, new Vector2(560, 56), new Color(0.12f, 0.16f, 0.26f));
                UiFactory.Reposition(row, new Vector2(560, 56), new Vector2(0, 215 - i * 64));
                _rows.Add(row);

                UiFactory.CreateImage(row, SpriteLoader.LoadItemIcon(item.itemDefId), new Vector2(-250, 0), new Vector2(48, 48));
                UiFactory.CreateText(row, $"{def.name} ×{item.quantity}", 22, new Vector2(-80, 10),
                    new Vector2(300, 30), HorizontalAlignment.Left);
                UiFactory.CreateText(row, def.description, 14, new Vector2(-80, -14),
                    new Vector2(300, 22), HorizontalAlignment.Left, new Color(1, 1, 1, 0.45f));

                int invId = item.id;
                UiFactory.CreateButton(row, "使用", new Vector2(170, 0), new Vector2(80, 42),
                    () => UseItem(invId), new Color(0.3f, 0.55f, 0.35f));
                UiFactory.CreateButton(row, "丢弃", new Vector2(255, 0), new Vector2(70, 42),
                    () => DiscardItem(invId), new Color(0.5f, 0.3f, 0.3f));

                if (++i >= 8) break; // Demo 只显示前8格
            }

            if (i == 0)
                _rows.Add(UiFactory.CreateText(_box, "背包空空如也", 22, Vector2.Zero,
                    new Vector2(300, 40), HorizontalAlignment.Center, UiFactory.SubTextColor));
        }

        private async void UseItem(int inventoryItemId)
        {
            var session = GameManager.Instance.Session;
            var resp = await GameApi.UseItem(session.CharacterId, inventoryItemId);
            if (!resp.Ok) { ToastPanel.Show(resp.message); return; }

            switch (resp.data.effect)
            {
                case "heal": ToastPanel.Show($"恢复了 {resp.data.value} 点生命"); break;
                case "mana": ToastPanel.Show($"恢复了 {resp.data.value} 点法力"); break;
                case "morph":
                    string morphName = ConfigLoader.Morphs.TryGetValue(resp.data.morphId, out var m) ? m.name : resp.data.morphId;
                    ToastPanel.Show($"变身为「{morphName}」!");
                    break;
                case "capture":
                    ToastPanel.Show($"缔约成功! 获得飞灵「{resp.data.capturedPet?.nickname}」");
                    break;
                case "fashion":
                    ToastPanel.Show("习得新时装！可在「时装」面板穿戴");
                    break;
                case "teleport":
                    await session.RefreshCharacter();
                    GameManager.Instance.EnterMap(resp.data.teleportMapId);
                    return;
            }
            await session.RefreshCharacter();
            await session.RefreshInventory();
            await session.RefreshPets();
        }

        private async void DiscardItem(int inventoryItemId)
        {
            var session = GameManager.Instance.Session;
            var resp = await GameApi.DiscardItem(session.CharacterId, inventoryItemId, 1);
            if (resp.Ok) await session.RefreshInventory();
        }
    }
}
