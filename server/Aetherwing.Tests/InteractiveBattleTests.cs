using Aetherwing.Core.Battle;
using Aetherwing.Core.Battle.Models;
using Aetherwing.Core.Config;
using Aetherwing.Core.Config.Defs;

namespace Aetherwing.Tests;

/// <summary>
/// 交互式战斗（逐回合指令）：暂停/恢复、手选目标、指令校验、AI 代打与一次性模拟的一致性。
/// </summary>
public class InteractiveBattleTests
{
    private static readonly ConfigDatabase Config = TestConfig.Load();

    private static BattleUnit MakeUnit(string id, int team, int hp = 200, int atk = 30, int def = 10,
        int spd = 10, int mp = 100, double crit = 0, List<string>? skills = null,
        UnitKind kind = UnitKind.Character, bool player = false) => new()
    {
        UnitId = id, Name = id, Kind = kind, Team = team,
        Hp = hp, MaxHp = hp, Mp = mp, MaxMp = mp,
        BaseAttack = atk, BaseDefense = def, BaseSpeed = spd,
        BaseCritRate = crit, CritDamage = 1.5,
        SkillIds = skills ?? new List<string>(),
        IsPlayerControlled = player
    };

    [Fact]
    public void Interactive_PausesAtPlayerUnit()
    {
        var t0 = new List<BattleUnit> { MakeUnit("c1", 0, spd: 99, player: true) };
        var t1 = new List<BattleUnit> { MakeUnit("m1", 1, spd: 1) };
        var engine = new BattleEngine(Config, t0, t1, seed: 1);

        Assert.True(engine.RunUntilInputOrEnd());
        Assert.True(engine.AwaitingInput);
        Assert.Equal("c1", engine.PendingActor!.UnitId);
        // 未提交指令前不产生玩家动作
        Assert.Equal(0, engine.Report.Actions.Count);
    }

    [Fact]
    public void Interactive_AllAutoMatchesSimulate()
    {
        List<BattleUnit> Team0(bool player) => new()
        {
            MakeUnit("c1", 0, hp: 400, atk: 35, crit: 0.3, spd: 12, player: player,
                skills: new List<string> { "yao_duanjin", "tie_lieyue" }),
            MakeUnit("p1", 0, hp: 150, atk: 20, spd: 8, kind: UnitKind.Pet)
        };
        List<BattleUnit> Team1() => new()
        {
            MakeUnit("m1", 1, hp: 300, atk: 25, crit: 0.2, spd: 10),
            MakeUnit("m2", 1, hp: 250, atk: 22, spd: 6)
        };

        var reference = new BattleEngine(Config, Team0(player: false), Team1(), seed: 777).Simulate();

        var engine = new BattleEngine(Config, Team0(player: true), Team1(), seed: 777);
        int guard = 0;
        while (engine.RunUntilInputOrEnd())
        {
            engine.SubmitAutoAction();
            Assert.True(++guard < 500, "交互循环未收敛");
        }
        var interactive = engine.Report;

        Assert.Equal(reference.Turns, interactive.Turns);
        Assert.Equal(reference.Result, interactive.Result);
        Assert.Equal(reference.Actions.Count, interactive.Actions.Count);
        for (int i = 0; i < reference.Actions.Count; i++)
        {
            var a = reference.Actions[i];
            var b = interactive.Actions[i];
            Assert.Equal(a.ActorId, b.ActorId);
            Assert.Equal(a.SkillId ?? "", b.SkillId ?? "");
            Assert.Equal(a.Events.Count, b.Events.Count);
            for (int j = 0; j < a.Events.Count; j++)
            {
                Assert.Equal(a.Events[j].Type, b.Events[j].Type);
                Assert.Equal(a.Events[j].TargetId, b.Events[j].TargetId);
                Assert.Equal(a.Events[j].Value, b.Events[j].Value);
            }
        }
    }

