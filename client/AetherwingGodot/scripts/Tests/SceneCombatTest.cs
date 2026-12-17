using System;
using System.Threading.Tasks;
using Godot;
using Newtonsoft.Json;
using Aetherwing.Godot.Battle;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Map;
using Aetherwing.Godot.Network;

namespace Aetherwing.Godot.Tests
{
    // Offline fixture: id=0 prevents position sync. Run with --fixed-fps 60.
    public partial class SceneCombatTest : Node3D
    {
        private const string Hero = "app_class_tiewufeng";
        private static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        private async Task Frames(int count)
        {
            for (int i = 0; i < count; ++i)
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        private async Task Capture(string name)
        {
            if (DisplayServer.GetName() == "headless") return;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            string file = $"user://mhqt_{name}.png";
            Check(image != null && !image.IsEmpty() && image.SavePng(file) == Error.Ok, file);
            GD.Print("[SceneCombat] ", ProjectSettings.GlobalizePath(file));
        }

        // Optional 20 fps review sequence. Sample rendered frames without entering
        // Movie Maker mode, which forces the full project resolution on CI.
        private string _captureDir;
        private int _rendered;

        private void SaveFrame()
        {
            if (_rendered++ % 3 != 0) return;
            using var image = GetViewport().GetTexture().GetImage();
            var file = System.IO.Path.Combine(_captureDir, $"frame_{(_rendered - 1) / 3:D4}.jpg");
            if (image == null || image.SaveJpg(file, 0.94f) != Error.Ok)
            {
                GD.PrintErr("[SceneCombat] Could not save ", file);
                GetTree().Quit(1);
            }
        }

        public override void _ExitTree()
        {
            if (!string.IsNullOrEmpty(_captureDir)) RenderingServer.FramePostDraw -= SaveFrame;
        }

        public override async void _Ready()
        {
            try
            {
                if (DisplayServer.GetName() != "headless")
                {
                    _captureDir = OS.GetEnvironment("MHQT_REVIEW_DIR");
                    if (!string.IsNullOrEmpty(_captureDir)) RenderingServer.FramePostDraw += SaveFrame;
                }
                await Frames(2);
                GameManager.Instance.Session.Character = new CharacterDetail
                {
                    name = "铁无锋", level = 10, classId = "char_metal_m", currentMapId = "map_maincity",
                    appearanceId = Hero, posX = 0, posZ = -15, skillIds = new(),
                    stats = new Stats { hp = 100, maxHp = 100, mp = 80, maxMp = 80 }
                };
                var city = new MapBootstrap { MapId = "map_maincity" };
                AddChild(city);
                await Frames(30);
                var player = city.GetNode<PlayerController>("Player");
                var sprite = (SpriteAnimator)player.GetNode("Body").GetChild(0);
                Check(sprite.GlobalPosition.Y is > -0.01f and < 0.01f, "Foot pivot left the ground");
                await Capture("01_city");
                player.MoveTo(new Vector3(-3, 0, -12));
                await Frames(18);
                Check(sprite.FacingLeft && sprite.Hframes == 4 && sprite.Frame is > 0 and < 4, "Walk did not advance");
                await Capture("02_stride");
                await Frames(65);
                Check(player.Position.DistanceTo(new Vector3(-3, 0, -12)) < 0.2f, "Arrival");
                await Capture("03_market");
                player.MoveTo(new Vector3(0, 0, -12));
                await Frames(8);
                Check(!sprite.FacingLeft && sprite.Frame >= 4, "Wrong row for right-facing walk");
                city.QueueFree();
                await Frames(2);
                await Replay();
                GD.Print("[SceneCombat] PASS");
                GetTree().Quit();
            }
            catch (Exception ex)
            {
                GD.PrintErr("[SceneCombat] FAIL ", ex);
                GetTree().Quit(1);
            }
        }

        private static ReportEvent Event(int type, int value, string target = "mob") =>
            new() { type = type, value = value, targetId = target };

        private static ReportAction Action(string skill, params ReportEvent[] events) =>
            new() { turn = 1, actorId = "c_0", skillId = skill, events = new(events) };

        private async Task Replay()
        {
            BattleContext.PendingReportJson = JsonConvert.SerializeObject(new Report
            {
                initialUnits = new()
                {
                    new ReportUnit { unitId = "c_0", name = "铁无锋", appearanceId = Hero, hp = 100, maxHp = 100 },
                    new ReportUnit { unitId = "mob", name = "翼滑螟", appearanceId = "app_mob_slimewing",
                        kind = 2, team = 1, hp = 100, maxHp = 100 }
                },
                actions = new()
                {
                    Action(null, Event(BattleEventTypes.BuffTick, 5, "c_0"), Event(BattleEventTypes.Damage, 10)),
                    Action("tie_lianpo", Event(BattleEventTypes.Combo, 1), Event(BattleEventTypes.Damage, 10),
                        Event(BattleEventTypes.Combo, 2), Event(BattleEventTypes.Damage, 10)),
                    Action("hai_chaoyong", Event(BattleEventTypes.Damage, 10)),
                    Action(null, Event(BattleEventTypes.ItemUse, 1, "c_0"), Event(BattleEventTypes.Heal, 5, "c_0"))
                }
            });
            var stage = new BattleSceneBootstrap();
            AddChild(stage);
            var actor = (BattleUnitView)stage.FindChild("Unit_c_0", true, false);
            var mob = (BattleUnitView)stage.FindChild("Unit_mob", true, false);
            var blade = actor.GetNode<SpriteAnimator>("Body");
            var slime = mob.GetNode<SpriteAnimator>("Body");
            int swingMask = 0, recoilMask = 0;
            var home = actor.Position;
            float span = home.DistanceTo(mob.Position);
            bool passedMidpoint = false, contact = false, combo = false, ranged = false;
            for (int i = 0; i < 600; ++i)
            {
                await Frames(1);
                float travel = actor.Position.DistanceTo(home);
                if (blade.SwordSwing && !contact)
                {
                    Check(blade.PoseIndex < 4 || mob.CurrentHp < 100, "Contact passed without damage");
                    if (blade.PoseIndex < 4) Check(mob.CurrentHp == 100, "Damage during anticipation");
                }
                if (blade.SwordSwing && mob.CurrentHp >= 90)
                {
                    int bit = 1 << blade.PoseIndex;
                    bool first = (swingMask & bit) == 0;
                    swingMask |= bit;
                    if (first && blade.PoseIndex == 2) await Capture("09_raise");
                    if (first && blade.PoseIndex == 3) await Capture("10_swing");
                    if (first && blade.PoseIndex == 5) await Capture("11_follow");
                }
                if (slime.SlimeRecoil && mob.CurrentHp == 90)
                    recoilMask |= 1 << slime.PoseIndex;
                if (mob.CurrentHp == 100 && travel > span * 0.33f && travel < span * 0.68f && !passedMidpoint)
                {
                    Check(actor.CurrentHp == 95, "DOT must precede the strike");
                    passedMidpoint = true;
                    await Capture("04_approach");
                }
                if (mob.CurrentHp == 90 && !contact)
                {
                    Check(passedMidpoint && actor.Position.DistanceTo(mob.Position) is > 1.95f and < 2.3f, "Premature impact");
                    Check(blade.SwordSwing && blade.PoseIndex == 4, "Wrong strike frame");
                    Check(slime.SlimeRecoil && slime.PoseIndex == 0, "Late reaction");
                    var camera = GetViewport().GetCamera3D();
                    var tip = camera.UnprojectPosition(actor.ContactPoint(mob));
                    var body = camera.UnprojectPosition(mob.GlobalPosition + camera.GlobalBasis.Y * mob.CenterY);
                    float size = body.DistanceTo(camera.UnprojectPosition(mob.GlobalPosition));
                    Check(tip.DistanceTo(body) < size, "Sword misses the body");
                    contact = true;
                    await Capture("05_contact");
                }
                if (mob.CurrentHp == 70 && !combo)
                {
                    Check(travel > span * 0.70f, "Combo returned early");
                    Check(blade.SwordSwing && blade.PoseIndex == 4 && slime.SlimeRecoil, "Combo out of sync");
                    combo = true;
                    await Capture("06_combo");
                }
                if (mob.CurrentHp == 60 && !ranged)
                {
                    Check(travel < 0.02f, "Ranged attack used melee travel");
                    ranged = true;
                    await Capture("07_cast");
                }
                if (ranged && actor.CurrentHp == 100)
                {
                    Check(contact && combo && travel < 0.01f, "Recovery or item use");
                    GD.Print($"[SceneCombat] blade={swingMask:X2} recoil={recoilMask:X2}");
                    Check(swingMask == 0xff && recoilMask == 0xff, "Missing action cells");
                    await Capture("08_home");
                    return;
                }
            }
            throw new TimeoutException("Report did not finish all checks");
        }
    }
}
