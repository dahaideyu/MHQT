using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Battle;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 阶段4 截图验收：真连后端 login→选角→StartBattle 取真实战报→在本节点下直接建战斗场景回放，
    /// 1.6 秒(回放进行中)截图，供 AI 读图确认单位/血条/名字/技能横幅/飘字/特效渲染。
    /// 运行：godot --path . scenes/BattleScreenshotTest.tscn （非 headless，需后端在 5000）
    /// </summary>
    public partial class BattleScreenshotTest : Node3D
    {
        private double _t;
        private bool _built, _shot;
        private const double Delay = 1.6;

        public override async void _Ready()
        {
            GD.Print("[BattleShot] 登录→开打…");
            ApiClient.BaseUrl = "http://localhost:5000";

            var login = await GameApi.Login("demo", "demo123");
            if (!login.Ok) { GD.PrintErr("登录失败: " + login.message); GetTree().Quit(1); return; }
            ApiClient.Token = login.data.token;

            var chars = await GameApi.ListCharacters();
            var detail = await GameApi.SelectCharacter(chars.data[0].id);
            var session = GameManager.Instance.Session;
            session.UserId = login.data.userId;
            session.Character = detail.data;

            // TSM_MAP 环境变量可强制先移动到指定地图（配合 TSM_GROUP 验收特定怪物组）
            string forceMap = OS.GetEnvironment("TSM_MAP");
            var map = ConfigLoader.Maps[detail.data.currentMapId];
            if (!string.IsNullOrEmpty(forceMap) && forceMap != detail.data.currentMapId)
            {
                await GameApi.Move(detail.data.id, forceMap, 0, 0, 0);
                map = ConfigLoader.Maps[forceMap];
            }
            // 当前地图没有明雷怪点（如暗雷图/主城）→ 先移动回初羽村再取怪点
            else if (map.monsterSpawns == null || map.monsterSpawns.Count == 0)
            {
                await GameApi.Move(detail.data.id, "map_starter", 0, 0, 0);
                map = ConfigLoader.Maps["map_starter"];
            }
            // TSM_GROUP 环境变量可指定敌组（验收特定怪物用），默认当前地图第一个怪点
            string groupId = OS.GetEnvironment("TSM_GROUP");
            if (string.IsNullOrEmpty(groupId)) groupId = map.monsterSpawns[0].groupId;
            var battle = await GameApi.StartBattle(detail.data.id, groupId);
            if (!battle.Ok) { GD.PrintErr("StartBattle 失败: " + battle.message); GetTree().Quit(1); return; }

            BattleContext.PendingReportJson = battle.data.reportJson;
            BattleContext.PendingReward = battle.data.reward;
            BattleContext.OnBattleFinished = () => GD.Print("[BattleShot] 回放结束回调");

            AddChild(new BattleSceneBootstrap());
            _built = true;
            GD.Print($"[BattleShot] 战斗已建, 敌组={groupId} result={battle.data.result}");
        }

        public override void _Process(double delta)
        {
            if (!_built) return;
            _t += delta;
            if (!_shot && _t >= Delay)
            {
                _shot = true;
                var img = GetViewport().GetTexture().GetImage();
                string path = "user://battle_shot.png";
                var err = img.SavePng(path);
                GD.Print($"[BattleShot] 截图保存: {ProjectSettings.GlobalizePath(path)} (err={err})");
                GetTree().Quit(0);
            }
        }
    }
}