    [Fact]
    public void Interactive_BasicAttackHitsChosenTarget()
    {
        // 默认规则选最低血量目标（m1），玩家手选高血量的 m2
        var t0 = new List<BattleUnit> { MakeUnit("c1", 0, spd: 99, player: true) };
        var t1 = new List<BattleUnit>
        {
            MakeUnit("m1", 1, hp: 100, spd: 1),
            MakeUnit("m2", 1, hp: 300, spd: 1)
        };
        var engine = new BattleEngine(Config, t0, t1, seed: 5);

        Assert.True(engine.RunUntilInputOrEnd());
        var (ok, err) = engine.TrySubmitPlayerAction(null, "m2");
        Assert.True(ok, err ?? "");

        var action = engine.Report.Actions[0];
        Assert.Equal("c1", action.ActorId);
        var dmg = action.Events.First(e => e.Type == BattleEventType.Damage);
        Assert.Equal("m2", dmg.TargetId);
    }

    [Fact]
    public void Interactive_SkillHitsChosenTarget()
    {
        var t0 = new List<BattleUnit>
        {
            MakeUnit("c1", 0, spd: 99, player: true, skills: new List<string> { "yao_duanjin" })
        };
        var t1 = new List<BattleUnit>
        {
            MakeUnit("m1", 1, hp: 100, spd: 1),
            MakeUnit("m2", 1, hp: 300, spd: 1)
        };
        var engine = new BattleEngine(Config, t0, t1, seed: 5);

        Assert.True(engine.RunUntilInputOrEnd());
        var (ok, err) = engine.TrySubmitPlayerAction("yao_duanjin", "m2");
        Assert.True(ok, err ?? "");

        var action = engine.Report.Actions[0];
        Assert.Equal("yao_duanjin", action.SkillId);
        var dmg = action.Events.First(e => e.Type == BattleEventType.Damage);
        Assert.Equal("m2", dmg.TargetId);
    }

    [Fact]
    public void Interactive_RejectsInvalidCommands()
    {
        var t0 = new List<BattleUnit>
        {
            MakeUnit("c1", 0, hp: 5000, def: 100, spd: 99, mp: 5, player: true,
                skills: new List<string> { "yao_duanjin" }),
            MakeUnit("p1", 0, hp: 5000, def: 100, spd: 50, kind: UnitKind.Pet)
        };
        var t1 = new List<BattleUnit> { MakeUnit("m1", 1, hp: 5000, atk: 5, def: 100, spd: 1) };
        var engine = new BattleEngine(Config, t0, t1, seed: 9);

        Assert.True(engine.RunUntilInputOrEnd());

        Assert.Equal("未学会该技能", engine.TrySubmitPlayerAction("no_such_skill", null).Error);
        Assert.Equal("法力不足", engine.TrySubmitPlayerAction("yao_duanjin", null).Error); // mp=5 < 10
        Assert.Equal("目标无效", engine.TrySubmitPlayerAction(null, "p1").Error);          // 普攻打队友
        // 校验失败不消耗行动：仍在等待同一单位
        Assert.True(engine.AwaitingInput);
        Assert.Equal("c1", engine.PendingActor!.UnitId);
        // 合法普攻后正常推进
        Assert.True(engine.TrySubmitPlayerAction(null, null).Ok);
    }

    [Fact]
    public void Interactive_SkillCooldownRejected()
    {
        var t0 = new List<BattleUnit>
        {
            MakeUnit("c1", 0, hp: 8000, def: 200, spd: 99, mp: 200, player: true,
                skills: new List<string> { "tie_lieyue" }) // 冷却2
        };
        var t1 = new List<BattleUnit> { MakeUnit("m1", 1, hp: 8000, atk: 5, def: 200, spd: 1) };
        var engine = new BattleEngine(Config, t0, t1, seed: 11);

        Assert.True(engine.RunUntilInputOrEnd());
        Assert.True(engine.TrySubmitPlayerAction("tie_lieyue", null).Ok);

        Assert.True(engine.RunUntilInputOrEnd()); // 第2回合
        Assert.Equal("技能冷却中", engine.TrySubmitPlayerAction("tie_lieyue", null).Error);
    }

