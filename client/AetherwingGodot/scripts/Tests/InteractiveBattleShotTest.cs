using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Battle;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 交互式战斗截图验收（真连后端）：login→选角→start-session 建会话→建战斗场景，
    /// ① 2.2 秒截图 user://ibattle_cmd_shot.png（应见：底部指令栏"轮到「谁」行动"+ 普攻/技能/道具(n)/逃跑/自动 按钮
    ///    + 行动者脚下青环 + 敌方脚下红色目标环）；
    /// ①b 3.0 秒截图 user://ibattle_item_shot.png（应见：道具选择面板，列出背包里的回血/回蓝药与持有数）；
    /// ② 随后 ForceAuto 驱动 AI 代打到战斗结束，等 BattleDirector.BattleOver 后截图
    ///    user://ibattle_end_shot.png（应见结算面板），60 秒兜底。
    ///    注：不再用固定秒数——本体与出战宠都可操控后每回合有两个指令暂停点、且三型 roll 出精英/变异时血量翻倍，
    ///    整场墙钟时间波动很大，赌固定时间会截到半截战斗（本轮实测 7.5s/16s 都不够）。
    /// 运行：godot --path . scenes/InteractiveBattleShotTest.tscn （非 headless，需后端在 5000）
    /// </summary>
    public partial class InteractiveBattleShotTest : Node3D
    {
        private double _t;
        private double? _overAt;
        private bool _built, _switched, _shot1, _shot2, _done, _pickerOpened;

        /// <summary>AW_BATTLE_MODE=flee 时改走逃跑分支，末图截「脱离」结算面板。</summary>
        private static readonly bool _fleeMode =
            System.Environment.GetEnvironmentVariable("AW_BATTLE_MODE") == "flee";

        public override async void _Ready()
        {
            GD.Print("[IBattleShot] 登录→建交互战斗会话…");
            ApiClient.BaseUrl = "http://localhost:5000";

            var login = await GameApi.Login("demo", "demo123");
            if (!login.Ok) { GD.PrintErr("登录失败: " + login.message); GetTree().Quit(1); return; }
            ApiClient.Token = login.data.token;

            var chars = await GameApi.ListCharacters();
            var detail = await GameApi.SelectCharacter(chars.data[0].id);
            var session = GameManager.Instance.Session;
            session.UserId = login.data.userId;
            session.Character = detail.data;

            var map = ConfigLoader.Maps[detail.data.currentMapId];
            if (map.monsterSpawns == null || map.monsterSpawns.Count == 0)
            {
                await GameApi.Move(detail.data.id, "map_starter", 0, 0, 0);
                map = ConfigLoader.Maps["map_starter"];
            }
            string groupId = map.monsterSpawns[0].groupId;

            var resp = await GameApi.StartBattleSession(detail.data.id, groupId);
            if (!resp.Ok) { GD.PrintErr("建会话失败: " + resp.message); GetTree().Quit(1); return; }
            GD.Print($"[IBattleShot] battleId={resp.data.battleId} pending={resp.data.segment.pending?.actorUnitId} " +
                     $"skills={resp.data.segment.pending?.skills?.Count}");

            BattleContext.PendingSession = resp.data;
            BattleContext.OnBattleFinished = () => GD.Print("[IBattleShot] 战斗结束回调（含结算）");

            AddChild(new BattleSceneBootstrap());
            _built = true;
        }

        public override void _Process(double delta)
        {
            if (!_built) return;
            _t += delta;

            // 先把己方目标切到另一个队友，指令栏截图里才能看到青环(行动者)与绿光环(道具/治疗目标)分处两人。
            // 注意必须**早于截图若干帧**：GetViewport().GetTexture() 取的是上一帧已渲染的画面，
            // 同帧改完立刻截图会截到改之前的状态（本轮实测踩过，见 bug-212）。
            if (!_switched && _t >= 2.2)
            {
                _switched = true;
                GD.Print($"[IBattleShot] 己方目标切到队友: {FindDirector(this)?.ForceSelectOtherAlly()}");
            }

            if (_switched && !_shot1 && _t >= 2.5)
            {
                _shot1 = true;
                Save("user://ibattle_cmd_shot.png");
                _pickerOpened = FindDirector(this)?.ForceOpenItemPicker() ?? false;
                if (!_pickerOpened) GD.PrintErr("[IBattleShot] 道具面板未打开：当前指令栏没有可用道具");
            }

            if (_shot1 && !_shot2 && _t >= 3.0)
            {
                _shot2 = true;
                Save("user://ibattle_item_shot.png");
                if (!_fleeMode) FindDirector(this)?.ForceAuto(); // 关掉道具面板并切自动打完全场
            }

            // 逃跑模式：每帧尝试提交逃跑（不在等待指令时是空操作），直到脱离战斗
            if (_shot2 && _fleeMode && !_done) FindDirector(this)?.ForceFlee();

            // 等真实结束信号（+0.8 秒让结算面板弹完），60 秒兜底防挂死
            if (_shot2 && !_done)
            {
                var d = FindDirector(this);
                if (d != null && d.BattleOver) _overAt ??= _t;

                bool ready = _overAt is { } t0 && _t >= t0 + 0.8;
                if (ready || _t >= 60.0)
                {
                    _done = true;
                    if (!ready) GD.PrintErr("[IBattleShot] 60 秒兜底触发：战斗未在预期内结束");
                    Save(_fleeMode ? "user://ibattle_flee_shot.png" : "user://ibattle_end_shot.png");
                    GetTree().Quit(ready ? 0 : 1);
                }
            }
        }

        private void Save(string path)
        {
            var err = GetViewport().GetTexture().GetImage().SavePng(path);
            GD.Print($"[IBattleShot] 截图保存: {ProjectSettings.GlobalizePath(path)} (err={err})");
        }

        private static BattleDirector FindDirector(Node n)
        {
            if (n is BattleDirector d) return d;
            foreach (var c in n.GetChildren())
                if (FindDirector(c) is { } found) return found;
            return null;
        }
    }
}
