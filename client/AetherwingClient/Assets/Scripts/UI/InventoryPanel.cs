using System.Collections.Generic;
using UnityEngine;

namespace Aetherwing.Client.UI
{
    /// <summary>背包面板：物品列表 + 使用/丢弃。</summary>
    public class InventoryPanel : MonoBehaviour
    {
        private static InventoryPanel _active;
        private RectTransform _box;
        private readonly List<GameObject> _rows = new List<GameObject>();

        public static void Toggle()
        {
            if (_active != null) { Destroy(_active.gameObject); _active = null; return; }
            var canvas = UiFactory.CreateCanvas("InventoryCanvas", 120);
            _active = canvas.gameObject.AddComponent<InventoryPanel>();
            _active.Build();
        }

        private void Build()
        {
            _box = UiFactory.CreatePanel(transform, "Box", new Vector2(620, 640),
                new Color(0.06f, 0.08f, 0.14f, 0.96f));
            UiFactory.CreateText(_box, "背 包", 30, new Vector2(0, 280), new Vector2(300, 44));
            UiFactory.CreateButton(_box, "×", new Vector2(280, 285), new Vector2(46, 46),
                () => Toggle(), new Color(0.6f, 0.25f, 0.25f));

            Core.EventBus.InventoryChanged += Refresh;
            Refresh();
        }

        private void Refresh()
        {
            foreach (var r in _rows) Destroy(r);
            _rows.Clear();

            var session = Core.GameManager.Instance.Session;
            int i = 0;
            foreach (var item in session.Inventory)
            {
                if (!Data.ConfigLoader.Items.TryGetValue(item.itemDefId, out var def)) continue;
                var row = UiFactory.CreatePanel(_box, "Item_" + item.id, new Vector2(560, 56),
                    new Color(0.12f, 0.16f, 0.26f));
                row.anchoredPosition = new Vector2(0, 215 - i * 64);
                _rows.Add(row.gameObject);

                UiFactory.CreateImage(row, Data.SpriteLoader.LoadItemIcon(item.itemDefId),
                    new Vector2(-250, 0), new Vector2(48, 48));
                UiFactory.CreateText(row, $"{def.name} ×{item.quantity}", 22,
                    new Vector2(-80, 10), new Vector2(300, 30), TextAnchor.MiddleLeft);
                UiFactory.CreateText(row, def.description, 14,
                    new Vector2(-80, -14), new Vector2(300, 22), TextAnchor.MiddleLeft,
                    new Color(1, 1, 1, 0.45f));

                int invId = item.id;
                UiFactory.CreateButton(row, "使用", new Vector2(170, 0), new Vector2(80, 42),
                    () => UseItem(invId), new Color(0.3f, 0.55f, 0.35f));
                UiFactory.CreateButton(row, "丢弃", new Vector2(255, 0), new Vector2(70, 42),
                    () => DiscardItem(invId), new Color(0.5f, 0.3f, 0.3f));

                if (++i >= 8) break; // Demo 只显示前8格，滚动列表二期再加
            }

            if (i == 0)
                _rows.Add(UiFactory.CreateText(_box, "背包空空如也", 22, Vector2.zero,
                    new Vector2(300, 40), TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.4f)).gameObject);
        }

        private async void UseItem(int inventoryItemId)
        {
            var session = Core.GameManager.Instance.Session;
            var resp = await Network.GameApi.UseItem(session.CharacterId, inventoryItemId);
            if (!resp.Ok) return;

            switch (resp.data.effect)
            {
                case "heal": ToastPanel.Show($"恢复了 {resp.data.value} 点生命"); break;
                case "mana": ToastPanel.Show($"恢复了 {resp.data.value} 点法力"); break;
                case "morph":
                    string morphName = Data.ConfigLoader.Morphs.TryGetValue(resp.data.morphId, out var m)
                        ? m.name : resp.data.morphId;
                    ToastPanel.Show($"变身为「{morphName}」!");
                    break;
                case "capture":
                    ToastPanel.Show($"缔约成功! 获得飞灵「{resp.data.capturedPet.nickname}」");
                    break;
                case "teleport":
                    await session.RefreshCharacter();
                    Core.GameManager.Instance.EnterMap(resp.data.teleportMapId);
                    return;
            }
            await session.RefreshCharacter();
            await session.RefreshInventory();
            await session.RefreshPets();
        }

        private async void DiscardItem(int inventoryItemId)
        {
            var session = Core.GameManager.Instance.Session;
            var resp = await Network.GameApi.DiscardItem(session.CharacterId, inventoryItemId, 1);
            if (resp.Ok) await session.RefreshInventory();
        }

        private void OnDestroy()
        {
            Core.EventBus.InventoryChanged -= Refresh;
            if (_active == this) _active = null;
        }
    }
}
