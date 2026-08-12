using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Map;
using Aetherwing.Godot.UI;
using Aetherwing.Godot.Battle;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 星穹秘境截图验收（两段式，真连后端）：
    /// ① login→选角→建地图→开秘境面板 → 2秒截图 dungeon_shot.png（章节页签/关卡行/星级/按钮）；
    /// ② 调 dungeon/challenge 取真实秘境战报 → 拆地图建战斗场景回放 → 1.6秒截图 dungeon_battle_shot.png。
    /// 运行：godot --path . scenes/DungeonScreenshotTest.tscn （非 headless，需后端在 5000）
    /// </summary>
    public partial class DungeonScreenshotTest : Node3D
    {
        private double _t;
        private int _phase; // 0建图中 1等面板截图 2切战斗中 3等战斗截图
        private MapBootstrap _map;
        private const double PanelDelay = 2.0;
        private const double BattleDelay = 1.6;

        public override async void _Ready()
        {
            GD.Print("[DungeonShot] 登录→建图→开秘境面板…");
            ApiClient.BaseUrl = "http://localhost:5000";

            var login = await GameApi.Login("demo", "demo123");
            if (!login.Ok) { GD.PrintErr("登录失败: " + login.message); GetTree().Quit(1); return; }
            ApiClient.Token = login.data.token;

            var chars = await GameApi.ListCharacters();
            var detail = await GameApi.SelectCharacter(chars.data[0].id);
            var session = GameManager.Instance.Session;
            session.UserId = login.data.userId;
            session.Character = detail.data;
            await session.RefreshAll();

            _map = new MapBootstrap { MapId = detail.data.currentMapId };
            AddChild(_map);
            DungeonPanel.Toggle();

            var dinfo = await GameApi.DungeonInfo(session.CharacterId);
            GD.Print($"[DungeonShot] 章节数={dinfo.data?.chapters?.Count} " +
                     $"第一关={dinfo.data?.chapters?[0].stages?[0].name} state={dinfo.data?.chapters?[0].stages?[0].state}");
            _phase = 1;
        }

        public override void _Process(double delta)
        {
            if (_phase == 0 || _phase == 2) return;
            _t += delta;

            if (_phase == 1 && _t >= PanelDelay)
            {
                Screenshot("user://dungeon_shot.png");
                _phase = 2;
                _t = 0;
                StartDungeonBattle();
            }
            else if (_phase == 3 && _t >= BattleDelay)
            {
                _phase = 4;
                Screenshot("user://dungeon_battle_shot.png");
                GetTree().Quit(0);
            }
        }

        private async void StartDungeonBattle()
        {
            var session = GameManager.Instance.Session;
            var resp = await GameApi.DungeonChallenge(session.CharacterId, "dgn_1_1");
            if (!resp.Ok) { GD.PrintErr("[DungeonShot] 挑战失败: " + resp.message); GetTree().Quit(1); return; }

            var d = resp.data;
            GD.Print($"[DungeonShot] 挑战验证: result={d.battle.result} stars={d.stars} firstClear={d.firstClear} " +
                     $"战报长度={d.battle.reportJson?.Length} 次数={d.todayUsed}/{d.dailyLimit}");

            // 拆地图与面板，直接在本节点下回放秘境战报
            DungeonPanel.Toggle();
            _map.QueueFree();

            BattleContext.PendingReportJson = d.battle.reportJson;
            BattleContext.PendingReward = d.battle.reward;
            BattleContext.OnBattleFinished = () => GD.Print("[DungeonShot] 回放结束回调");

            AddChild(new BattleSceneBootstrap());
            _phase = 3;
        }

        private void Screenshot(string path)
        {
            var img = GetViewport().GetTexture().GetImage();
            var err = img.SavePng(path);
            GD.Print($"[DungeonShot] 截图保存: {ProjectSettings.GlobalizePath(path)} (err={err})");
        }
    }
}
