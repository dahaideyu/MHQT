using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.UI;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 阶段3 技能线截图验收：登录 demo → 打开技能面板（7 技能线：门派共通/命途专属/觉醒），
    /// 2 秒后截图 user://skillpanel_shot.png。
    /// 运行：godot --path . scenes/SkillPanelScreenshotTest.tscn （非 headless，需后端在 5000）
    /// </summary>
    public partial class SkillPanelScreenshotTest : Node
    {
        private double _t;
        private bool _built, _shot;

        public override async void _Ready()
        {
            GD.Print("[SkillShot] 登录→技能面板…");
            ApiClient.BaseUrl = "http://localhost:5000";

            var login = await GameApi.Login("demo", "demo123");
            if (!login.Ok) { GD.PrintErr("登录失败: " + login.message); GetTree().Quit(1); return; }
            ApiClient.Token = login.data.token;

            var chars = await GameApi.ListCharacters();
            var detail = await GameApi.SelectCharacter(chars.data[0].id);
            var session = GameManager.Instance.Session;
            session.UserId = login.data.userId;
            session.Character = detail.data;

            var bgLayer = new CanvasLayer { Layer = 1 };
            AddChild(bgLayer);
            bgLayer.AddChild(new ColorRect { Color = new Color(0.08f, 0.1f, 0.16f), AnchorRight = 1, AnchorBottom = 1 });

            AddChild(new SkillPanel { Name = "SkillPanel", Layer = 120 });
            _built = true;
        }

        public override void _Process(double delta)
        {
            if (!_built) return;
            _t += delta;
            if (_shot || _t < 2.0) return;
            _shot = true;
            var img = GetViewport().GetTexture().GetImage();
            var err = img.SavePng("user://skillpanel_shot.png");
            GD.Print($"[SkillShot] 截图保存: {ProjectSettings.GlobalizePath("user://skillpanel_shot.png")} (err={err})");
            GetTree().Quit(0);
        }
    }
}
