using UnityEngine;

namespace Aetherwing.Client.Map
{
    /// <summary>野外怪点：点击发起战斗，服务端结算后进入战斗场景回放。</summary>
    public class MonsterSpawnPoint : MonoBehaviour
    {
        public string groupId;

        private bool _busy;

        public async void Engage()
        {
            if (_busy) return;
            _busy = true;

            var session = Core.GameManager.Instance.Session;
            var resp = await Network.GameApi.StartBattle(session.CharacterId, groupId);
            if (!resp.Ok)
            {
                _busy = false;
                return;
            }

            Battle.BattleContext.PendingReward = resp.data.reward;

            // 任务进度提示
            if (resp.data.questUpdates != null)
                foreach (var q in resp.data.questUpdates)
                    UI.ToastPanel.Show($"任务「{q.questName}」 {q.progress}/{q.required}" +
                                       (q.status == 2 ? " (可提交)" : ""));

            Core.GameManager.Instance.EnterBattle(resp.data.reportJson, async () =>
            {
                _busy = false;
                await session.RefreshAll();
            });
        }
    }
}
