namespace Aetherwing.Shared.Dtos;

public class CreateCharacterRequest
{
    public string Name { get; set; } = "";
    public string ClassId { get; set; } = "";
}

public class CharacterSummaryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string ClassId { get; set; } = "";
    public int Level { get; set; }
    public string CurrentMapId { get; set; } = "";
}

public class StatsDto
{
    public int Hp { get; set; }
    public int MaxHp { get; set; }
    public int Mp { get; set; }
    public int MaxMp { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int Speed { get; set; }
    public double CritRate { get; set; }
    public double CritDamage { get; set; }
    public int StatPoints { get; set; }
}

public class CharacterDetailDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string ClassId { get; set; } = "";
    public int Level { get; set; }
    public long Exp { get; set; }
    public long ExpToNext { get; set; }
    public long Gold { get; set; }
    public string CurrentMapId { get; set; } = "";
    public double PosX { get; set; }
    public double PosY { get; set; }
    public double PosZ { get; set; }
    public StatsDto Stats { get; set; } = new();
    public List<string> SkillIds { get; set; } = new();
    public int? ActivePetId { get; set; }
    public string? ActiveMorphId { get; set; }
    public int MorphSecondsLeft { get; set; }
    public string? EquippedFashionId { get; set; }
    /// <summary>服务端解析后的当前显示外观：有效变身 > 时装 > 职业。</summary>
    public string AppearanceId { get; set; } = "";
}

public class AllocateStatsRequest
{
    public int CharacterId { get; set; }
    public int Hp { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int Speed { get; set; }
}

public class SelectCharacterRequest
{
    public int CharacterId { get; set; }
}