    [Fact]
    public void Interactive_StunnedPlayerDoesNotPause()
    {
        var stun = new BuffDef { Id = "test_stun", Name = "测试眩晕", BlocksAction = true, DurationTurns = 99 };
        var player = MakeUnit("c1", 0, hp: 10000, atk: 10, def: 1000, player: true);
        player.Buffs.Add(new BuffInstance { Def = stun, RemainingTurns = 99 });
        var t1 = new List<BattleUnit> { MakeUnit("m1", 1, hp: 10000, atk: 10, def: 1000) };

        var engine = new BattleEngine(Config, new List<BattleUnit> { player }, t1, seed: 3);

        // 全程眩晕 → 从不暂停，一路跑到 MaxTurns 判负
        Assert.False(engine.RunUntilInputOrEnd());
        Assert.Equal(BattleEngine.MaxTurns, engine.Report.Turns);
        Assert.Contains(engine.Report.Actions,
            a => a.ActorId == "c1" && a.Events.Any(e => e.Type == BattleEventType.Stunned));
    }

    // ── 道具指令 ──

    [Fact]
    public void Item_HealsActingUnitAndConsumesTurn()
    {
        var player = MakeUnit("c1", 0, hp: 500, spd: 99, player: true);
        player.Hp = 50;
        var t1 = new List<BattleUnit> { MakeUnit("m1", 1, hp: 5000, atk: 5, def: 500, spd: 1) };
        var engine = new BattleEngine(Config, new List<BattleUnit> { player }, t1, seed: 21);

        Assert.True(engine.RunUntilInputOrEnd());
        var (ok, err) = engine.TrySubmitItemAction("potion_hp_small", 200, 0);
        Assert.True(ok, err ?? "");

        Assert.Equal(250, player.Hp);
        Assert.False(engine.AwaitingInput); // 行动已消耗

        var action = engine.Report.Actions[0];
        Assert.Null(action.SkillId);
        var use = action.Events.First(e => e.Type == BattleEventType.ItemUse);
        Assert.Equal("potion_hp_small", use.Param);
        Assert.Equal("c1", use.TargetId);
        var heal = action.Events.First(e => e.Type == BattleEventType.Heal);
        Assert.Equal(200, heal.Value);
    }

    [Fact]
    public void Item_HealCappedAtMaxHp()
    {
        var player = MakeUnit("c1", 0, hp: 300, spd: 99, player: true);
        player.Hp = 280;
        var t1 = new List<BattleUnit> { MakeUnit("m1", 1, hp: 5000, atk: 5, def: 500, spd: 1) };
        var engine = new BattleEngine(Config, new List<BattleUnit> { player }, t1, seed: 22);

        Assert.True(engine.RunUntilInputOrEnd());
        Assert.True(engine.TrySubmitItemAction("potion_hp_large", 1500, 0).Ok);

        Assert.Equal(300, player.Hp); // 不溢出
        var heal = engine.Report.Actions[0].Events.First(e => e.Type == BattleEventType.Heal);
        Assert.Equal(20, heal.Value); // 事件写实际回复量而非道具面板值
    }

    [Fact]
    public void Item_ManaRestoreEmitsNegativeMpCost()
    {
        var player = MakeUnit("c1", 0, hp: 500, spd: 99, mp: 100, player: true);
        player.Mp = 10;
        var t1 = new List<BattleUnit> { MakeUnit("m1", 1, hp: 5000, atk: 5, def: 500, spd: 1) };
        var engine = new BattleEngine(Config, new List<BattleUnit> { player }, t1, seed: 23);

        Assert.True(engine.RunUntilInputOrEnd());
        Assert.True(engine.TrySubmitItemAction("potion_mp_medium", 0, 300).Ok);

        Assert.Equal(100, player.Mp);
        var mp = engine.Report.Actions[0].Events.First(e => e.Type == BattleEventType.MpCost);
        Assert.Equal(-90, mp.Value); // 负值=回复
    }

