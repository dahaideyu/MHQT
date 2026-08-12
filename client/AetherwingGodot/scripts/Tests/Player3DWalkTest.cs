using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Map;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 3D 玩家角色验收：登录建图（KayKit 骑士替代 2D 立绘）→ 1 秒后命令走向远点 →
    /// 1.9 秒行走中截图 user://player3d_shot.png（应见行走姿态 + 面朝移动方向）。
    /// 运行：godot --path . scenes/Player3DWalkTest.tscn （非 headless，需后端在 5000）
    /// </summary>
    public partial class Player3DWalkTest : Node3D
    {
        private double _t;
        private bool _built, _walked, _shot;
        private MapBootstrap _map;

        public override async void _Ready()
        {
            GD.Print("[Player3D] 登录→建图…");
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
            _built = true;
            GD.Print("[Player3D] 地图已建, 外观=" + session.Character.appearanceId);
        }

        public override void _Process(double delta)
        {
            if (!_built) return;
            _t += delta;

            if (!_walked && _t >= 1.0)
            {
                _walked = true;
                var player = _map.GetNodeOrNull<PlayerController>("Player");
                if (player == null) { GD.PrintErr("[Player3D] 找不到 Player"); GetTree().Quit(1); return; }
                player.MoveTo(player.GlobalPosition + new Vector3(7, 0, 4));
                GD.Print("[Player3D] 开始走向远点");
            }

            if (!_shot && _t >= 1.9)
            {
                _shot = true;
                var img = GetViewport().GetTexture().GetImage();
                var err = img.SavePng("user://player3d_shot.png");
                GD.Print($"[Player3D] 截图保存 (err={err})");
                GetTree().Quit(0);
            }
        }
    }
}
