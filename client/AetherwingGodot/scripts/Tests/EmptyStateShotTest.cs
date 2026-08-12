using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Map;
using Aetherwing.Godot.UI;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 面板"空状态"文字对比度验收：打开变身面板（演示账号默认未解锁任何形态，
    /// 触发"尚未解锁任何变身形态"空状态文案），确认在羊皮纸底上文字改深棕后清晰可读。
    /// 运行：godot --path . scenes/EmptyStateShotTest.tscn （非 headless，需后端在 5000）
    /// </summary>
    public partial class EmptyStateShotTest : Node3D
    {
        private double _t;
        private bool _built, _shot;
        private const double Delay = 1.8;

        public override async void _Ready()
        {
            GD.Print("[EmptyStateShot] 登录→建图→开变身面板…");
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

            AddChild(new MapBootstrap { MapId = detail.data.currentMapId });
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
                string path = "user://empty_state_shot.png";
                var err = img.SavePng(path);
                GD.Print($"[EmptyStateShot] 截图保存: {ProjectSettings.GlobalizePath(path)} (err={err})");
                GetTree().Quit(0);
            }
        }
    }
}
