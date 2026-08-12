using Aetherwing.Core.Battle.Models;
using Aetherwing.Core.Config.Defs;

namespace Aetherwing.Core.Battle;

/// <summary>战斗内单位运行时状态。角色/宠物/怪物/召唤物统一抽象。</summary>
public class BattleUnit
{
    public string UnitId { get; init; } = "";
    public string Name { get; init; } = "";
    public UnitKind Kind { get; init; }
    public int Team { get; init; }
    public string AppearanceId { get; set; } = "";

    /// <summary>五行属性（克制±20%，None 恒中性）。</summary>
    public Element Element { get; set; } = Element.None;
    /// <summary>三型/宝宝，仅影响表现与奖励，数值在组队时已折算。</summary>
    public UnitRank Rank { get; set; } = UnitRank.Normal;
    /// <summary>单位等级（怪物=暗雷 roll 出的等级，角色/宠物=自身等级）。</summary>
    public int Level { get; set; } = 1;

    public int Hp { get; set; }
    public int MaxHp { get; set; }
    public int Mp { get; set; }
    public int MaxMp { get; set; }
    public int BaseAttack { get; set; }
    public int BaseDefense { get; set; }
    public int BaseSpeed { get; set; }
    public double BaseCritRate { get; set; }
    public double CritDamage { get; set; } = 1.5;

    public List<string> SkillIds { get; set; } = new();
    public List<BuffInstance> Buffs { get; } = new();
    public Dictionary<string, int> Cooldowns { get; } = new();

    /// <summary>宠物忠诚度，<30 时有概率发呆。非宠物为 100。</summary>
    public int Loyalty { get; set; } = 100;

    /// <summary>交互模式下由玩家下指令的单位。一次性 Simulate() 不受此标记影响（全员 AI）。</summary>
    public bool IsPlayerControlled { get; set; }

    /// <summary>战斗内变身剩余回合，0=未变身。</summary>
    public int MorphTurnsLeft { get; set; }
    public string? ActiveMorphId { get; set; }

    public bool IsAlive => Hp > 0;

    public int EffectiveAttack => EffectiveStat("attack", BaseAttack);
    public int EffectiveDefense => EffectiveStat("defense", BaseDefense);
    public int EffectiveSpeed => EffectiveStat("speed", BaseSpeed);

    public double EffectiveCritRate
    {
        get
        {
            var v = BaseCritRate;
            foreach (var b in Buffs)
                if (b.Def.Stat == "critRate")
                    v += b.Def.Value * b.Stacks;
            return Math.Clamp(v, 0, 1);
        }
    }

    private int EffectiveStat(string stat, int baseValue)
    {
        double pct = 0, flat = 0;
        foreach (var b in Buffs)
        {
            if (b.Def.Stat != stat) continue;
            if (b.Def.ModType == "percent") pct += b.Def.Value * b.Stacks;
            else flat += b.Def.Value * b.Stacks;
        }
        return Math.Max(1, (int)Math.Round(baseValue * (1 + pct) + flat));
    }

    public bool IsActionBlocked => Buffs.Any(b => b.Def.BlocksAction);

    public bool CanUseSkill(SkillDef skill) =>
        Mp >= skill.MpCost && Cooldowns.GetValueOrDefault(skill.Id) <= 0;

    public UnitSnapshot ToSnapshot() => new()
    {
        UnitId = UnitId, Name = Name, Kind = Kind, Team = Team,
        Hp = Hp, MaxHp = MaxHp, Mp = Mp, MaxMp = MaxMp,
        Speed = BaseSpeed, AppearanceId = AppearanceId,
        Element = ElementSystem.ToConfigString(Element),
        Rank = Rank.ToString().ToLowerInvariant(),
        Level = Level
    };
}

public class BuffInstance
{
    public required BuffDef Def { get; init; }
    public int RemainingTurns { get; set; }
    public int Stacks { get; set; } = 1;
    /// <summary>施加时按来源攻击力快照的每回合伤害（单层）。</summary>
    public int TickDamage { get; set; }
    public string SourceUnitId { get; init; } = "";
}
