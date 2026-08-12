using System.Linq;
using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.UI;

namespace Aetherwing.Godot.Map
{
    /// <summary>
    /// NPC 交互：对话 → 任务接取/提交（对应 Unity 版 NpcInteractable）。
    /// 本身是 StaticBody3D，点击射线直接命中即触发 Interact()。
    /// </summary>
    public partial class NpcInteractable : StaticBody3D
    {
        public string NpcId;

        public async void Interact()
        {
            var session = GameManager.Instance.Session;
            var npc = ConfigLoader.Npcs[NpcId];

            // 1. 有可提交的任务（本 NPC 是提交人且状态=可提交）→ 提交流程
            var turnIn = session.Quests
                .Where(q => q.status == 2)
                .Select(q => ConfigLoader.Quests.TryGetValue(q.questId, out var d) ? d : null)
                .FirstOrDefault(def => def != null && def.turnInNpcId == NpcId);

            if (turnIn != null)
            {
                DialoguePanel.Show(npc.name, turnIn.dialogue?.complete, async () =>
                {
                    var resp = await GameApi.TurnInQuest(session.CharacterId, turnIn.id);
                    if (resp.Ok)
                    {
                        ToastPanel.Show($"完成任务「{turnIn.name}」 经验+{resp.data.exp} 金币+{resp.data.gold}"
                            + (resp.data.grantedPetDefIds?.Count > 0 ? "  获得了新的飞灵伙伴!" : ""));
                        await session.RefreshAll();
                    }
                });
                return;
            }

            // 2. 有可接取的任务（本 NPC 是发布人）→ 接取流程
            var offer = session.AvailableQuestIds
                .Select(id => ConfigLoader.Quests.TryGetValue(id, out var d) ? d : null)
                .FirstOrDefault(def => def != null && def.giverNpcId == NpcId);

            if (offer != null)
            {
                DialoguePanel.Show(npc.name, offer.dialogue?.offer, async () =>
                {
                    var resp = await GameApi.AcceptQuest(session.CharacterId, offer.id);
                    if (resp.Ok)
                    {
                        ToastPanel.Show($"接取任务「{offer.name}」");
                        await session.RefreshQuests();
                    }
                });
                return;
            }

            // 3. 默认闲聊
            DialoguePanel.Show(npc.name, npc.defaultDialogue, null);
        }
    }
}
