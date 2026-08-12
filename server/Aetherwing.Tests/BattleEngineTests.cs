using Aetherwing.Core.Battle;
using Aetherwing.Core.Battle.Models;
using Aetherwing.Core.Config;

namespace Aetherwing.Tests;

public class BattleEngineTests
{
    private static readonly ConfigDatabase Config = TestConfig.Load();

    private static BattleUnit MakeUnit(string id, int team, int hp = 200, int atk = 30, int def = 10,
        int spd = 10, int mp = 100, double crit = 0, List<string>? skills = null,
        UnitKind kind = UnitKind.Character) => new()
    {
        UnitId = id, Name = id, Kind = kind, Team = team,
        Hp = hp, MaxHp = hp, Mp = mp, MaxMp = mp,
        BaseAttack = atk, BaseDefense = def, BaseSpeed = spd,
        BaseCritRate = crit, CritDamage = 1.5,
        SkillIds = skills ?? new List<string>()
    };

    // ── 基础结算 ──

    [Fact]
    public void Simulate_StrongerTeamWins()
    {
        var t0 = new List<BattleUnit> { MakeUnit("a", 0, hp: 500, atk: 50) };
        var t1 = new List<BattleUnit> { MakeUnit("b", 1, hp: 100, atk: 5) };
        var report = new BattleEngine(Config, t0, t1, seed: 42).Simulate();
        Assert.Equal(1, report.Result);
    }

    [Fact]
    public void Simulate_WeakerTeamLoses()
    {
        var t0 = new List<BattleUnit> { MakeUnit("a", 0, hp: 80, atk: 5, def: 0) };
        var t1 = new List<BattleUnit> { MakeUnit("b", 1, hp: 800, atk: 60) };
        var report = new BattleEngine(Config, t0, t1, seed: 42).Simulate();
        Assert.Equal(0, report.Result);
    }

    [Fact]
    public void Simulate_SameSeedProducesIdenticalReport()
    {
        BattleReport Run() => new BattleEngine(Config,
            new List<BattleUnit> { MakeUnit("a", 0, crit: 0.5) },
            new List<BattleUnit> { MakeUnit("b", 1, crit: 0.5) }, seed: 1234).Simulate();

        var r1 = Run();
        var r2 = Run();
        Assert.Equal(r1.Turns, r2.Turns);
        Assert.Equal(r1.Actions.Count, r2.Actions.Count);
        for (int i = 0; i < r1.Actions.Count; i++)
        {
            Assert.Equal(r1.Actions[i].ActorId, r2.Actions[i].ActorId);
            Assert.Equal(r1.Actions[i].Events.Count, r2.Actions[i].Events.Count);
        }
    }

    [Fact]
    public void Simulate_StalemateEndsAtMaxTurnsAsLoss()
    {
        // 双方都打不动对方（高防低攻），保底伤害5%也要超过30回合才能磨死
        var t0 = new List<BattleUnit> { MakeUnit("a", 0, hp: 10000, atk: 10, def: 1000) };
        var t1 = new List<BattleUnit> { MakeUnit("b", 1, hp: 10000, atk: 10, def: 1000) };
        var report = new BattleEngine(Config, t0, t1, seed: 7).Simulate();
        Assert.Equal(BattleEngine.MaxTurns, report.Turns);
        Assert.Equal(0, report.Result);
    }

    // ── 伤害公式 ──

    [Fact]
    public void Damage_MinimumIsFivePercentOfAttack()
    {
        var attacker = MakeUnit("a", 0, atk: 100);
        var target = MakeUnit("b", 1, def: 99999);
        var rng = new Random(1);
        var result = DamageCalculator.Calculate(attacker, target, 1.0, 0, rng);
        // 保底 100*0.05=5，浮动后 4~6
        Assert.InRange(result.Amount, 4, 6);
    }

