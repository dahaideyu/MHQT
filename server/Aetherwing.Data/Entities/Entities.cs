using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Aetherwing.Data.Entities;

public class User
{
    public int Id { get; set; }
    [MaxLength(32)] public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }

    public List<Character> Characters { get; set; } = new();
}

public class Character
{
    public int Id { get; set; }
    public int UserId { get; set; }
    [MaxLength(16)] public string Name { get; set; } = "";
    [MaxLength(32)] public string ClassId { get; set; } = "";
    public int Level { get; set; } = 1;
    public long Exp { get; set; }
    public long Gold { get; set; }
    [MaxLength(64)] public string CurrentMapId { get; set; } = "map_starter";
    public double PosX { get; set; }
    public double PosY { get; set; }
    public double PosZ { get; set; }
    public int? ActivePetId { get; set; }
    [MaxLength(64)] public string? ActiveMorphId { get; set; }
    /// <summary>地图变身过期时间（UTC），请求时惰性检查。</summary>
    public DateTime? MorphExpiresAt { get; set; }
    /// <summary>当前穿戴的时装定义ID（拥有记录见 FashionRecord）。</summary>
    [MaxLength(64)] public string? EquippedFashionId { get; set; }
    public DateTime CreatedAt { get; set; }

    public User User { get; set; } = null!;
    public CharacterStats Stats { get; set; } = null!;
    public List<Pet> Pets { get; set; } = new();
    public List<CharacterSkill> Skills { get; set; } = new();
    public List<InventoryItem> Inventory { get; set; } = new();
    public List<CharacterQuest> Quests { get; set; } = new();
}

public class CharacterStats
{
    [Key] public int CharacterId { get; set; }
    public int Hp { get; set; }
    public int MaxHp { get; set; }
    public int Mp { get; set; }
    public int MaxMp { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int Speed { get; set; }
    public double CritRate { get; set; } = 0.05;
    public double CritDamage { get; set; } = 1.5;
    public int StatPoints { get; set; }
    // 已分配的加点（用于升级重算总属性）
    public int AllocHp { get; set; }
    public int AllocAttack { get; set; }
    public int AllocDefense { get; set; }
    public int AllocSpeed { get; set; }

    public Character Character { get; set; } = null!;
}

public class Pet
{
    public int Id { get; set; }
    public int CharacterId { get; set; }
    [MaxLength(64)] public string PetDefId { get; set; } = "";
    [MaxLength(16)] public string Nickname { get; set; } = "";
    public int Level { get; set; } = 1;
    public long Exp { get; set; }
    public double AptitudeHp { get; set; }
    public double AptitudeAttack { get; set; }
    public double AptitudeDefense { get; set; }
    public double AptitudeSpeed { get; set; }
    public double GrowthRate { get; set; }
    public int Loyalty { get; set; } = 100;
    public bool IsFlying { get; set; }
    /// <summary>已习得技能ID，JSON数组字符串。</summary>
    public string SkillsJson { get; set; } = "[]";
    public DateTime CreatedAt { get; set; }

    public Character Character { get; set; } = null!;
}

public class CharacterSkill
{
    public int Id { get; set; }
    public int CharacterId { get; set; }
    [MaxLength(64)] public string SkillDefId { get; set; } = "";
    public int SkillLevel { get; set; } = 1;

    public Character Character { get; set; } = null!;
}

public class InventoryItem
{
    public int Id { get; set; }
    public int CharacterId { get; set; }
    [MaxLength(64)] public string ItemDefId { get; set; } = "";
    public int Quantity { get; set; }
    public int SlotIndex { get; set; }

    public Character Character { get; set; } = null!;
}

public class CharacterQuest
{
    public int Id { get; set; }
    public int CharacterId { get; set; }
    [MaxLength(64)] public string QuestDefId { get; set; } = "";
    /// <summary>1进行中 2可提交 3已完成</summary>
    public int Status { get; set; }
    public int Progress { get; set; }
    public DateTime AcceptedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public Character Character { get; set; } = null!;
}

/// <summary>星穹秘境关卡进度：历史最佳星级 + 通关次数 + 每日次数（跨日惰性重置）。</summary>
public class DungeonRecord
{
    public int Id { get; set; }
    public int CharacterId { get; set; }
    [MaxLength(64)] public string StageDefId { get; set; } = "";
    /// <summary>历史最佳星级 0-3；大于0即已通关。</summary>
    public int Stars { get; set; }
    public int ClearCount { get; set; }
    /// <summary>当日已用次数（挑战+扫荡合计）。</summary>
    public int DailyCount { get; set; }
    /// <summary>DailyCount 对应的 UTC 日期，跨日视为 0。</summary>
    public DateTime? DailyDate { get; set; }

    public Character Character { get; set; } = null!;
}

/// <summary>时装拥有记录（穿戴状态在 Character.EquippedFashionId）。</summary>
public class FashionRecord
{
    public int Id { get; set; }
    public int CharacterId { get; set; }
    [MaxLength(64)] public string FashionDefId { get; set; } = "";
    public DateTime ObtainedAt { get; set; }

    public Character Character { get; set; } = null!;
}

/// <summary>暗雷战斗胜利后的宝宝捕捉资格（结算弹窗【捕捉/放弃】，一次性）。</summary>
public class PendingCapture
{
    public int Id { get; set; }
    public int CharacterId { get; set; }
    [MaxLength(64)] public string PetDefId { get; set; } = "";
    [MaxLength(64)] public string MonsterDefId { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    /// <summary>已处理时间（捕捉或放弃后写入，防重复领取）。</summary>
    public DateTime? ClaimedAt { get; set; }

    public Character Character { get; set; } = null!;
}

public class BattleLog
{
    public int Id { get; set; }
    public int CharacterId { get; set; }
    [MaxLength(64)] public string MapId { get; set; } = "";
    [MaxLength(64)] public string EnemyGroupId { get; set; } = "";
    /// <summary>1胜 0负</summary>
    public int Result { get; set; }
    public int Turns { get; set; }
    [Column(TypeName = "TEXT")] public string ReportJson { get; set; } = "";
    [Column(TypeName = "TEXT")] public string RewardJson { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
