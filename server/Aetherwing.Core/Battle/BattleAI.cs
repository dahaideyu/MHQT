using Aetherwing.Core.Battle.Models;
using Aetherwing.Core.Config;
using Aetherwing.Core.Config.Defs;
using Aetherwing.Core.Formulas;

namespace Aetherwing.Core.Battle;

/// <summary>
/// 自动战斗 AI（玩家自动战斗与怪物共用）：对每个当前可用的技能估算"这一次行动的期望收益"，
/// 全部折算成 HP 当量（打出的有效伤害 / 挡下的伤害 / 回上的血），再减去 MP 机会成本，取最高分。
/// 普通攻击（威力 1.0、0 MP、无冷却）作为保底选项一起参与比较，所以技能只有真比普攻划算才会被选中。
///
/// 取代旧版"按 power×comboHits 贪心排序"：旧版不看 AOE 命中几个目标、不看溢出伤害、不看 MP/冷却成本，
/// 导致任何 power 不高于自身 1 级基础技的技能永远选不上（隐藏地板），5~25 级解锁的技能被整体架空。
///
/// 全程不使用随机数：同一战况必然得到同一选择，战报可回放，且交互模式下 AI 代打与一次性 Simulate() 一致。
/// </summary>
public class BattleAI
{
    /// <summary>收益相差在此比例内视为等价，取更省 MP 的那个。</summary>
    private const double TieBandRatio = 0.98;

    /// <summary>击杀的额外价值 = 目标多少回合的输出（少挨一轮）。</summary>
    private const double KillTempoTurns = 1.0;

    /// <summary>Buff/Debuff 计价时最多按几回合折算（战斗通常在 30 回合内结束，过长的持续时间不宜全额计价）。</summary>
    private const int MaxValuedTurns = 4;

    /// <summary>召唤物按存活几回合折算价值。</summary>
    private const double SummonValuedTurns = 3.0;

    /// <summary>速度增减折算成输出的比例（影响出手顺序，不直接产生伤害）。</summary>
    private const double SpeedValueRatio = 0.15;

    /// <summary>常规治疗的价值权重：回血不推进胜负（30 回合超时判负），单位血量不如同等伤害值钱。</summary>
    private const double HealValueWeight = 0.5;

    /// <summary>目标一轮内可能被打死时的治疗权重：避免减员比多打一次伤害重要。</summary>
    private const double UrgentHealWeight = 1.5;

    /// <summary>与 SkillExecutor.SummonUnit 保持一致的每队召唤物上限。</summary>
    private const int MaxSummonsPerTeam = 2;

    private readonly ConfigDatabase _config;

    public BattleAI(ConfigDatabase config)
    {
        _config = config;
    }

    /// <summary>返回选择的技能，null 表示普通攻击。</summary>
    public SkillDef? ChooseSkill(BattleUnit actor, List<BattleUnit> allUnits)
    {
        var enemies = allUnits.Where(u => u.Team != actor.Team && u.IsAlive).ToList();
        if (enemies.Count == 0) return null;
        var allies = allUnits.Where(u => u.Team == actor.Team && u.IsAlive).ToList();

        // 保底基准：普攻打默认目标（最低血量的敌人），成本 0
        double basicScore = ExpectedAttackValue(
            actor, new List<BattleUnit> { enemies.OrderBy(u => u.Hp).First() },
            power: 1.0, critBonus: 0, hits: 1, buffId: null, allUnits);
        double mpPrice = MpUnitPrice(actor, basicScore);

        var options = new List<(SkillDef Skill, double Net)>();
        foreach (var id in actor.SkillIds)
        {
            var skill = _config.Skills.GetValueOrDefault(id);
            if (skill == null || !actor.CanUseSkill(skill)) continue;

            double value = ScoreSkill(actor, skill, allUnits, enemies, allies);
            if (value <= 0) continue;

            options.Add((skill, value - skill.MpCost * mpPrice));
        }

        double bestNet = basicScore;
        foreach (var o in options)
            if (o.Net > bestNet) bestNet = o.Net;

        if (bestNet <= basicScore) return null; // 没有技能比普攻更划算

        // 收益接近时优先省 MP（顺序无关，保证同一战况选择唯一）
        SkillDef? pick = null;
        double threshold = bestNet * TieBandRatio;
        foreach (var o in options)
        {
            if (o.Net < threshold) continue;
            if (pick == null || o.Skill.MpCost < pick.MpCost) pick = o.Skill;
        }
        return pick;
    }

    private double ScoreSkill(BattleUnit actor, SkillDef skill, List<BattleUnit> allUnits,
        List<BattleUnit> enemies, List<BattleUnit> allies)
    {
        var targets = PredictTargets(actor, skill, enemies, allies);
        if (targets.Count == 0) return 0;

        switch (skill.SkillType)
        {
            case "attack":
                return ExpectedAttackValue(actor, targets, skill.Power, skill.CritBonus,
                    Math.Max(1, skill.ComboHits), skill.BuffId, allUnits);

            case "heal":
                return ExpectedHealValue(actor, targets, skill, allUnits);

            case "buff":
            case "debuff":
                if (skill.BuffId == null) return 0;
                return targets.Sum(t => BuffValue(actor, t, skill.BuffId, allUnits));

            case "summon":
                return ExpectedSummonValue(actor, skill, allUnits, enemies);

            default:
                return 0;
        }
    }

