using Godot;
using Aetherwing.Godot.Battle;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.UI;

namespace Aetherwing.Godot.Map
{
    /// <summary>
    /// 野外怪点（明雷）：点击发起战斗，服务端结算后进入战斗场景回放（对应 Unity 版 MonsterSpawnPoint）。
    /// 战斗进入链与暗雷共用 BattleFlow（全局旗标防双开）。
    /// </summary>
    public partial class MonsterSpawnPoint : StaticBody3D
    {
        public string GroupId;

        public async void Engage()
        {
            if (!BattleFlow.TryAcquire()) return;
            try
            {
                var session = GameManager.Instance.Session;
                var resp = await GameApi.StartBattleSession(session.CharacterId, GroupId);
                if (!resp.Ok)
                {
                    BattleFlow.Release();
                    ToastPanel.Show(resp.message);
                    return;
                }
                BattleFlow.EnterServerSession(resp.data);
            }
            catch (System.Exception ex)
            {
                // async void 异常黑洞防护：失败必须解锁，否则整图交互卡死（风险9）
                BattleFlow.Release();
                ToastPanel.Show("战斗发起失败");
                GD.PrintErr($"[MonsterSpawnPoint] Engage 异常: {ex.Message}");
            }
        }
    }
}