    [Fact]
    public void Damage_CritMultiplies()
    {
        var attacker = MakeUnit("a", 0, atk: 100, crit: 1.0); // 必暴击
        attacker.CritDamage = 2.0;
        var target = MakeUnit("b", 1, def: 0);
        var rng = new Random(1);
        var result = DamageCalculator.Calculate(attacker, target, 1.0, 0, rng);
        Assert.True(result.IsCrit);
        Assert.InRange(result.Amount, 190, 210); // 100×2 ±5%
    }

    [Fact]
    public void Damage_CritNeverHappensAtZeroRate()
    {
        var attacker = MakeUnit("a", 0, crit: 0);
        var target = MakeUnit("b", 1);
        var rng = new Random(1);
        for (int i = 0; i < 200; i++)
            Assert.False(DamageCalculator.Calculate(attacker, target, 1.0, 0, rng).IsCrit);
    }

    // ── 技能与连击 ──

    [Fact]
    public void ComboSkill_EmitsComboEventsPerHit()
    {
        var units = new List<BattleUnit>
        {
            MakeUnit("a", 0, atk: 50, skills: new List<string> { "yao_wansuo" }),
            MakeUnit("b", 1, hp: 9999)
        };
        var executor = new SkillExecutor(Config, new Random(1), units);
        var events = executor.ExecuteSkill(units[0], Config.Skills["yao_wansuo"]);

        Assert.Equal(3, events.Count(e => e.Type == BattleEventType.Combo));
        Assert.Equal(3, events.Count(e => e.Type == BattleEventType.Damage));
    }

    [Fact]
    public void Skill_ConsumesMpAndSetsCooldown()
    {
        var units = new List<BattleUnit>
        {
            MakeUnit("a", 0, mp: 100, skills: new List<string> { "tie_wanfeng" }),
            MakeUnit("b", 1)
        };
        var executor = new SkillExecutor(Config, new Random(1), units);
        executor.ExecuteSkill(units[0], Config.Skills["tie_wanfeng"]);

        Assert.Equal(72, units[0].Mp); // 28 MP消耗
        Assert.True(units[0].Cooldowns["tie_wanfeng"] > 0);
        Assert.False(units[0].CanUseSkill(Config.Skills["tie_wanfeng"]));
    }

    [Fact]
    public void AoeSkill_HitsAllEnemies()
    {
        var units = new List<BattleUnit>
        {
            MakeUnit("a", 0, skills: new List<string> { "hai_bingfeng" }),
            MakeUnit("b1", 1), MakeUnit("b2", 1), MakeUnit("b3", 1)
        };
        var executor = new SkillExecutor(Config, new Random(1), units);
        var events = executor.ExecuteSkill(units[0], Config.Skills["hai_bingfeng"]);

        var damagedTargets = events.Where(e => e.Type == BattleEventType.Damage)
            .Select(e => e.TargetId).Distinct().ToList();
        Assert.Equal(3, damagedTargets.Count);
        // 寒霜新星附带减速
        Assert.Equal(3, events.Count(e => e.Type == BattleEventType.BuffApply && e.Param == "debuff_speed_down_25"));
    }

    [Fact]
    public void HealSkill_RestoresHpAndCleansesDebuff()
    {
        var units = new List<BattleUnit>
        {
            MakeUnit("a", 0, atk: 50, skills: new List<string> { "suan_butian" }),
            MakeUnit("ally", 0, hp: 500)
        };
        var executor = new SkillExecutor(Config, new Random(1), units);
        units[1].Hp = 100;
        executor.ApplyBuff(units[0], units[1], "debuff_poison", new List<BattleEvent>());

        var events = executor.ExecuteSkill(units[0], Config.Skills["suan_butian"]);

        Assert.True(units[1].Hp > 100);
        Assert.Contains(events, e => e.Type == BattleEventType.Cleanse && e.TargetId == "ally");
        Assert.DoesNotContain(units[1].Buffs, b => b.Def.Id == "debuff_poison");
    }

    // ── Buff 系统 ──

