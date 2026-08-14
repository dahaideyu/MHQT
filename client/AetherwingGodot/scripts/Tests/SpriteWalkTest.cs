using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Map;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 2D 立绘动画验收（SpriteAnimator + walk sprite sheet）：
    ///   登录建图（默认 2D 立绘路径，demo 战士 app_class_tiewufeng 有 _walk sheet）→
    ///   0.9 秒截待机图（SpriteAnimator 程序化呼吸 / 或 idle sheet）→
    ///   1.0 秒命令走向远点（触发 walk 逐帧）→ 1.9 秒行走中截走动图（应见走路循环某一帧，非静止滑动）。
    /// 控制台预期 [SpriteAnimator] app_class_tiewufeng: walk=True。
    /// 运行：godot --path . scenes/SpriteWalkTest.tscn （非 headless，需后端在 5000）
    /// </summary>
    public partial class SpriteWalkTest : Node3D
    {
        private double _t;
        private bool _built, _walked, _shotIdle, _shotWalk;
        private MapBootstrap _map;

        public override async void _Ready()
        {
            GD.Print("[SpriteWalk] 登录→建图（2D 立绘路径）…");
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
            GD.Print("[SpriteWalk] 地图已建, 外观=" + session.Character.appearanceId);
        }

        public override void _Process(double delta)
        {
            if (!_built) return;
            _t += delta;

            // 待机帧截图
            if (!_shotIdle && _t >= 0.9)
            {
                _shotIdle = true;
                var img = GetViewport().GetTexture().GetImage();
                img.SavePng("user://sprite_walk_idle.png");
                GD.Print("[SpriteWalk] 待机帧截图已保存");
            }

            // 命令行走
            if (!_walked && _t >= 1.0)
            {
                _walked = true;
                var player = _map.GetNodeOrNull<PlayerController>("Player");
                if (player == null) { GD.PrintErr("[SpriteWalk] 找不到 Player"); GetTree().Quit(1); return; }
                player.MoveTo(player.GlobalPosition + new Vector3(7, 0, 4));
                GD.Print("[SpriteWalk] 开始走向远点（应触发 walk 逐帧）");
            }

            // 走动中截图（10fps×8帧循环，1.9s 必在循环中段，捕捉某一走路帧）
            if (!_shotWalk && _t >= 1.9)
            {
                _shotWalk = true;
                var img = GetViewport().GetTexture().GetImage();
                img.SavePng("user://sprite_walk.png");
                GD.Print("[SpriteWalk] 走动帧截图已保存");
                GetTree().Quit(0);
            }
        }
    }
}
