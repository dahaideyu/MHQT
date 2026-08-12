using System.Collections.Generic;
using System.Threading.Tasks;
using Aetherwing.Godot.Network;

namespace Aetherwing.Godot.Data
{
    /// <summary>当前登录会话的数据缓存。所有 UI 从这里读，刷新方法负责拉取并广播事件。（从 Unity 版平移）</summary>
    public class PlayerSession
    {
        public int UserId;
        public CharacterDetail Character;
        public List<InventoryItemInfo> Inventory = new List<InventoryItemInfo>();
        public List<PetInfo> Pets = new List<PetInfo>();
        public List<QuestState> Quests = new List<QuestState>();
        public List<string> AvailableQuestIds = new List<string>();

        public int CharacterId => Character?.id ?? 0;

        public async Task RefreshCharacter()
        {
            var resp = await GameApi.SelectCharacter(CharacterId);
            if (resp.Ok)
            {
                Character = resp.data;
                Core.EventBus.RaiseCharacterChanged();
            }
        }

        public async Task RefreshInventory()
        {
            var resp = await GameApi.GetInventory(CharacterId);
            if (resp.Ok)
            {
                Inventory = resp.data;
                Core.EventBus.RaiseInventoryChanged();
            }
        }

        public async Task RefreshPets()
        {
            var resp = await GameApi.ListPets(CharacterId);
            if (resp.Ok)
            {
                Pets = resp.data;
                Core.EventBus.RaisePetsChanged();
            }
        }

        public async Task RefreshQuests()
        {
            var mine = await GameApi.MyQuests(CharacterId);
            if (mine.Ok) Quests = mine.data;
            var avail = await GameApi.AvailableQuests(CharacterId);
            if (avail.Ok) AvailableQuestIds = avail.data;
            Core.EventBus.RaiseQuestsChanged();
        }

        public async Task RefreshAll()
        {
            await RefreshCharacter();
            await RefreshInventory();
            await RefreshPets();
            await RefreshQuests();
        }

        public QuestState GetQuest(string questId) =>
            Quests.Find(q => q.questId == questId);
    }
}