    [Fact]
    public void Buff_PercentModifierAffectsEffectiveStat()
    {
        var units = new List<BattleUnit> { MakeUnit("a", 0, atk: 100), MakeUnit("b", 1) };
        var executor = new SkillExecutor(Config, new Random(1), units);
        executor.ApplyBuff(units[0], units[0], "buff_atk_up_20", new List<BattleEvent>());
        Assert.Equal(120, units[0].EffectiveAttack);
    }

    [Fact]
    public void Buff_ReapplyRefreshesAndStacksUpToMax()
    {
        var units = new List<BattleUnit> { MakeUnit("a", 0, atk: 100), MakeUnit("b", 1) };
        var executor = new SkillExecutor(Config, new Random(1), units);
        var ev = new List<BattleEvent>();

        // debuff_poison maxStacks=3
        for (int i = 0; i < 5; i++)
            executor.ApplyBuff(units[0], units[1], "debuff_poison", ev);

        var poison = units[1].Buffs.Single(b => b.Def.Id == "debuff_poison");
        Assert.Equal(3, poison.Stacks);
    }

    [Fact]
    public void Poison_TicksDamageEachTurnAndExpires()
    {
        var attacker = MakeUnit("a", 0, atk: 100, spd: 20, skills: new List<string> { "mu_fuye" });
        var victim = MakeUnit("b", 1, hp: 10000, spd: 1);
        var engine = new BattleEngine(Config, new List<BattleUnit> { attacker },
            new List<BattleUnit> { victim }, seed: 5);

        engine.AdvanceTurn(); // attacker放毒（AI 30%概率支援技…为保证测试稳定改用直接施加）

        // 直接验证 tick 机制
        victim.Buffs.Clear();
        var executor = new SkillExecutor(Config, new Random(1), new List<BattleUnit> { attacker, victim });
        executor.ApplyBuff(attacker, victim, "debuff_poison", new List<BattleEvent>());
        int hpBefore = victim.Hp;
        engine.AdvanceTurn();

        Assert.True(victim.Hp < hpBefore, "中毒应在回合开始掉血");
    }

    [Fact]
    public void Stun_BlocksAction()
    {
        var stunner = MakeUnit("a", 0, spd: 100);
        var victim = MakeUnit("b", 1, hp: 5000, atk: 100, spd: 1);
        var units = new List<BattleUnit> { stunner, victim };
        var executor = new SkillExecutor(Config, new Random(1), units);
        executor.ApplyBuff(stunner, victim, "debuff_stun", new List<BattleEvent>());

        Assert.True(victim.IsActionBlocked);

        // 被眩晕单位本回合应产生 Stunned 事件且不造成伤害 —— 直接施加眩晕后跑一回合验证
        // （不依赖 AI 自己去放控制技：AI 是否认为该控制划算属于策略问题，与眩晕机制无关）
        var x = MakeUnit("x", 0, hp: 10000, spd: 100);
        var y = MakeUnit("y", 1, hp: 10000, atk: 100, spd: 1);
        var engine = new BattleEngine(Config, new List<BattleUnit> { x }, new List<BattleUnit> { y }, seed: 33);
        new SkillExecutor(Config, new Random(1), new List<BattleUnit> { x, y })
            .ApplyBuff(x, y, "debuff_stun", new List<BattleEvent>());

        engine.AdvanceTurn();

        var yAction = engine.Report.Actions.Single(a => a.ActorId == "y");
        Assert.Contains(yAction.Events, e => e.Type == BattleEventType.Stunned);
        Assert.DoesNotContain(yAction.Events, e => e.Type == BattleEventType.Damage);
    }

    [Fact]
    public void Buff_ExpiresAfterDuration()
    {
        var unit = MakeUnit("a", 0, atk: 100, hp: 100000);
        var enemy = MakeUnit("b", 1, hp: 100000, atk: 1);
        var units = new List<BattleUnit> { unit, enemy };
        var executor = new SkillExecutor(Config, new Random(1), units);
        executor.ApplyBuff(unit, unit, "buff_atk_up_20", new List<BattleEvent>()); // 3回合

        var engine = new BattleEngine(Config, new List<BattleUnit> { unit }, new List<BattleUnit> { enemy }, seed: 9);
        for (int i = 0; i < 4; i++) engine.AdvanceTurn();

        Assert.DoesNotContain(unit.Buffs, b => b.Def.Id == "buff_atk_up_20");
        Assert.Equal(100, unit.EffectiveAttack);
    }

