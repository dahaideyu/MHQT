using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Map;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 阶段3 截图验收：真连后端 login→选角→在本节点下直接搭建地图(不走场景切换，
    /// 以便本测试节点存活到截图)，2秒后截图供 AI 读图确认地面/玩家/NPC/怪点/HUD 渲染。
    /// 运行：godot --path . scenes/MapScreenshotTest.tscn （非 headless）
    /// 需后端在 http://localhost:5000 运行。
    /// </summary>
    public partial class MapScreenshotTest : Node3D
    {
        private double _t;
        private bool _shot, _built;
        private const double Delay = 2.0;

        public override async void _Ready()
        {
            GD.Print("[MapShot] 登录并搭建地图…");
            ApiClient.BaseUrl = "http://localhost:5000";

            var login = await GameApi.Login("demo", "demo123");
            if (!login.Ok) { GD.PrintErr("[MapShot] 登录失败: " + login.message); GetTree().Quit(1); return; }
            ApiClient.Token = login.data.token;

            var chars = await GameApi.ListCharacters();
            var detail = await GameApi.SelectCharacter(chars.data[0].id);

            var session = GameManager.Instance.Session;
            session.UserId = login.data.userId;
            session.Character = detail.data;
            await session.RefreshAll();

            // TSM_MAP 环境变量可覆盖要搭建的地图（截图验收其他地图用，不改角色数据）
            string mapId = OS.GetEnvironment("TSM_MAP");
            if (string.IsNullOrEmpty(mapId)) mapId = detail.data.currentMapId;
            AddChild(new MapBootstrap { MapId = mapId });
            _built = true;
            GD.Print("[MapShot] 地图已搭建: " + mapId);

            // TSM_POS="x,z" 可选：把玩家瞬移到指定坐标附近再截图（验证特定 NPC/装饰位置用）
            string posArg = OS.GetEnvironment("TSM_POS");
            if (!string.IsNullOrEmpty(posArg))
            {
                var parts = posArg.Split(',');
                if (parts.Length == 2 &&
                    float.TryParse(parts[0], out float px) && float.TryParse(parts[1], out float pz))
                {
                    await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); // 等地图建完一帧
                    var player = FindPlayer(this);
                    if (player != null) player.GlobalPosition = new Vector3(px, player.GlobalPosition.Y, pz);
                    else GD.PrintErr("[MapShot] TSM_POS 设置了但没找到 PlayerController 节点");
                }
            }
        }

        private static Map.PlayerController FindPlayer(Node node)
        {
            if (node is Map.PlayerController pc) return pc;
            foreach (var child in node.GetChildren())
                if (FindPlayer(child) is { } found) return found;
            return null;
        }

        public override void _Process(double delta)
        {
            if (!_built) return;
            _t += delta;
            if (!_shot && _t >= Delay)
            {
                _shot = true;
                var img = GetViewport().GetTexture().GetImage();
                string path = "user://map_shot.png";
                var err = img.SavePng(path);
                GD.Print($"[MapShot] 截图保存: {ProjectSettings.GlobalizePath(path)} (err={err})");
                GetTree().Quit(0);
            }
        }
    }
}
