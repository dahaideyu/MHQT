using System.Linq;
using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.Map;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 外观即时刷新验收：登录建图（战士立绘）→ 1 秒后用变身卡 + RefreshCharacter
    /// （触发 CharacterChanged → MapBootstrap 重建立绘为焰尾灵狐）→ 再 1.2 秒截图 → 解除变身还原 demo 状态。
    /// 运行：godot --path . scenes/AppearanceRefreshTest.tscn （非 headless，需后端在 5000）
    /// </summary>
    public partial class AppearanceRefreshTest : Node3D
    {
        private double _t;
        private bool _built, _morphed, _shot;

        public override async void _Ready()
        {
            GD.Print("[RefreshShot] 登录→建图…");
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
            GD.Print("[RefreshShot] 地图已建, 初始外观=" + session.Character.appearanceId);
        }

        public override async void _Process(double delta)
        {
            if (!_built) return;
            _t += delta;

            if (!_morphed && _t >= 1.0)
            {
                _morphed = true;
                var session = GameManager.Instance.Session;
                var card = session.Inventory?.FirstOrDefault(i => i.itemDefId == "morph_card_flamefox");
                if (card == null) { GD.PrintErr("[RefreshShot] demo 背包没有变身卡"); GetTree().Quit(1); return; }
                await GameApi.UseItem(session.CharacterId, card.id);
                await session.RefreshCharacter(); // 触发 CharacterChanged → 立绘应立即换为焰尾灵狐
                GD.Print("[RefreshShot] 已变身, 外观=" + session.Character.appearanceId);
            }

            if (!_shot && _t >= 2.2)
            {
                _shot = true;
                var img = GetViewport().GetTexture().GetImage();
                string path = "user://refresh_shot.png";
                var err = img.SavePng(path);
                GD.Print($"[RefreshShot] 截图保存: {ProjectSettings.GlobalizePath(path)} (err={err})");

                // 还原 demo 状态再退出
                var session = GameManager.Instance.Session;
                await GameApi.RevertMorph(session.CharacterId);
                GetTree().Quit(0);
            }
        }
    }
}
