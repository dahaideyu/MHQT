using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Map;
using Aetherwing.Godot.UI;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 阶段5 截图验收：真连后端 login→选角→建地图→刷新会话→打开背包面板，
    /// 1.8 秒后截图，确认 HUD(任务追踪/变身状态/按钮) + 背包面板(物品图标/列表/使用丢弃) 渲染。
    /// 运行：godot --path . scenes/PanelsScreenshotTest.tscn （非 headless，需后端在 5000）
    /// </summary>
    public partial class PanelsScreenshotTest : Node3D
    {
        private double _t;
        private bool _built, _shot;
        private const double Delay = 1.8;

        public override async void _Ready()
        {
            GD.Print("[PanelShot] 登录→建图→开面板…");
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
            InventoryPanel.Toggle();
            _built = true;
            GD.Print("[PanelShot] 背包格数=" + session.Inventory.Count);
        }

        public override void _Process(double delta)
        {
            if (!_built) return;
            _t += delta;
            if (!_shot && _t >= Delay)
            {
                _shot = true;
                var img = GetViewport().GetTexture().GetImage();
                string path = "user://panels_shot.png";
                var err = img.SavePng(path);
                GD.Print($"[PanelShot] 截图保存: {ProjectSettings.GlobalizePath(path)} (err={err})");
                GetTree().Quit(0);
            }
        }
    }
}
