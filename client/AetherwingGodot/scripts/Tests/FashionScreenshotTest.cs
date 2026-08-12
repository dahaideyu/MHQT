using System.Linq;
using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Map;
using Aetherwing.Godot.UI;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 时装面板截图验收：真连后端 login→选角→（若有礼盒则解锁并穿戴星纹羽衣）→建地图→开时装面板，
    /// 1.8 秒后截图 user://fashion_shot.png。
    /// 运行：godot --path . scenes/FashionScreenshotTest.tscn （非 headless，需后端在 5000）
    /// </summary>
    public partial class FashionScreenshotTest : Node3D
    {
        private double _t;
        private bool _built, _shot;
        private const double Delay = 1.8;

        public override async void _Ready()
        {
            GD.Print("[FashionShot] 登录→解锁穿戴→建图→开面板…");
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

            // 若背包有时装礼盒 → 解锁；若未穿戴 → 穿上星纹羽衣（幂等，重复跑不报错）
            var chest = session.Inventory?.FirstOrDefault(i => i.itemDefId == "fashion_chest_starweave");
            if (chest != null) await GameApi.UseItem(session.CharacterId, chest.id);
            var flist = await GameApi.FashionList(session.CharacterId);
            if (flist.Ok && string.IsNullOrEmpty(flist.data.equippedFashionId))
                await GameApi.FashionEquip(session.CharacterId, "fashion_starweave");
            await session.RefreshCharacter();

            AddChild(new MapBootstrap { MapId = detail.data.currentMapId });
            FashionPanel.Toggle();
            _built = true;
            GD.Print("[FashionShot] 面板已打开，穿戴=" + session.Character.equippedFashionId);
        }

        public override void _Process(double delta)
        {
            if (!_built) return;
            _t += delta;
            if (!_shot && _t >= Delay)
            {
                _shot = true;
                var img = GetViewport().GetTexture().GetImage();
                string path = "user://fashion_shot.png";
                var err = img.SavePng(path);
                GD.Print($"[FashionShot] 截图保存: {ProjectSettings.GlobalizePath(path)} (err={err})");
                GetTree().Quit(0);
            }
        }
    }
}
