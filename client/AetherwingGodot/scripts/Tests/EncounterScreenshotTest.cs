using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Battle;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 逆命重构阶段1 截图验收：真连后端 login→选角→移动到城南郊外→循环 encounter/step 至触发→
    /// 在本节点下直接建战斗场景回放暗雷战报，1.6 秒截图 user://encounter_shot.png
    /// （应见：动态怪队伍、名字含五行徽标[金木水火土]、三型前缀/染色、克制飘字概率出现）。
    /// 运行：godot --path . scenes/EncounterScreenshotTest.tscn （非 headless，需后端在 5000）
    /// </summary>
    public partial class EncounterScreenshotTest : Node3D
    {
        private double _t;
        private bool _built, _shot;
        private const double Delay = 1.6;

        public override async void _Ready()
        {
            GD.Print("[EncShot] 登录→城南郊外→暗雷…");
            ApiClient.BaseUrl = "http://localhost:5000";

            var login = await GameApi.Login("demo", "demo123");
            if (!login.Ok) { GD.PrintErr("登录失败: " + login.message); GetTree().Quit(1); return; }
            ApiClient.Token = login.data.token;

            var chars = await GameApi.ListCharacters();
            var detail = await GameApi.SelectCharacter(chars.data[0].id);
            var session = GameManager.Instance.Session;
            session.UserId = login.data.userId;
            session.Character = detail.data;

            await GameApi.Move(detail.data.id, "map_chengnan", 0, 0, 0);

            EncounterStepOutcome enc = null;
            for (int i = 1; i <= 15 && enc == null; i++)
            {
                await ToSignal(GetTree().CreateTimer(1.1), SceneTreeTimer.SignalName.Timeout);
                var step = await GameApi.EncounterStep(detail.data.id, i * 8f, 0);
                if (step.Ok && step.data.triggered && step.data.session != null)
                {
                    enc = step.data;
                    GD.Print($"[EncShot] 第{i}次步进触发 kind={step.data.kind} battleId={step.data.session.battleId}");
                }
            }
            if (enc == null) { GD.PrintErr("[EncShot] 15 次未触发暗雷"); GetTree().Quit(1); return; }

            // 交互式会话：BattleDirector 播首段后停在指令栏（截图应见技能按钮+目标标记）
            BattleContext.PendingSession = enc.session;
            BattleContext.OnBattleFinished = () => GD.Print("[EncShot] 战斗结束回调");

            AddChild(new BattleSceneBootstrap());
            _built = true;
        }

        public override void _Process(double delta)
        {
            if (!_built) return;
            _t += delta;
            if (!_shot && _t >= Delay)
            {
                _shot = true;
                var img = GetViewport().GetTexture().GetImage();
                var err = img.SavePng("user://encounter_shot.png");
                GD.Print($"[EncShot] 截图保存: {ProjectSettings.GlobalizePath("user://encounter_shot.png")} (err={err})");
                GetTree().Quit(0);
            }
        }
    }
}
