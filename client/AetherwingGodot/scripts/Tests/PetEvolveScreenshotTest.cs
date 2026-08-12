using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Map;
using Aetherwing.Godot.UI;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 阶段4.2c 截图验收：真连后端 login→选角→建地图→刷新会话→打开宠物面板，
    /// 1.8 秒后截图，确认宠物行的"进化"按钮/资质成长信息渲染正确。
    /// 运行前需把演示宠物等级手动调到 20+（进化门槛）才能看到按钮，否则只会看到"N级可进化"提示。
    /// 运行：godot --path . scenes/PetEvolveScreenshotTest.tscn （非 headless，需后端在 5000）
    /// </summary>
    public partial class PetEvolveScreenshotTest : Node3D
    {
        private double _t;
        private bool _built, _shot;
        private const double Delay = 1.8;

        public override async void _Ready()
        {
            GD.Print("[PetEvolveShot] 登录→建图→开宠物面板…");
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
            PetPanel.Toggle();
            _built = true;
            foreach (var p in session.Pets)
                GD.Print($"[PetEvolveShot] {p.nickname} Lv{p.level} canEvolve={p.canEvolve} evolvesTo={p.evolvesToId}");
        }

        public override void _Process(double delta)
        {
            if (!_built) return;
            _t += delta;
            if (!_shot && _t >= Delay)
            {
                _shot = true;
                var img = GetViewport().GetTexture().GetImage();
                string path = "user://pet_evolve_shot.png";
                var err = img.SavePng(path);
                GD.Print($"[PetEvolveShot] 截图保存: {ProjectSettings.GlobalizePath(path)} (err={err})");
                GetTree().Quit(0);
            }
        }
    }
}
