using Godot;
using Aetherwing.Godot.Battle;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.UI;

namespace Aetherwing.Godot.Map
{
    /// <summary>
    /// 暗雷步距追踪器（仅 mapType=field 且 encounter.enabled 的地图挂载，MapBootstrap 创建）。
    /// 客户端只累积移动距离并上报"判定点"；触发概率/队伍组成/三型/宝宝/奇遇全部服务端裁决。
    /// 进图/战后有免战窗口（重建地图时本节点重建，_Ready 里重置冷却，风险6）。
    /// </summary>
    public partial class EncounterTracker : Node
    {
        public PlayerController Player;

        private Vector3 _lastPos;
        private float _accum;
        private double _cooldown;   // 剩余免战秒数
        private bool _busy;         // 一次只允许一个在途请求
        private float _stepMeters = 8f;
        private float _postBattleCooldown = 8f;

        public override void _Ready()
        {
            _stepMeters = (float)ConfigLoader.Encounter.checkIntervalMeters;
            _postBattleCooldown = (float)ConfigLoader.Encounter.postBattleCooldownSec;
            _cooldown = _postBattleCooldown; // 进图（含战后重建）免战窗口
            if (Player != null) _lastPos = Player.GlobalPosition;
        }

        public override void _Process(double delta)
        {
            if (Player == null || !IsInstanceValid(Player)) return;

            var pos = Player.GlobalPosition;
            float moved = new Vector2(pos.X - _lastPos.X, pos.Z - _lastPos.Z).Length();
            _lastPos = pos;

            if (_cooldown > 0)
            {
                _cooldown -= delta;
                return;
            }
            if (_busy || BattleFlow.Busy) return;

            _accum += moved;
            if (_accum < _stepMeters) return;
            _accum = 0;
            Check(pos.X, pos.Z);
        }

        private async void Check(float x, float z)
        {
            _busy = true;
            try
            {
                var session = GameManager.Instance.Session;
                if (session.CharacterId == 0) return;

                var resp = await GameApi.EncounterStep(session.CharacterId, x, z);
                if (!resp.Ok || resp.data == null || !resp.data.triggered) return;

                switch (resp.data.kind)
                {
                    case "battle":
                    case "adventure_battle":
                        if (!BattleFlow.TryAcquire()) return; // 与明雷双开防护
                        Player.CancelMove();                  // 途中触发必须清移动回调（风险6）
                        if (resp.data.kind == "adventure_battle")
                            ToastPanel.Show("命隙微光一闪——奇遇战斗！");
                        if (resp.data.session != null)
                            BattleFlow.EnterServerSession(resp.data.session);
                        else
                            BattleFlow.EnterServerBattle(resp.data.battle); // 老服务端兼容
                        break;

                    case "adventure_quest":
                        if (resp.data.questId != null)
                        {
                            ToastPanel.Show($"奇遇！获得任务「{resp.data.questName}」");
                            await session.RefreshQuests();
                        }
                        _cooldown = 2f; // 短冷却，避免连环弹
                        break;
                }
            }
            catch (System.Exception ex)
            {
                // async void 异常黑洞防护（风险9）：失败解锁并小冷却，不卡整图交互
                GD.PrintErr($"[EncounterTracker] 判定异常: {ex.Message}");
                _cooldown = 3f;
            }
            finally
            {
                _busy = false;
            }
        }
    }
}