    /// <summary>镜像 SkillExecutor.SelectTargets（无玩家手选目标时）的选目标规则。</summary>
    private static List<BattleUnit> PredictTargets(BattleUnit actor, SkillDef skill,
        List<BattleUnit> enemies, List<BattleUnit> allies) =>
        skill.TargetType switch
        {
            "enemy_single" => Single(enemies.OrderBy(u => u.Hp).FirstOrDefault()),
            "enemy_all" => enemies,
            "ally_single" => Single(allies.OrderBy(u => (double)u.Hp / Math.Max(1, u.MaxHp)).FirstOrDefault()),
            "ally_all" => allies,
            "ally_pets" => allies.Where(u => u.Kind is UnitKind.Pet or UnitKind.Summon).ToList(),
            "self" => new List<BattleUnit> { actor },
            _ => new List<BattleUnit>()
        };

    private static List<BattleUnit> Single(BattleUnit? unit) =>
        unit == null ? new List<BattleUnit>() : new List<BattleUnit> { unit };

    /// <summary>伤害类收益：逐目标累加，超过目标剩余血量的部分不计价（溢出伤害没有价值）。</summary>
    private double ExpectedAttackValue(BattleUnit actor, List<BattleUnit> targets, double power,
        double critBonus, int hits, string? buffId, List<BattleUnit> allUnits)
    {
        double total = 0;
        foreach (var t in targets)
        {
            double dmg = ExpectedHitDamage(actor, t, power, critBonus) * hits;
            total += Math.Min(dmg, t.Hp);

            if (dmg >= t.Hp)
                total += ExpectedOutputPerTurn(t, allUnits) * KillTempoTurns; // 击杀=少挨它一轮
            else if (buffId != null)
                total += BuffValue(actor, t, buffId, allUnits);               // 附带 debuff 只有目标活着才吃得到
        }
        return total;
    }

    /// <summary>DamageCalculator.Calculate 的期望值（去掉 ±5% 浮动，暴击按概率折算）。</summary>
    private static double ExpectedHitDamage(BattleUnit attacker, BattleUnit target, double power, double critBonus)
    {
        double raw = Math.Max(attacker.EffectiveAttack * power - target.EffectiveDefense * 0.6,
            attacker.EffectiveAttack * 0.05);
        raw *= ElementSystem.Multiplier(attacker.Element, target.Element);
        double crit = Math.Clamp(attacker.EffectiveCritRate + critBonus, 0, 1);
        return raw * (1 + crit * Math.Max(0, attacker.CritDamage - 1));
    }

    /// <summary>
    /// 该单位一次行动打在指定对手身上的期望伤害。按它自己最强的攻击技威力估（普攻 1.0 打底）——
    /// 挡下一个技能型敌人的行动，价值明显高于挡下一次平A，按 1.0 一刀切会系统性低估控制技与减攻。
    /// </summary>
    private double PerActionDamage(BattleUnit attacker, BattleUnit target)
    {
        double power = 1.0;
        foreach (var id in attacker.SkillIds)
        {
            var s = _config.Skills.GetValueOrDefault(id);
            if (s == null || s.SkillType != "attack") continue;
            power = Math.Max(power, s.Power * Math.Max(1, s.ComboHits));
        }
        return ExpectedHitDamage(attacker, target, power, 0);
    }

    /// <summary>该单位一次行动大约打出多少伤害（用于给击杀/眩晕/减攻定价）。</summary>
    private double ExpectedOutputPerTurn(BattleUnit unit, List<BattleUnit> allUnits)
    {
        double sum = 0;
        int count = 0;
        foreach (var f in allUnits)
        {
            if (f.Team == unit.Team || !f.IsAlive) continue;
            sum += PerActionDamage(unit, f);
            count++;
        }
        return count == 0 ? 0 : sum / count;
    }

    /// <summary>该单位一轮内可能挨到的伤害（所有敌人都打它，用作"是否会被打死"的判断）。</summary>
    private double ExpectedIncomingPerTurn(BattleUnit unit, List<BattleUnit> allUnits)
    {
        double sum = 0;
        foreach (var f in allUnits)
        {
            if (f.Team == unit.Team || !f.IsAlive) continue;
            sum += PerActionDamage(f, unit);
        }
        return sum;
    }

    /// <summary>治疗收益：超出缺失血量的部分不计价（溢疗没有价值），濒死目标加权。</summary>
    private double ExpectedHealValue(BattleUnit actor, List<BattleUnit> targets, SkillDef skill, List<BattleUnit> allUnits)
    {
        double heal = actor.EffectiveAttack * skill.Power;
        double value = 0;
        foreach (var t in targets)
        {
            double effective = Math.Min(heal, t.MaxHp - t.Hp);
            if (effective > 0)
            {
                bool urgent = t.Hp <= ExpectedIncomingPerTurn(t, allUnits);
                value += effective * (urgent ? UrgentHealWeight : HealValueWeight);
            }
            if (skill.Cleanse > 0)
                value += CleanseValue(t, skill.Cleanse, allUnits);
        }
        return value;
    }

