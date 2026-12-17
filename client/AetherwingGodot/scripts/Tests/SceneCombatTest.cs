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
                    name = "铁无锋", level = 10, gold = 1280, classId = "char_metal_m", currentMapId = "map_maincity",
                    appearanceId = Hero, posX = 0, posZ = -15, skillIds = new(),
                    stats = new Stats { hp = 100, maxHp = 100, mp = 64, maxMp = 80 }
                };
                var quests = GameManager.Instance.Session.Quests;
                quests.Add(new QuestState { questId = "q_city_01", status = 1, progress = 0, required = 1 });
                quests.Add(new QuestState { questId = "q_merchant_shenmosuo_01", status = 2, progress = 1, required = 1 });
                var city = new MapBootstrap { MapId = "map_maincity" };
                AddChild(city);
                await Frames(30);
                var player = city.GetNode<PlayerController>("Player");
                var sprite = (SpriteAnimator)player.GetNode("Body").GetChild(0);
                Check(sprite.GlobalPosition.Y is > -0.01f and < 0.01f, "Foot pivot left the ground");
                var worldHud = city.GetNode<CanvasLayer>("WorldHud");
                for (int i = 0; i < 8; ++i)
                    CheckIcon((Button)worldHud.FindChild("Slot" + i, true, false), 63);
                CheckIcon(worldHud.GetNode<Button>("QuestTracker/Toggle"), 40);
                CheckStreet(city, worldHud, player);
                await Capture("01_city");
                var market = new Vector3(-3, 0, -10.5f);
                player.MoveTo(market);
                await Frames(18);
                Check(sprite.FacingLeft && sprite.Hframes == 4 && sprite.Frame is > 0 and < 4, "Walk did not advance");
                await Capture("02_stride");
                await Frames(80);
                Check(player.Position.DistanceTo(market) < 0.2f, "Arrival");
                CheckStreet(city, worldHud, player);
                await Capture("03_market");
                var tracker = city.GetNode<Panel>("WorldHud/QuestTracker");
                float expanded = tracker.Size.Y;
                Click(tracker, "Toggle");
                Check(tracker.Size.Y < expanded, "Tracker does not collapse");
                Click(tracker, "Toggle");
                Click(city, "Slot3");
                await Frames(8);
                var journal = GetTree().CurrentScene.GetNode<CanvasLayer>("QuestPanel");
                CheckIcon((Panel)journal.FindChild("Box", true, false), 54);
                await Capture("15_journal");
                await Frames(46);
                Click(journal, "Close");
                await Frames(2);
                Check(!IsInstanceValid(journal), "Quest window did not close");
                player.MoveTo(new Vector3(0, 0, market.Z));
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

        private static void CheckStreet(MapBootstrap city, CanvasLayer hud, PlayerController player)
        {
            var camera = city.GetViewport().GetCamera3D();
            var left = hud.GetNode<Panel>("MenuLeft").GetGlobalRect();
            var right = hud.GetNode<Panel>("MenuRight").GetGlobalRect();
            int visible = 0;
            foreach (var child in city.GetChildren())
            {
                if (child is not NpcInteractable npc || player.Position.DistanceTo(npc.Position) > 8.5f) continue;
                var pos = camera.UnprojectPosition(npc.GlobalPosition + camera.GlobalBasis.Y * 1.2f);
                if (!city.GetViewport().GetVisibleRect().HasPoint(pos)) continue;
                Check(!left.HasPoint(pos) && !right.HasPoint(pos), $"Menu covers {npc.Name}");
                visible++;
            }
            Check(visible > 0, "No street NPC in view");
            GD.Print($"[SceneCombat] street NPCs clear of menu={visible}");
        }

        private static void CheckIcon(Control parent, int edge)
        {
            var icon = parent.GetChild<TextureRect>(0);
            Check(icon?.Texture != null && icon.Size == new Vector2(edge, edge) &&
                new Rect2(Vector2.Zero, parent.Size).Encloses(icon.GetRect()),
                $"Missing or overflowing icon in {parent.Name}");
        }

        private static void Click(Node root, string name)
        {
            var button = root.FindChild(name, true, false) as Button;
            Check(button != null && button.IsVisibleInTree() && !button.Disabled, $"Missing action {name}");
            button.EmitSignal(BaseButton.SignalName.Pressed);
        }

        private async Task CheckCommands(BattleHud hud)
        {
            var pending = new BattlePending
            {
                actorUnitId = "c_0", turn = 1, canFlee = true, skills = new(),
                items = new() { new ItemOption { itemId = "potion_hp_small", name = "小回元露", heal = 200, quantity = 3 } }
            };
            foreach (string id in new[] { "tie_duanjin", "tie_lianpo", "tie_wanfeng", "tie_lieyue", "tie_tianbeng" })
            {
                var skill = ConfigLoader.Skills[id];
                bool cooling = id == "tie_lianpo";
                pending.skills.Add(new SkillOption
                {
                    skillId = id, name = skill.name, mpCost = skill.mpCost, usable = !cooling,
                    cooldownLeft = cooling ? 2 : 0, reason = cooling ? "技能冷却中" : null
                });
            }
            string chosen = null;
            hud.ShowCommandBar(pending, "铁无锋", "铁无锋", skill => chosen = skill.skillId,
                () => chosen = "basic", () => chosen = "auto", item => chosen = item.itemId, () => chosen = "flee");
            hud.UpdateEnemyTarget("翼滑螟");
            await Frames(3);
            Check(((Button)hud.FindChild("Skill1", true, false)).Disabled, "Cooldown ignored");
            await Capture("16_commands");
            await Frames(66);
            Click(hud, "Next");
            Click(hud, "Skill4");
            Check(chosen == "tie_tianbeng", "Wrong skill callback");
            Click(hud, "Previous");
            Click(hud, "Items");
            await Frames(3);
            await Capture("17_items");
            await Frames(40);
            Click(hud, "Back");
            await Frames(2);
            Click(hud, "Items");
            Click(hud, "UseItem0");
            Check(chosen == "potion_hp_small", "Wrong item callback");
            Click(hud, "Flee");
            Check(chosen == "flee", "Flee callback");
            Click(hud, "Basic");
            Check(chosen == "basic", "Basic attack callback");
            Click(hud, "Auto");
            Check(chosen == "auto", "Auto callback");
            hud.ShowAutoIndicator(() => chosen = "manual");
            Click(hud, "Manual");
            Check(chosen == "manual", "Manual callback");
            hud.HideCommandBar();
        }

        private async Task Replay()
        {
            BattleContext.PendingReward = new BattleReward
            {
                exp = 120, gold = 68, petExp = 45, items = new() { new RewardItem { itemId = "potion_hp_small", quantity = 1 } }
            };
            BattleContext.PendingReportJson = JsonConvert.SerializeObject(new Report
            {
                result = 1,
                initialUnits = new()
                {
                    new ReportUnit { unitId = "c_0", name = "铁无锋", appearanceId = Hero, hp = 100, maxHp = 100 },
                    new ReportUnit { unitId = "c_1", name = "钥青锁", appearanceId = "app_class_yaoqingsuo",
                        hp = 100, maxHp = 100 },
                    new ReportUnit { unitId = "mob", name = "翼滑螟", appearanceId = "app_mob_slimewing",
                        kind = 2, team = 1, hp = 100, maxHp = 100 }
                },
                actions = new()
                {
                    Action(null, Event(BattleEventTypes.BuffTick, 5, "c_0"), Event(BattleEventTypes.Damage, 10)),
                    Action("tie_lianpo", Event(BattleEventTypes.Combo, 1), Event(BattleEventTypes.Damage, 10),
                        Event(BattleEventTypes.Combo, 2), Event(BattleEventTypes.Damage, 10)),
                    new ReportAction { turn = 1, actorId = "c_1", skillId = "yao_jici",
                        events = new() { Event(BattleEventTypes.Damage, 5) } },
                    Action("hai_chaoyong", Event(BattleEventTypes.Damage, 10)),
                    Action(null, new ReportEvent { type = BattleEventTypes.ItemUse, targetId = "c_0", param = "potion_hp_small" }, Event(BattleEventTypes.Heal, 5, "c_0"))
                }
            });
            var stage = new BattleSceneBootstrap();
            AddChild(stage);
            var actor = (BattleUnitView)stage.FindChild("Unit_c_0", true, false);
            var mob = (BattleUnitView)stage.FindChild("Unit_mob", true, false);
            var blade = actor.GetNode<SpriteAnimator>("Body");
            var slime = mob.GetNode<SpriteAnimator>("Body");
            int swingMask = 0, recoilMask = 0;
            var second = (BattleUnitView)stage.FindChild("Unit_c_1", true, false);
            var chain = second.GetNode<SpriteAnimator>("Body");
            var secondHome = second.Position;
            var lens = GetViewport().GetCamera3D();
            float separation = Mathf.Abs(lens.UnprojectPosition(actor.GlobalPosition).X -
                lens.UnprojectPosition(second.GlobalPosition).X);
            float hudSpan = lens.UnprojectPosition(second.GlobalPosition + Vector3.Up * second.HeadY)
                .DistanceTo(lens.UnprojectPosition(second.GlobalPosition + Vector3.Up * second.HeadY + Vector3.Right * 1.6f));
            Check(separation > hudSpan, "Party members overlap in screen space");
            GD.Print($"[SceneCombat] screen gap={separation:F1} hp span={hudSpan:F1}");
            await Frames(3);
            await Capture("14_formation");
            var hud = (BattleHud)stage.FindChild("BattleHud", true, false);
            // Leave time to inspect each menu before the synthetic report starts.
            double normalSpeed = Engine.TimeScale;
            try
            {
                Engine.TimeScale = 0.1;
                await CheckCommands(hud);
            }
            finally { Engine.TimeScale = normalSpeed; }
            int chainMask = 0;
            bool chainContact = false;
            var home = actor.Position;
            float span = home.DistanceTo(mob.Position);
            bool passedMidpoint = false, contact = false, combo = false, ranged = false;
            for (int i = 0; i < 600; ++i)
            {
                await Frames(1);
                float travel = actor.Position.DistanceTo(home);
                if (blade.WeaponStrike && !contact)
                {
                    Check(blade.PoseIndex < 4 || mob.CurrentHp < 100, "Contact passed without damage");
                    if (blade.PoseIndex < 4) Check(mob.CurrentHp == 100, "Damage during anticipation");
                }
                if (blade.WeaponStrike && mob.CurrentHp >= 90)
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
                    Check(blade.WeaponStrike && blade.PoseIndex == 4, "Wrong strike frame");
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
                    Check(blade.WeaponStrike && blade.PoseIndex == 4 && slime.SlimeRecoil, "Combo out of sync");
                    combo = true;
                    await Capture("06_combo");
                }
                if (chain.WeaponStrike)
                {
                    int bit = 1 << chain.PoseIndex;
                    bool first = (chainMask & bit) == 0;
                    chainMask |= bit;
                    if (first && chain.PoseIndex == 2) await Capture("12_chain_raise");
                }
                if (mob.CurrentHp == 65 && !chainContact)
                {
                    Check(second.ChainStrike && chain.PoseIndex == 4 && slime.SlimeRecoil && slime.PoseIndex == 0,
                        "Chain contact out of sync");
                    Check(travel < 0.01f && second.Position.DistanceTo(mob.Position) is > 2.25f and < 2.45f,
                        "Wrong chain range or previous actor still away");
                    var camera = GetViewport().GetCamera3D();
                    var point = camera.UnprojectPosition(second.ContactPoint(mob));
                    var body = camera.UnprojectPosition(mob.GlobalPosition + camera.GlobalBasis.Y * mob.CenterY);
                    Check(point.DistanceTo(body) < body.DistanceTo(camera.UnprojectPosition(mob.GlobalPosition)),
                        "Dart misses the body");
                    chainContact = true;
                    await Capture("13_chain_contact");
                }
                if (mob.CurrentHp == 55 && !ranged)
                {
                    Check(travel < 0.02f && chainContact && secondHome.DistanceTo(second.Position) < 0.02f,
                        "Ranged travel or chain recovery");
                    ranged = true;
                    await Capture("07_cast");
                }
                if (ranged && actor.CurrentHp == 100)
                {
                    Check(contact && combo && travel < 0.01f, "Recovery or item use");
                    GD.Print($"[SceneCombat] blade={swingMask:X2} recoil={recoilMask:X2} chain={chainMask:X2}");
                    Check(swingMask == 0xff && recoilMask == 0xff && chainMask == 0xff, "Missing action cells");
                    await Capture("08_home");
                    await Frames(54);
                    Check(hud.FindChild("ResultPanel", true, false) != null, "No result panel");
                    await Capture("18_result");
                    await Frames(32);
                    return;
                }
            }
            throw new TimeoutException("Report did not finish all checks");
        }
    }
}
