using System.Collections.Generic;
using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Network;

namespace Aetherwing.Godot.UI
{
    /// <summary>宠物面板（对应 Unity 版 PetPanel）：列表、出战切换、资质/成长展示、喂养。</summary>
    public partial class PetPanel : CanvasLayer
    {
        private static PetPanel _active;
        private Control _root, _box;
        private readonly List<Node> _rows = new List<Node>();

        public static void Toggle()
        {
            if (_active != null && GodotObject.IsInstanceValid(_active)) { _active.QueueFree(); _active = null; return; }
            _active = new PetPanel { Name = "PetPanel", Layer = 120 };
            GameManager.Instance.GetTree().CurrentScene.AddChild(_active);
        }

        public override void _Ready()
        {
            _root = new Control { AnchorRight = 1, AnchorBottom = 1 };
            AddChild(_root);
            _box = UiFactory.CreateFramedPanel(_root, "Box", new Vector2(760, 640));
            UiFactory.CreateText(_box, "飞灵伙伴", 30, new Vector2(0, 280), new Vector2(300, 44),
                HorizontalAlignment.Center, UiFactory.TitleColor);
            UiFactory.CreateButton(_box, "×", new Vector2(350, 285), new Vector2(46, 46), () => Toggle(),
                new Color(0.6f, 0.25f, 0.25f));

            EventBus.PetsChanged += Refresh;
            Refresh();
        }

        public override void _ExitTree()
        {
            EventBus.PetsChanged -= Refresh;
            if (_active == this) _active = null;
        }

        private void Refresh()
        {
            foreach (var r in _rows) r.QueueFree();
            _rows.Clear();

            var session = GameManager.Instance.Session;
            int i = 0;
            foreach (var pet in session.Pets)
            {
                var row = UiFactory.CreatePanel(_box, "Pet_" + pet.id, new Vector2(700, 120),
                    pet.isActive ? new Color(0.18f, 0.26f, 0.2f) : new Color(0.12f, 0.16f, 0.26f));
                UiFactory.Reposition(row, new Vector2(700, 120), new Vector2(0, 180 - i * 132));
                _rows.Add(row);

                string flyTag = pet.isFlying ? " ✈" : "";
                string activeTag = pet.isActive ? "  [出战中]" : "";
                UiFactory.CreateText(row, $"{pet.nickname}{flyTag}  Lv.{pet.level}{activeTag}", 24,
                    new Vector2(-160, 38), new Vector2(360, 32), HorizontalAlignment.Left, new Color(0.85f, 0.95f, 1f));
                UiFactory.CreateText(row,
                    $"攻 {pet.stats.attack}  防 {pet.stats.defense}  速 {pet.stats.speed}  HP {pet.stats.maxHp}   忠诚 {pet.loyalty}",
                    18, new Vector2(-160, 8), new Vector2(360, 26), HorizontalAlignment.Left);
                UiFactory.CreateText(row,
                    $"资质  体{pet.aptitudeHp:F2} 攻{pet.aptitudeAttack:F2} 防{pet.aptitudeDefense:F2} 速{pet.aptitudeSpeed:F2}   成长 {pet.growthRate:F2}",
                    16, new Vector2(-160, -18), new Vector2(380, 24), HorizontalAlignment.Left, new Color(1f, 0.85f, 0.5f));
                UiFactory.CreateText(row, $"经验 {pet.exp}/{pet.expToNext}", 14, new Vector2(-160, -42),
                    new Vector2(360, 20), HorizontalAlignment.Left, new Color(1, 1, 1, 0.4f));

                int petId = pet.id;
                bool isActive = pet.isActive;
                UiFactory.CreateButton(row, isActive ? "收回" : "出战", new Vector2(240, 25), new Vector2(100, 44),
                    () => SetActive(petId, isActive), isActive ? new Color(0.5f, 0.4f, 0.3f) : new Color(0.85f, 0.6f, 0.2f));
                UiFactory.CreateButton(row, "喂养", new Vector2(240, -28), new Vector2(100, 44),
                    () => Feed(petId), new Color(0.3f, 0.55f, 0.35f));
                if (pet.canEvolve)
                    UiFactory.CreateButton(row, "进化", new Vector2(120, 25), new Vector2(100, 44),
                        () => Evolve(petId), new Color(0.6f, 0.35f, 0.75f));
                else if (!string.IsNullOrEmpty(pet.evolvesToId))
                    UiFactory.CreateText(row, $"{pet.evolveLevel}级可进化", 14, new Vector2(120, 25),
                        new Vector2(100, 30), HorizontalAlignment.Center, new Color(1, 1, 1, 0.35f));

                if (++i >= 4) break;
            }

            if (i == 0)
                _rows.Add(UiFactory.CreateText(_box, "还没有飞灵伙伴，完成新手任务即可获得", 22, Vector2.Zero,
                    new Vector2(500, 40), HorizontalAlignment.Center, UiFactory.SubTextColor));
        }

        private async void SetActive(int petId, bool currentlyActive)
        {
            var session = GameManager.Instance.Session;
            var resp = await GameApi.SetActivePet(session.CharacterId, currentlyActive ? (int?)null : petId);
            if (resp.Ok)
            {
                await session.RefreshCharacter();
                await session.RefreshPets();
            }
        }

        private async void Evolve(int petId)
        {
            var session = GameManager.Instance.Session;
            var resp = await GameApi.EvolvePet(session.CharacterId, petId);
            if (resp.Ok)
            {
                ToastPanel.Show($"进化成功！{resp.data.nickname} 蜕变为全新的姿态！");
                await session.RefreshPets();
            }
            else
            {
                ToastPanel.Show(resp.message);
            }
        }

        private async void Feed(int petId)
        {
            var session = GameManager.Instance.Session;
            var food = session.Inventory.Find(it =>
                ConfigLoader.Items.TryGetValue(it.itemDefId, out var def) && def.itemType == "pet_food");
            if (food == null) { ToastPanel.Show("没有可用的宠物食品（灵果脯可由商店购买或怪物掉落）"); return; }

            var resp = await GameApi.FeedPet(session.CharacterId, petId, food.id);
            if (resp.Ok)
            {
                ToastPanel.Show($"喂养成功，{resp.data.nickname} 很开心!");
                await session.RefreshInventory();
                await session.RefreshPets();
            }
        }
    }
}
