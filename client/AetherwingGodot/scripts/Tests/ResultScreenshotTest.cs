using Godot;
using Aetherwing.Godot.Battle;
using Aetherwing.Godot.Network;

namespace Aetherwing.Godot.Tests
{
    /// <summary>
    /// 结算面板换皮截图验收（不连后端）：深色底 + BattleHud.ShowResult 假奖励，
    /// 1.2 秒后截图 user://result_shot.png。
    /// 运行：godot --path . scenes/ResultScreenshotTest.tscn
    /// </summary>
    public partial class ResultScreenshotTest : Node3D
    {
        private double _t;
        private bool _shot;
        private const double Delay = 1.2;

        public override void _Ready()
        {
            GD.Print("[ResultShot] 展示结算面板…");
            var bg = new CanvasLayer { Layer = -1 };
            var rect = new ColorRect { Color = new Color(0.08f, 0.1f, 0.16f) };
            rect.AnchorRight = 1; rect.AnchorBottom = 1;
            bg.AddChild(rect);
            AddChild(bg);

            var hud = BattleHud.Create(this);
            // ShowResult 需要 _Ready 先跑完，延迟一帧调用
            Callable.From(() =>
            {
                hud.ShowResult(true, new BattleReward
                {
                    exp = 320, gold = 88, petExp = 120, leveledUp = true, newLevel = 6,
                    items = new System.Collections.Generic.List<RewardItem>
                    {
                        new RewardItem { itemId = "potion_hp_small", quantity = 2 },
                        new RewardItem { itemId = "mat_feather", quantity = 1 },
                    },
                }, () => GD.Print("[ResultShot] 确定按钮回调"));
            }).CallDeferred();
        }

        public override void _Process(double delta)
        {
            _t += delta;
            if (!_shot && _t >= Delay)
            {
                _shot = true;
                var img = GetViewport().GetTexture().GetImage();
                string path = "user://result_shot.png";
                var err = img.SavePng(path);
                GD.Print($"[ResultShot] 截图保存: {ProjectSettings.GlobalizePath(path)} (err={err})");
                GetTree().Quit(0);
            }
        }
    }
}