    /// <summary>驱散收益 = 被驱散 debuff 剩余回合还会造成的损失。</summary>
    private double CleanseValue(BattleUnit target, int count, List<BattleUnit> allUnits)
    {
        double value = 0;
        foreach (var b in target.Buffs.Where(b => b.Def.IsDebuff).Take(count))
        {
            int turns = Math.Max(1, b.RemainingTurns);
            if (b.TickDamage > 0)
                value += Math.Min((double)b.TickDamage * b.Stacks * turns, target.Hp);
            if (b.Def.BlocksAction)
                value += ExpectedOutputPerTurn(target, allUnits) * turns;
            if (b.Def.Stat == "attack" && b.Def.ModType == "percent")
                value += Math.Abs(b.Def.Value) * b.Stacks * ExpectedOutputPerTurn(target, allUnits) * turns;
        }
        return value;
    }

    /// <summary>Buff/Debuff 收益：持续伤害按总伤害计，控制按"挡下几回合输出"计，属性增减按影响到的伤害量计。</summary>
    private double BuffValue(BattleUnit source, BattleUnit target, string buffId, List<BattleUnit> allUnits)
    {
        if (!_config.Buffs.TryGetValue(buffId, out var def)) return 0;

        // 增益上到敌人 / 减益上到队友都没有意义
        bool onEnemy = target.Team != source.Team;
        if (def.IsDebuff != onEnemy) return 0;

        // 已满层且还剩多个回合，再上一次是浪费行动
        var existing = target.Buffs.FirstOrDefault(b => b.Def.Id == buffId);
        if (existing != null && existing.Stacks >= def.MaxStacks && existing.RemainingTurns > 1) return 0;

        int turns = Math.Clamp(def.DurationTurns, 1, MaxValuedTurns);
        double perTurnOutput = ExpectedOutputPerTurn(target, allUnits);
        int attackersOnTarget = Math.Max(1, allUnits.Count(u => u.Team != target.Team && u.IsAlive));
        double value = 0;

        if (def.TickDamagePower > 0)
            value += Math.Min(source.EffectiveAttack * def.TickDamagePower * turns, target.Hp);

        if (def.BlocksAction)
            value += perTurnOutput * turns;

        switch (def.Stat)
        {
            case "attack":
                value += (def.ModType == "percent" ? Math.Abs(def.Value) * perTurnOutput : Math.Abs(def.Value)) * turns;
                break;

            case "defense":
                // 防御每变化 1 点，进出伤害就变化 0.6（见 DamageCalculator）
                double perHitShift = def.ModType == "percent"
                    ? target.EffectiveDefense * Math.Abs(def.Value) * 0.6
                    : Math.Abs(def.Value) * 0.6;
                value += perHitShift * attackersOnTarget * turns;
                break;

            case "critRate":
                value += Math.Abs(def.Value) * Math.Max(0, target.CritDamage - 1) * perTurnOutput * turns;
                break;

            case "speed":
                double pct = def.ModType == "percent"
                    ? Math.Abs(def.Value)
                    : Math.Abs(def.Value) / Math.Max(1, target.BaseSpeed);
                value += SpeedValueRatio * pct * perTurnOutput * turns;
                break;
        }

        return value;
    }

    /// <summary>召唤收益：按召唤物存活若干回合、每回合打一次普攻折算。</summary>
    private double ExpectedSummonValue(BattleUnit actor, SkillDef skill, List<BattleUnit> allUnits, List<BattleUnit> enemies)
    {
        if (skill.SummonId == null || !_config.Summons.TryGetValue(skill.SummonId, out var def)) return 0;
        if (allUnits.Count(u => u.Team == actor.Team && u.Kind == UnitKind.Summon && u.IsAlive) >= MaxSummonsPerTeam)
            return 0;

        var (_, atk, _, _) = GameFormulas.SummonStats(def, actor.Level);
        double perTurn = 0;
        foreach (var e in enemies)
            perTurn += Math.Max(atk - e.EffectiveDefense * 0.6, atk * 0.05);
        return perTurn / enemies.Count * SummonValuedTurns;
    }

    /// <summary>
    /// MP 单价：战斗中没有回蓝，整池 MP 定价成约一次普攻的收益，剩余越少单价越高（最多 2 倍）。
    /// 防止为了几个百分点的收益提升掏空蓝条、后半场只能平A。
    /// </summary>
    private static double MpUnitPrice(BattleUnit actor, double basicScore)
    {
        if (actor.MaxMp <= 0) return 0;
        double left = Math.Clamp((double)actor.Mp / actor.MaxMp, 0, 1);
        return basicScore / actor.MaxMp * (2.0 - left);
    }
}