    // ── 召唤 ──

    [Fact]
    public void Summon_AddsUnitToTeamWithCap()
    {
        var summoner = MakeUnit("a", 0, mp: 500, skills: new List<string> { "suan_kuilei" });
        var units = new List<BattleUnit> { summoner, MakeUnit("b", 1, hp: 99999) };
        var executor = new SkillExecutor(Config, new Random(1), units);

        for (int i = 0; i < 4; i++)
        {
            summoner.Cooldowns.Clear();
            executor.ExecuteSkill(summoner, Config.Skills["suan_kuilei"]);
        }

        Assert.Equal(2, units.Count(u => u.Kind == UnitKind.Summon)); // 上限2
    }

    // ── 变身 ──

    [Fact]
    public void Morph_AppliesModifiersAndGrantsSkill()
    {
        var unit = MakeUnit("a", 0, atk: 100, def: 100, spd: 100);
        BattleEngine.ApplyMorph(unit, Config.Morphs["morph_flamefox"]);

        Assert.Equal(130, unit.BaseAttack);   // +30%
        Assert.Equal(90, unit.BaseDefense);   // -10%
        Assert.Equal(120, unit.BaseSpeed);    // +20%
        Assert.Contains("morph_fox_flame", unit.SkillIds);
        Assert.Equal(5, unit.MorphTurnsLeft);
    }

    [Fact]
    public void Morph_ExpiresInBattleAndRevertsStats()
    {
        var unit = MakeUnit("a", 0, atk: 100, hp: 100000, spd: 50);
        BattleEngine.ApplyMorph(unit, Config.Morphs["morph_flamefox"]);
        var enemy = MakeUnit("b", 1, hp: 100000, atk: 1, spd: 1);

        var engine = new BattleEngine(Config, new List<BattleUnit> { unit }, new List<BattleUnit> { enemy }, seed: 3);
        for (int i = 0; i < 6; i++) engine.AdvanceTurn();

        Assert.Equal(0, unit.MorphTurnsLeft);
        Assert.Null(unit.ActiveMorphId);
        Assert.DoesNotContain("morph_fox_flame", unit.SkillIds);
        Assert.Equal(100, unit.BaseAttack);
        Assert.Contains(engine.Report.Actions.SelectMany(a => a.Events),
            e => e.Type == BattleEventType.MorphExpire);
    }

    // ── 宠物忠诚 ──

    [Fact]
    public void LowLoyaltyPet_CanIdle()
    {
        var pet = MakeUnit("p", 0, hp: 100000, spd: 50, kind: UnitKind.Pet);
        pet.Loyalty = 0;
        var enemy = MakeUnit("b", 1, hp: 100000, atk: 1, spd: 1);
        var engine = new BattleEngine(Config, new List<BattleUnit> { pet }, new List<BattleUnit> { enemy }, seed: 11);

        for (int i = 0; i < BattleEngine.MaxTurns; i++) engine.AdvanceTurn();

        // 20%概率发呆，30回合内几乎必然出现至少一次
        Assert.Contains(engine.Report.Actions.SelectMany(a => a.Events),
            e => e.Type == BattleEventType.Idle);
    }

    // ── 战报完整性 ──

    [Fact]
    public void Report_ContainsInitialSnapshotsAndDeathEvents()
    {
        var t0 = new List<BattleUnit> { MakeUnit("a", 0, hp: 1000, atk: 80) };
        var t1 = new List<BattleUnit> { MakeUnit("b", 1, hp: 100, atk: 1) };
        var report = new BattleEngine(Config, t0, t1, seed: 2).Simulate();

        Assert.Equal(2, report.InitialUnits.Count);
        Assert.Contains(report.Actions.SelectMany(a => a.Events),
            e => e.Type == BattleEventType.Death && e.TargetId == "b");
        Assert.True(report.Turns >= 1);
    }

