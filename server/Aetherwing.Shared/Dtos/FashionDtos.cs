namespace Aetherwing.Shared.Dtos;

/// <summary>时装条目（列表接口自包含，客户端无需读 fashions.json）。</summary>
public class FashionEntryDto
{
    public string FashionId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string AppearanceId { get; set; } = "";
    /// <summary>品质 1-3</summary>
    public int Quality { get; set; }
    public double AttackPct { get; set; }
    public double DefensePct { get; set; }
    public double HpPct { get; set; }
    public double SpeedPct { get; set; }
    public bool Owned { get; set; }
    public bool Equipped { get; set; }
}

public class FashionListDto
{
    public List<FashionEntryDto> Fashions { get; set; } = new();
    public string? EquippedFashionId { get; set; }
}

public class FashionEquipRequest
{
    public int CharacterId { get; set; }
    public string FashionId { get; set; } = "";
}

public class FashionUnequipRequest
{
    public int CharacterId { get; set; }
}

/// <summary>穿戴/卸下后的即时反馈：新属性 + 当前显示外观。</summary>
public class FashionActionResultDto
{
    public string? EquippedFashionId { get; set; }
    public string AppearanceId { get; set; } = "";
    public StatsDto Stats { get; set; } = new();
}
