using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.UI;

namespace Aetherwing.Godot.Battle
{
    /// <summary>
    /// 战斗进入链（明雷 MonsterSpawnPoint 与暗雷 EncounterTracker 共用）：
    /// 任务进度 Toast → GameManager.EnterBattle 回放 → 战后刷新会话。
    /// Busy 是全局战斗迁移旗标，防明雷/暗雷双开（风险6）。
    /// </summary>
    public static class BattleFlow
    {
        /// <summary>正在进入/进行战斗迁移；进入战斗前置检查用。</summary>
        public static bool Busy { get; private set; }

        /// <summary>尝试占用战斗迁移权，成功返回 true（调用方失败路径必须调 Release）。</summary>
        public static bool TryAcquire()
        {
            if (Busy) return false;
            Busy = true;
            return true;
        }

        public static void Release() => Busy = false;

        /// <summary>用服务端已结算的 BattleResult 进入战斗回放；结束后刷新会话并释放旗标。</summary>
        public static void EnterServerBattle(BattleResult result)
        {
            if (result.questUpdates != null)
                foreach (var q in result.questUpdates)
                    ToastPanel.Show($"任务「{q.questName}」 {q.progress}/{q.required}"
                        + (q.status == 2 ? " (可提交)" : ""));

            GameManager.Instance.EnterBattle(result, async () =>
            {
                Release();
                await GameManager.Instance.Session.RefreshAll();
            });
        }

        /// <summary>进入交互式战斗会话（明雷/暗雷共用）；结束后刷新会话、补发任务进度 Toast 并释放旗标。</summary>
        public static void EnterServerSession(BattleSession session)
        {
            GameManager.Instance.EnterInteractiveBattle(session, async () =>
            {
                Release();
                await GameManager.Instance.Session.RefreshAll();

                // 任务进度在战斗结束段才产生，等回到地图（ToastPanel 重建）后补发
                var updates = BattleContext.PendingQuestUpdates;
                BattleContext.PendingQuestUpdates = null;
                if (updates != null)
                    foreach (var q in updates)
                        ToastPanel.Show($"任务「{q.questName}」 {q.progress}/{q.required}"
                            + (q.status == 2 ? " (可提交)" : ""));
            });
        }
    }
}
