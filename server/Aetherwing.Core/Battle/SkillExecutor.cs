using Aetherwing.Core.Battle.Models;
using Aetherwing.Core.Config;
using Aetherwing.Core.Config.Defs;
using Aetherwing.Core.Formulas;

namespace Aetherwing.Core.Battle;

/// <summary>技能效果管线：选目标 → 扣MP → 逐段结算 → 附加Buff/召唤/驱散。</summary>
public class SkillExecutor
{
    private readonly ConfigDatabase _config;
    private readonly Random _rng;
    private readonly List<BattleUnit> _allUnits;

    public SkillExecutor(ConfigDatabase config, Random rng, List<BattleUnit> allUnits)
    {
        _config = config;
        _rng = rng;
        _allUnits = allUnits;
    }

    /// <summary>普通攻击：1.0 威力单体。</summary>
    public List<BattleEvent> ExecuteBasicAttack(BattleUnit actor, BattleUnit target)
    {
        var events = new List<BattleEvent>();
        ApplyDamageHit(actor, target, 1.0, 0, comboIndex: 0, events);
        return events;
    }

    /// <summary>manualTarget=玩家手选目标（仅单体技生效，非法/缺省时回落默认选目标规则）。</summary>
    public List<BattleEvent> ExecuteSkill(BattleUnit actor, SkillDef skill, BattleUnit? manualTarget = null)
    {
        var events = new List<BattleEvent>();

        if (skill.MpCost > 0)
        {
            actor.Mp = Math.Max(0, actor.Mp - skill.MpCost);
            events.Add(new BattleEvent { Type = BattleEventType.MpCost, TargetId = actor.UnitId, Value = skill.MpCost });
        }
        if (skill.Cooldown > 0)
            actor.Cooldowns[skill.Id] = skill.Cooldown + 1; // 本回合行动后会-1，净剩 Cooldown 回合

        var targets = SelectTargets(actor, skill, manualTarget);

        switch (skill.SkillType)
        {
            case "attack":
                int hits = Math.Max(1, skill.ComboHits);
                for (int h = 0; h < hits; h++)
                {
                    foreach (var t in targets.Where(t => t.IsAlive))
                        ApplyDamageHit(actor, t, skill.Power, skill.CritBonus, hits > 1 ? h + 1 : 0, events);
                }
                // 附带Debuff（如破甲、寒霜）施加到仍存活的目标
                if (skill.BuffId != null)
                    foreach (var t in targets.Where(t => t.IsAlive))
                        ApplyBuff(actor, t, skill.BuffId, events);
                break;

            case "heal":
                foreach (var t in targets.Where(t => t.IsAlive))
                {
                    int heal = DamageCalculator.CalculateHeal(actor, skill.Power, _rng);
                    t.Hp = Math.Min(t.MaxHp, t.Hp + heal);
                    events.Add(new BattleEvent { Type = BattleEventType.Heal, TargetId = t.UnitId, Value = heal, Param = skill.Vfx });

                    for (int c = 0; c < skill.Cleanse; c++)
                    {
                        var debuff = t.Buffs.FirstOrDefault(b => b.Def.IsDebuff);
                        if (debuff == null) break;
                        t.Buffs.Remove(debuff);
                        events.Add(new BattleEvent { Type = BattleEventType.Cleanse, TargetId = t.UnitId, Param = debuff.Def.Id });
                    }
                }
                break;

            case "buff":
            case "debuff":
                if (skill.BuffId != null)
                    foreach (var t in targets.Where(t => t.IsAlive))
                        ApplyBuff(actor, t, skill.BuffId, events);
                break;

            case "summon":
                if (skill.SummonId != null)
                    SummonUnit(actor, skill.SummonId, events);
                break;
        }

        return events;
    }