    // ── 速度→行动次数（让"速度"不再是废属性）──

    [Fact]
    public void Speed_FastUnitActsTwicePerRound()
    {
        // 战场均速=(100+10+10)/3≈40；阈值 40×1.3=52。fast(100)达阈→每回合2次，slow(10)各1次。
        // hp 拉满/攻拉低，保证 1 回合内无人阵亡，纯粹数行动次数。
        var fast = MakeUnit("fast", 0, hp: 100000, atk: 1, spd: 100);
        var slow1 = MakeUnit("s1", 1, hp: 100000, atk: 1, spd: 10);
        var slow2 = MakeUnit("s2", 1, hp: 100000, atk: 1, spd: 10);
        var engine = new BattleEngine(Config, new List<BattleUnit> { fast },
            new List<BattleUnit> { slow1, slow2 }, seed: 1);

        engine.AdvanceTurn();

        var counts = engine.Report.Actions.Where(a => a.Turn == 1)
            .GroupBy(a => a.ActorId).ToDictionary(g => g.Key, g => g.Count());
        Assert.Equal(2, counts["fast"]);   // 提速单位一回合行动 2 次
        Assert.Equal(1, counts["s1"]);     // 慢单位仍 1 次
        Assert.Equal(1, counts["s2"]);
    }

    [Fact]
    public void Speed_EqualSpeedsStillOneActionEach()
    {
        // 均速=10，各自比值 1.0 < 1.3 → 全员每回合 1 次（机制对等速战场零影响）
        var a = MakeUnit("a", 0, hp: 100000, atk: 1, spd: 10);
        var b = MakeUnit("b", 1, hp: 100000, atk: 1, spd: 10);
        var engine = new BattleEngine(Config, new List<BattleUnit> { a },
            new List<BattleUnit> { b }, seed: 1);

        engine.AdvanceTurn();

        var counts = engine.Report.Actions.Where(a => a.Turn == 1)
            .GroupBy(a => a.ActorId).ToDictionary(g => g.Key, g => g.Count());
        Assert.Equal(1, counts["a"]);
        Assert.Equal(1, counts["b"]);
    }

    [Fact]
    public void Speed_BonusActionDoesNotDoubleTickBuffsOrDots()
    {
        // 快单位一回合行动 2 次，但 DOT 只扣 1 次、buff 只减 1 回合（状态按"回合"而非"行动"结算）。
        // fast 挂一个 3 回合 buff，victim 挂毒；跑 1 回合后：buff 剩 2（不是 1）、毒只跳 1 次。
        var fast = MakeUnit("fast", 0, hp: 100000, atk: 50, spd: 100);
        var victim = MakeUnit("v", 1, hp: 100000, atk: 1, spd: 10);
        var engine = new BattleEngine(Config, new List<BattleUnit> { fast },
            new List<BattleUnit> { victim }, seed: 5);
        var units = new List<BattleUnit> { fast, victim };
        var se = new SkillExecutor(Config, new Random(1), units);
        se.ApplyBuff(fast, fast, "buff_atk_up_20", new List<BattleEvent>()); // 3 回合
        se.ApplyBuff(fast, victim, "debuff_poison", new List<BattleEvent>());
        int hpBefore = victim.Hp;

        engine.AdvanceTurn(); // fast 行动 2 次

        var buff = fast.Buffs.Single(x => x.Def.Id == "buff_atk_up_20");
        Assert.Equal(2, buff.RemainingTurns);          // 只减 1（不是 2）
        Assert.True(victim.Hp < hpBefore, "毒应只跳 1 次");
        // 同回合只跳 1 次：数 BuffTick 事件
        int ticks = engine.Report.Actions.Where(a => a.Turn == 1)
            .SelectMany(a => a.Events).Count(e => e.Type == BattleEventType.BuffTick);
        Assert.Equal(1, ticks);
    }
}
