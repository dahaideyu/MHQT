using Godot;
using Aetherwing.Godot.Network;
using Aetherwing.Godot.UI;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 逆命重构阶段1 截图验收：登录 demo → 打开数据驱动选角面板
    /// （6 门派五行配色按钮 + 男/女角色卡），2 秒后截图 user://charselect_shot.png。
    /// 运行：godot --path . scenes/CharSelectScreenshotTest.tscn （非 headless，需后端在 5000）
    /// </summary>
    public partial class CharSelectScreenshotTest : Node
    {
        private double _t;
        private bool _built, _shot;
        private const double Delay = 2.0;

        public override async void _Ready()
        {
            GD.Print("[CharSelShot] 登录→选角面板…");
            ApiClient.BaseUrl = "http://localhost:5000";

            var login = await GameApi.Login("demo", "demo123");
            if (!login.Ok) { GD.PrintErr("登录失败: " + login.message); GetTree().Quit(1); return; }
            ApiClient.Token = login.data.token;

            var layer = new CanvasLayer();
            AddChild(layer);
            // 深色底
            var bg = new ColorRect { Color = new Color(0.08f, 0.1f, 0.16f), AnchorRight = 1, AnchorBottom = 1 };
            layer.AddChild(bg);
            CharacterSelectPanel.Create(layer);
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
                var err = img.SavePng("user://charselect_shot.png");
                GD.Print($"[CharSelShot] 截图保存: {ProjectSettings.GlobalizePath("user://charselect_shot.png")} (err={err})");
                GetTree().Quit(0);
            }
        }
    }
}