    private void ApplyDamageHit(BattleUnit actor, BattleUnit target, double power, double critBonus, int comboIndex, List<BattleEvent> events)
    {
        var result = DamageCalculator.Calculate(actor, target, power, critBonus, _rng);
        target.Hp = Math.Max(0, target.Hp - result.Amount);

        if (comboIndex > 0)
            events.Add(new BattleEvent { Type = BattleEventType.Combo, TargetId = target.UnitId, Value = comboIndex });
        // 克制标记走 Damage 事件 Param（不加 BattleEventType 枚举值，老战报回放兼容）
        string? elemParam = result.Relation switch { 1 => "elem:strong", -1 => "elem:weak", _ => null };
        events.Add(new BattleEvent { Type = BattleEventType.Damage, TargetId = target.UnitId, Value = result.Amount, Param = elemParam });
        if (result.IsCrit)
            events.Add(new BattleEvent { Type = BattleEventType.Crit, TargetId = target.UnitId, Value = result.Amount });
        if (!target.IsAlive)
            events.Add(new BattleEvent { Type = BattleEventType.Death, TargetId = target.UnitId });
    }

    public void ApplyBuff(BattleUnit source, BattleUnit target, string buffId, List<BattleEvent> events)
    {
        var def = _config.Buffs[buffId];
        var existing = target.Buffs.FirstOrDefault(b => b.Def.Id == buffId);
        if (existing != null)
        {
            existing.RemainingTurns = def.DurationTurns;
            if (existing.Stacks < def.MaxStacks) existing.Stacks++;
        }
        else
        {
            target.Buffs.Add(new BuffInstance
            {
                Def = def,
                RemainingTurns = def.DurationTurns,
                TickDamage = def.TickDamagePower > 0
                    ? Math.Max(1, (int)Math.Round(source.EffectiveAttack * def.TickDamagePower))
                    : 0,
                SourceUnitId = source.UnitId
            });
        }
        events.Add(new BattleEvent { Type = BattleEventType.BuffApply, TargetId = target.UnitId, Param = buffId });
    }

    private void SummonUnit(BattleUnit actor, string summonId, List<BattleEvent> events)
    {
        const int maxSummonsPerTeam = 2;
        if (_allUnits.Count(u => u.Team == actor.Team && u.Kind == UnitKind.Summon && u.IsAlive) >= maxSummonsPerTeam)
            return;

        var def = _config.Summons[summonId];
        var (hp, atk, dfs, spd) = GameFormulas.SummonStats(def, actor.Level);
        var unit = new BattleUnit
        {
            UnitId = $"s_{actor.Team}_{_allUnits.Count}",
            Name = def.Name,
            Kind = UnitKind.Summon,
            Team = actor.Team,
            AppearanceId = def.AppearanceId,
            Hp = hp, MaxHp = hp,
            Mp = def.Mp, MaxMp = def.Mp,
            BaseAttack = atk, BaseDefense = dfs, BaseSpeed = spd,
            BaseCritRate = def.CritRate, CritDamage = def.CritDamage,
            SkillIds = new List<string>(def.Skills),
            Level = actor.Level
        };
        _allUnits.Add(unit);
        events.Add(new BattleEvent { Type = BattleEventType.Summon, TargetId = unit.UnitId, Param = summonId });
    }

    private List<BattleUnit> SelectTargets(BattleUnit actor, SkillDef skill, BattleUnit? manualTarget = null)
    {
        var enemies = _allUnits.Where(u => u.Team != actor.Team && u.IsAlive).ToList();
        var allies = _allUnits.Where(u => u.Team == actor.Team && u.IsAlive).ToList();

        return skill.TargetType switch
        {
            "enemy_single" => manualTarget is { IsAlive: true } et && et.Team != actor.Team
                ? new List<BattleUnit> { et }
                : PickOne(enemies, lowestHp: true),
            "enemy_all" => enemies,
            "ally_single" => manualTarget is { IsAlive: true } at && at.Team == actor.Team
                ? new List<BattleUnit> { at }
                : PickOne(allies, lowestHpRatio: true),
            "ally_all" => allies,
            "ally_pets" => allies.Where(u => u.Kind is UnitKind.Pet or UnitKind.Summon).ToList(),
            "self" => new List<BattleUnit> { actor },
            _ => new List<BattleUnit>()
        };
    }

    private List<BattleUnit> PickOne(List<BattleUnit> pool, bool lowestHp = false, bool lowestHpRatio = false)
    {
        if (pool.Count == 0) return new List<BattleUnit>();
        BattleUnit picked;
        if (lowestHpRatio) picked = pool.OrderBy(u => (double)u.Hp / u.MaxHp).First();
        else if (lowestHp) picked = pool.OrderBy(u => u.Hp).First();
        else picked = pool[_rng.Next(pool.Count)];
        return new List<BattleUnit> { picked };
    }
}
