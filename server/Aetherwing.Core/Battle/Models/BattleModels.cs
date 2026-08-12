namespace Aetherwing.Core.Battle.Models;

public enum UnitKind { Character, Pet, Monster, Summon }

public enum BattleEventType
{
    Damage,      // Value=伤害量
    Heal,        // Value=治疗量
    MpCost,      // Value=消耗MP
    Crit,        // 伴随Damage，标记暴击
    Combo,       // Value=连击段序号(1开始)
    BuffApply,   // Param=buffId
    BuffExpire,  // Param=buffId
    BuffTick,    // Value=持续伤害量, Param=buffId
    Cleanse,     // Param=被驱散的buffId
    Summon,      // Param=summonId, TargetId=新单位Id
    MorphTrigger,// Param=morphId
    MorphExpire, // Param=morphId
    Stunned,     // 单位因控制跳过行动
    Idle,        // 宠物忠诚过低发呆
    Death,       // TargetId=死亡单位
    ItemUse,     // Param=itemId, TargetId=使用者（随后跟 Heal / 负值 MpCost 表达实际效果）
    Flee         // Value=1 逃脱成功 / 0 失败, TargetId=下令的单位
}

public class BattleEvent
{
    public BattleEventType Type { get; set; }
    public string TargetId { get; set; } = "";
    public int Value { get; set; }
    public string? Param { get; set; }
}

public class BattleAction
{
    public int Turn { get; set; }
    public string ActorId { get; set; } = "";
    /// <summary>null = 普通攻击</summary>
    public string? SkillId { get; set; }
    public List<BattleEvent> Events { get; set; } = new();
}

public class UnitSnapshot
{
    public string UnitId { get; set; } = "";
    public string Name { get; set; } = "";
    public UnitKind Kind { get; set; }
    public int Team { get; set; }
    public int Hp { get; set; }
    public int MaxHp { get; set; }
    public int Mp { get; set; }
    public int MaxMp { get; set; }
    public int Speed { get; set; }
    public string AppearanceId { get; set; } = "";
    /// <summary>五行属性字符串（metal|wood|water|fire|earth|none）。老战报缺省为空。</summary>
    public string Element { get; set; } = "";
    /// <summary>三型/宝宝（normal|elite|variant|baby）。老战报缺省为空。</summary>
    public string Rank { get; set; } = "";
    /// <summary>单位等级。老战报缺省 0。</summary>
    public int Level { get; set; }
}

public class BattleReport
{
    public string BattleId { get; set; } = Guid.NewGuid().ToString("N");
    public int Seed { get; set; }
    public List<UnitSnapshot> InitialUnits { get; set; } = new();
    public List<BattleAction> Actions { get; set; } = new();
    /// <summary>1=我方(Team0)胜, 0=负</summary>
    public int Result { get; set; }
    public int Turns { get; set; }
    /// <summary>玩家主动逃离战场（Result 恒为 0，但不按战败处理：无奖励也无惩罚）。老战报缺省 false。</summary>
    public bool Fled { get; set; }
}
