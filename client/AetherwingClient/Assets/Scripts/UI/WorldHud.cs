using UnityEngine;
using UnityEngine.UI;

namespace Aetherwing.Client.UI
{
    /// <summary>地图场景常驻HUD：角色信息、任务追踪、功能按钮（背包/宠物/任务/变身/骑乘）。</summary>
    public class WorldHud : MonoBehaviour
    {
        private Text _charInfo;
        private Text _questTracker;
        private Text _morphInfo;
        private Map.PlayerController _player;

        public static WorldHud Create(Map.PlayerController player)
        {
            var canvas = UiFactory.CreateCanvas("WorldHud", 50);
            var hud = canvas.gameObject.AddComponent<WorldHud>();
            hud._player = player;
            hud.Build();
            return hud;
        }

        private void Build()
        {
            // 左上：角色信息
            var infoPanel = UiFactory.CreatePanel(transform, "CharInfo", new Vector2(330, 110),
                new Color(0, 0, 0, 0.55f));
            infoPanel.anchorMin = infoPanel.anchorMax = infoPanel.pivot = new Vector2(0, 1);
            infoPanel.anchoredPosition = new Vector2(16, -16);
            _charInfo = UiFactory.CreateText(infoPanel, "", 20, Vector2.zero,
                new Vector2(310, 100), TextAnchor.MiddleLeft);
            ((RectTransform)_charInfo.transform).offsetMin = new Vector2(12, 0);

            // 左侧：任务追踪
            var questPanel = UiFactory.CreatePanel(transform, "QuestTracker", new Vector2(330, 220),
                new Color(0, 0, 0, 0.45f));
            questPanel.anchorMin = questPanel.anchorMax = questPanel.pivot = new Vector2(0, 1);
            questPanel.anchoredPosition = new Vector2(16, -140);
            _questTracker = UiFactory.CreateText(questPanel, "", 18, Vector2.zero,
                new Vector2(310, 210), TextAnchor.UpperLeft, new Color(0.95f, 0.9f, 0.7f));
            ((RectTransform)_questTracker.transform).offsetMin = new Vector2(12, 4);

            // 顶部中央：变身状态
            _morphInfo = UiFactory.CreateText(transform, "", 22, Vector2.zero,
                new Vector2(500, 36), TextAnchor.MiddleCenter, new Color(0.8f, 0.6f, 1f));
            var morphRt = (RectTransform)_morphInfo.transform;
            morphRt.anchorMin = morphRt.anchorMax = morphRt.pivot = new Vector2(0.5f, 1);
            morphRt.anchoredPosition = new Vector2(0, -20);

            // 右下：功能按钮
            BuildBottomButtons();

            Core.EventBus.CharacterChanged += Refresh;
            Core.EventBus.QuestsChanged += Refresh;
            Refresh();
        }

        private void BuildBottomButtons()
        {
            var bar = UiFactory.CreatePanel(transform, "ButtonBar", new Vector2(560, 70),
                new Color(0, 0, 0, 0.4f));
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(1, 0);
            bar.anchoredPosition = new Vector2(-16, 16);

            UiFactory.CreateButton(bar, "背包", new Vector2(-220, 0), new Vector2(90, 50),
                () => InventoryPanel.Toggle());
            UiFactory.CreateButton(bar, "宠物", new Vector2(-115, 0), new Vector2(90, 50),
                () => PetPanel.Toggle());
            UiFactory.CreateButton(bar, "任务", new Vector2(-10, 0), new Vector2(90, 50),
                () => QuestPanel.Toggle());
            UiFactory.CreateButton(bar, "骑乘", new Vector2(95, 0), new Vector2(90, 50), ToggleMount,
                new Color(0.3f, 0.55f, 0.45f));
            UiFactory.CreateButton(bar, "解除变身", new Vector2(205, 0), new Vector2(110, 50), RevertMorph,
                new Color(0.5f, 0.35f, 0.6f));
        }

        private void ToggleMount()
        {
            var session = Core.GameManager.Instance.Session;
            if (_player.IsMounted)
            {
                _player.SetMounted(false);
                ToastPanel.Show("已下骑");
                return;
            }
            var flyingPet = session.Pets.Find(p => p.isActive && p.isFlying);
            if (flyingPet == null)
            {
                ToastPanel.Show("出战宠物不是飞行系，无法骑乘");
                return;
            }
            _player.SetMounted(true, flyingPet.nickname);
            ToastPanel.Show($"骑上了 {flyingPet.nickname}，移动速度提升!");
        }

        private async void RevertMorph()
        {
            var session = Core.GameManager.Instance.Session;
            if (string.IsNullOrEmpty(session.Character.activeMorphId))
            {
                ToastPanel.Show("当前没有变身");
                return;
            }
            var resp = await Network.GameApi.RevertMorph(session.CharacterId);
            if (resp.Ok)
            {
                await session.RefreshCharacter();
                ToastPanel.Show("已解除变身");
            }
        }

        private void Refresh()
        {
            var session = Core.GameManager.Instance.Session;
            var c = session.Character;
            if (c == null) return;

            string className = Data.ConfigLoader.Classes.TryGetValue(c.classId, out var cls) ? cls.name : c.classId;
            _charInfo.text = $"{c.name}  {className}  Lv.{c.level}\n" +
                             $"HP {c.stats.hp}/{c.stats.maxHp}   MP {c.stats.mp}/{c.stats.maxMp}\n" +
                             $"经验 {c.exp}/{c.expToNext}   金币 {c.gold}";

            // 任务追踪
            var sb = new System.Text.StringBuilder("【任务】\n");
            int shown = 0;
            foreach (var q in session.Quests)
            {
                if (q.status != 1 && q.status != 2) continue;
                if (!Data.ConfigLoader.Quests.TryGetValue(q.questId, out var def)) continue;
                string state = q.status == 2 ? "[可提交]" : $"({q.progress}/{q.required})";
                sb.AppendLine($"· {def.name} {state}");
                if (++shown >= 6) break;
            }
            if (shown == 0) sb.AppendLine("（无进行中任务，找村里的NPC聊聊吧）");
            _questTracker.text = sb.ToString();

            // 变身状态
            _morphInfo.text = !string.IsNullOrEmpty(c.activeMorphId) &&
                              Data.ConfigLoader.Morphs.TryGetValue(c.activeMorphId, out var morph)
                ? $"◈ 变身中: {morph.name}（剩余 {c.morphSecondsLeft / 60} 分钟）"
                : "";
        }

        private void OnDestroy()
        {
            Core.EventBus.CharacterChanged -= Refresh;
            Core.EventBus.QuestsChanged -= Refresh;
        }
    }
}