    [Fact]
    public void Item_HealsChosenAllyNotJustTheActor()
    {
        // 宠物先手，玩家给残血的本体嗑药（隔位补人）
        var player = MakeUnit("c1", 0, hp: 500, spd: 5, player: true);
        player.Hp = 60;
        var pet = MakeUnit("p1", 0, hp: 300, spd: 99, kind: UnitKind.Pet, player: true);
        pet.Hp = 200;
        var t1 = new List<BattleUnit> { MakeUnit("m1", 1, hp: 5000, atk: 5, def: 500, spd: 1) };
        var engine = new BattleEngine(Config, new List<BattleUnit> { player, pet }, t1, seed: 25);

        Assert.True(engine.RunUntilInputOrEnd());
        Assert.Equal("p1", engine.PendingActor!.UnitId); // 确认是宠物在行动
        Assert.True(engine.TrySubmitItemAction("potion_hp_small", 200, 0, "c1").Ok);

        Assert.Equal(260, player.Hp);
        Assert.Equal(200, pet.Hp); // 行动者自己没被治到

        var action = engine.Report.Actions[0];
        Assert.Equal("p1", action.Events.First(e => e.Type == BattleEventType.ItemUse).TargetId); // 谁掏的药
        Assert.Equal("c1", action.Events.First(e => e.Type == BattleEventType.Heal).TargetId);    // 药进了谁的嘴
    }

    [Fact]
    public void Item_RejectsEnemyAndDeadTargets()
    {
        var player = MakeUnit("c1", 0, hp: 500, spd: 99, player: true);
        var pet = MakeUnit("p1", 0, hp: 300, spd: 50, kind: UnitKind.Pet);
        pet.Hp = 0; // 已阵亡
        var t1 = new List<BattleUnit> { MakeUnit("m1", 1, hp: 5000, atk: 5, def: 500, spd: 1) };
        var engine = new BattleEngine(Config, new List<BattleUnit> { player, pet }, t1, seed: 26);

        Assert.True(engine.RunUntilInputOrEnd());
        Assert.Equal("目标无效", engine.TrySubmitItemAction("potion_hp_small", 200, 0, "m1").Error); // 敌方
        Assert.Equal("目标无效", engine.TrySubmitItemAction("potion_hp_small", 200, 0, "p1").Error); // 死人
        // 校验失败不消耗行动
        Assert.True(engine.AwaitingInput);
        Assert.True(engine.TrySubmitItemAction("potion_hp_small", 200, 0, null).Ok); // 缺省回落到行动者
    }

    [Fact]
    public void HealSkill_HitsChosenAllyInsteadOfLowestHp()
    {
        // 默认规则救血量比例最低的宠物，玩家改指定给本体（客户端 ally_single 手选目标依赖这条）
        var player = MakeUnit("c1", 0, hp: 500, spd: 99, mp: 200, player: true,
            skills: new List<string> { "chun_chunxi" });
        player.Hp = 400;
        var pet = MakeUnit("p1", 0, hp: 300, spd: 50, kind: UnitKind.Pet);
        pet.Hp = 30; // 血量比例最低 → 默认会救它
        var t1 = new List<BattleUnit> { MakeUnit("m1", 1, hp: 5000, atk: 5, def: 500, spd: 1) };
        var engine = new BattleEngine(Config, new List<BattleUnit> { player, pet }, t1, seed: 27);

        Assert.True(engine.RunUntilInputOrEnd());
        Assert.True(engine.TrySubmitPlayerAction("chun_chunxi", "c1").Ok);

        var heal = engine.Report.Actions[0].Events.First(e => e.Type == BattleEventType.Heal);
        Assert.Equal("c1", heal.TargetId);
        Assert.Equal(30, pet.Hp); // 宠物没被治
    }

    [Fact]
    public void Item_RejectsItemWithoutBattleEffect()
    {
        var t0 = new List<BattleUnit> { MakeUnit("c1", 0, spd: 99, player: true) };
        var t1 = new List<BattleUnit> { MakeUnit("m1", 1, hp: 5000, atk: 5, def: 500, spd: 1) };
        var engine = new BattleEngine(Config, t0, t1, seed: 24);

        Assert.True(engine.RunUntilInputOrEnd());
        Assert.Equal("该道具在战斗中没有效果", engine.TrySubmitItemAction("scroll_recall", 0, 0).Error);
        // 校验失败不消耗行动
        Assert.True(engine.AwaitingInput);
        Assert.Equal("c1", engine.PendingActor!.UnitId);
    }

