using Aetherwing.Core.Battle;
using Aetherwing.Core.Battle.Models;
using Aetherwing.Core.Config;

namespace Aetherwing.Tests;

/// <summary>
/// 自动战斗 AI 选技能策略：按"这次行动的期望 HP 收益 − MP 成本"取最优，普攻作为 0 成本保底选项参与比较。
/// 重点锁定旧版贪心算法（只按 power×comboHits 排序）会做错的几类判断。
/// </summary>
public class BattleAiTests
{
    private static readonly ConfigDatabase Config = TestConfig.Load();

    private static BattleUnit MakeUnit(string id, int team, int hp = 1000, int atk = 100, int def = 10,
        int spd = 10, int mp = 200, List<string>? skills = null, UnitKind kind = UnitKind.Character) => new()
    {
        UnitId = id, Name = id, Kind = kind, Team = team,
        Hp = hp, MaxHp = hp, Mp = mp, MaxMp = mp,
        BaseAttack = atk, BaseDefense = def, BaseSpeed = spd,
        BaseCritRate = 0, CritDamage = 1.5,
        SkillIds = skills ?? new List<string>()
    };

    /// <summary>
    /// 多目标时选 AOE：yao_wanfeng(全体,威力1.0) 单次威力低于 yao_duanjin(单体,威力1.5)，
    /// 但打 3 个目标的总收益更高。旧贪心只比 power 数字，永远选不到 AOE。
    /// </summary>
    [Fact]
    public void ChooseSkill_PrefersAoeWhenItHitsMoreTargets()
    {
        var actor = MakeUnit("a", 0, skills: new List<string> { "yao_duanjin", "yao_wanfeng" });
        var units = new List<BattleUnit> { actor, MakeUnit("e1", 1), MakeUnit("e2", 1), MakeUnit("e3", 1) };

        var pick = new BattleAI(Config).ChooseSkill(actor, units);

        Assert.NotNull(pick);
        Assert.Equal("yao_wanfeng", pick!.Id);
    }

    /// <summary>只有一个目标时同样两个技能应该改选单体高威力技——收益评估是随场上目标数变化的。</summary>
    [Fact]
    public void ChooseSkill_PrefersSingleTargetWhenOnlyOneEnemy()
    {
        var actor = MakeUnit("a", 0, skills: new List<string> { "yao_duanjin", "yao_wanfeng" });
        var units = new List<BattleUnit> { actor, MakeUnit("e1", 1) };

        var pick = new BattleAI(Config).ChooseSkill(actor, units);

        Assert.NotNull(pick);
        Assert.Equal("yao_duanjin", pick!.Id);
    }

    /// <summary>
    /// 单次收益低于普攻时应该直接平A，不为了"有技能就放"白扣 MP：
    /// hai_hanchao 是威力 0.8 的单段 AOE，场上只有一个敌人时不如威力 1.0 的免费普攻。
    /// </summary>
    [Fact]
    public void ChooseSkill_FallsBackToBasicAttackWhenSkillIsWeakerThanIt()
    {
        var actor = MakeUnit("a", 0, skills: new List<string> { "hai_hanchao" });
        var units = new List<BattleUnit> { actor, MakeUnit("e1", 1) };

        Assert.Null(new BattleAI(Config).ChooseSkill(actor, units));
    }

    /// <summary>同一个技能在敌人变多后就该被选用（0.8 威力打 3 个目标 &gt; 1.0 威力打 1 个）。</summary>
    [Fact]
    public void ChooseSkill_UsesSameWeakAoeOnceTargetsMultiply()
    {
        var actor = MakeUnit("a", 0, skills: new List<string> { "hai_hanchao" });
        var units = new List<BattleUnit> { actor, MakeUnit("e1", 1), MakeUnit("e2", 1), MakeUnit("e3", 1) };

        var pick = new BattleAI(Config).ChooseSkill(actor, units);

        Assert.NotNull(pick);
        Assert.Equal("hai_hanchao", pick!.Id);
    }

    /// <summary>残血目标用普攻就能收掉时不该再交技能：超出目标剩余血量的伤害没有价值。</summary>
    [Fact]
    public void ChooseSkill_DoesNotSpendMpOnOverkill()
    {
        var actor = MakeUnit("a", 0, skills: new List<string> { "yao_duanjin" });
        var units = new List<BattleUnit> { actor, MakeUnit("e1", 1, hp: 8) };

        Assert.Null(new BattleAI(Config).ChooseSkill(actor, units));
    }

    /// <summary>队友濒死时优先救人，而不是继续输出。</summary>
    [Fact]
    public void ChooseSkill_HealsDyingAlly()
    {
        var actor = MakeUnit("a", 0, atk: 50, skills: new List<string> { "chun_chunxi" });
        var ally = MakeUnit("ally", 0, hp: 500);
        ally.Hp = 20; // 濒死：一轮内会被打死
        var units = new List<BattleUnit> { actor, ally, MakeUnit("e1", 1, atk: 100) };

        var pick = new BattleAI(Config).ChooseSkill(actor, units);

        Assert.NotNull(pick);
        Assert.Equal("chun_chunxi", pick!.Id);
    }

    /// <summary>全员满血时治疗收益为 0（溢疗不计价），应该去输出。</summary>
    [Fact]
    public void ChooseSkill_DoesNotHealFullHpTeam()
    {
        var actor = MakeUnit("a", 0, atk: 50, skills: new List<string> { "chun_chunxi" });
        var units = new List<BattleUnit> { actor, MakeUnit("ally", 0), MakeUnit("e1", 1, atk: 100) };

        Assert.Null(new BattleAI(Config).ChooseSkill(actor, units));
    }

    /// <summary>增益已在身上且还剩多个回合时不重复叠（旧版有 30% 概率无脑重放，白白浪费一次行动）。</summary>
    [Fact]
    public void ChooseSkill_DoesNotReapplyActiveBuff()
    {
        var actor = MakeUnit("a", 0, def: 100, atk: 30, skills: new List<string> { "pskill_harden" });
        var enemy = MakeUnit("e1", 1);
        var units = new List<BattleUnit> { actor, enemy };
        var ai = new BattleAI(Config);

        var first = ai.ChooseSkill(actor, units);
        Assert.NotNull(first);
        Assert.Equal("pskill_harden", first!.Id);

        new SkillExecutor(Config, new Random(1), units).ExecuteSkill(actor, first);

        // 硬化仍在身上（2 回合），再放一次没有收益 → 转为输出
        Assert.Null(ai.ChooseSkill(actor, units));
    }

    /// <summary>同一战况必然得到同一选择：战报可回放、交互模式 AI 代打与一次性模拟一致的前提。</summary>
    [Fact]
    public void ChooseSkill_IsDeterministic()
    {
        var actor = MakeUnit("a", 0, skills: new List<string> { "yao_duanjin", "yao_wanfeng", "yao_lianpo" });
        var units = new List<BattleUnit> { actor, MakeUnit("e1", 1), MakeUnit("e2", 1) };
        var ai = new BattleAI(Config);

        var first = ai.ChooseSkill(actor, units);
        for (int i = 0; i < 20; i++)
            Assert.Equal(first?.Id, ai.ChooseSkill(actor, units)?.Id);
    }
}
