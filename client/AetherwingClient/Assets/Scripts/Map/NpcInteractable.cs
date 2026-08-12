using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Aetherwing.Client.Map
{
    /// <summary>NPC 交互：对话 → 任务接取/提交。由 SceneBuilder/MapBootstrap 程序化创建。</summary>
    public class NpcInteractable : MonoBehaviour
    {
        public string npcId;

        public async void Interact()
        {
            var session = Core.GameManager.Instance.Session;
            var npc = Data.ConfigLoader.Npcs[npcId];

            // 1. 有可提交的任务（本NPC是提交人且状态=可提交）→ 提交流程
            var turnInQuest = session.Quests
                .Where(q => q.status == 2)
                .Select(q => Data.ConfigLoader.Quests[q.questId])
                .FirstOrDefault(def => def.turnInNpcId == npcId);

            if (turnInQuest != null)
            {
                UI.DialoguePanel.Show(npc.name, turnInQuest.dialogue.complete, async () =>
                {
                    var resp = await Network.GameApi.TurnInQuest(session.CharacterId, turnInQuest.id);
                    if (resp.Ok)
                    {
                        UI.ToastPanel.Show($"完成任务「{turnInQuest.name}」 经验+{resp.data.exp} 金币+{resp.data.gold}"
                            + (resp.data.grantedPetDefIds.Count > 0 ? "  获得了新的飞灵伙伴!" : ""));
                        await session.RefreshAll();
                    }
                });
                return;
            }

            // 2. 有可接取的任务（本NPC是发布人）→ 接取流程
            var offerQuest = session.AvailableQuestIds
                .Select(id => Data.ConfigLoader.Quests[id])
                .FirstOrDefault(def => def.giverNpcId == npcId);

            if (offerQuest != null)
            {
                UI.DialoguePanel.Show(npc.name, offerQuest.dialogue.offer, async () =>
                {
                    var resp = await Network.GameApi.AcceptQuest(session.CharacterId, offerQuest.id);
                    if (resp.Ok)
                    {
                        UI.ToastPanel.Show($"接取任务「{offerQuest.name}」");
                        await session.RefreshQuests();
                    }
                });
                return;
            }

            // 3. 默认闲聊
            UI.DialoguePanel.Show(npc.name, npc.defaultDialogue, null);
        }
    }
}