    // ── 逃跑指令 ──

    private BattleEngine NewFleeEngine(int seed, int mySpeed, int enemySpeed)
    {
        var t0 = new List<BattleUnit> { MakeUnit("c1", 0, hp: 9000, def: 500, spd: mySpeed, player: true) };
        var t1 = new List<BattleUnit> { MakeUnit("m1", 1, hp: 9000, atk: 5, def: 500, spd: enemySpeed) };
        var engine = new BattleEngine(Config, t0, t1, seed: seed);
        engine.RunUntilInputOrEnd();
        return engine;
    }

    [Fact]
    public void Flee_SuccessEndsBattleAsFledNotVictory()
    {
        for (int seed = 1; seed <= 200; seed++)
        {
            var engine = NewFleeEngine(seed, mySpeed: 100, enemySpeed: 10);
            var (ok, err, escaped) = engine.TrySubmitFleeAction();
            Assert.True(ok, err ?? "");
            if (!escaped) continue;

            Assert.True(engine.IsBattleOver());
            Assert.False(engine.RunUntilInputOrEnd());     // 战报当场定稿
            Assert.True(engine.Report.Fled);
            Assert.Equal(0, engine.Report.Result);         // 我方还活着，但逃跑不算胜利
            Assert.Contains(engine.Report.Actions,
                a => a.Events.Any(e => e.Type == BattleEventType.Flee && e.Value == 1));
            return;
        }
        Assert.True(false, "200 个种子内一次都没逃掉，成功率公式可能有问题");
    }

    [Fact]
    public void Flee_FailureConsumesTheActionAndBattleGoesOn()
    {
        for (int seed = 1; seed <= 200; seed++)
        {
            var engine = NewFleeEngine(seed, mySpeed: 10, enemySpeed: 100);
            var (ok, err, escaped) = engine.TrySubmitFleeAction();
            Assert.True(ok, err ?? "");
            if (escaped) continue;

            Assert.False(engine.IsBattleOver());
            Assert.False(engine.Report.Fled);
            Assert.False(engine.AwaitingInput);            // 本次行动已白白消耗
            Assert.Contains(engine.Report.Actions,
                a => a.Events.Any(e => e.Type == BattleEventType.Flee && e.Value == 0));
            Assert.True(engine.RunUntilInputOrEnd());      // 下个回合继续问玩家
            return;
        }
        Assert.True(false, "200 个种子内一次都没逃失败，成功率公式可能有问题");
    }

    [Fact]
    public void Flee_ChanceScalesWithSpeedAdvantage()
    {
        int Escapes(int mySpeed, int enemySpeed)
        {
            int n = 0;
            for (int seed = 1; seed <= 120; seed++)
                if (NewFleeEngine(seed, mySpeed, enemySpeed).TrySubmitFleeAction().Escaped) n++;
            return n;
        }

        int fast = Escapes(100, 10); // 上限 90%
        int slow = Escapes(10, 100); // 下限 15%
        Assert.True(fast >= 90, $"速度碾压时逃跑成功次数偏低: {fast}/120");
        Assert.True(slow <= 36, $"速度被碾压时逃跑成功次数偏高: {slow}/120");
    }

    [Fact]
    public void Interactive_StalemateEndsAtMaxTurns()
    {
        var t0 = new List<BattleUnit> { MakeUnit("c1", 0, hp: 10000, atk: 10, def: 1000, player: true) };
        var t1 = new List<BattleUnit> { MakeUnit("m1", 1, hp: 10000, atk: 10, def: 1000) };
        var engine = new BattleEngine(Config, t0, t1, seed: 4);

        int guard = 0;
        while (engine.RunUntilInputOrEnd())
        {
            engine.SubmitAutoAction();
            Assert.True(++guard < 500, "交互循环未收敛");
        }

        Assert.Equal(BattleEngine.MaxTurns, engine.Report.Turns);
        Assert.Equal(0, engine.Report.Result);
    }
}
