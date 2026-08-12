namespace Aetherwing.Shared.Dtos;

public class PetDto
{
    public int Id { get; set; }
    public string PetDefId { get; set; } = "";
    public string Nickname { get; set; } = "";
    public int Level { get; set; }
    public long Exp { get; set; }
    public long ExpToNext { get; set; }
    public double AptitudeHp { get; set; }
    public double AptitudeAttack { get; set; }
    public double AptitudeDefense { get; set; }
    public double AptitudeSpeed { get; set; }
    public double GrowthRate { get; set; }
    public int Loyalty { get; set; }
    public bool IsFlying { get; set; }
    public bool IsActive { get; set; }
    public List<string> SkillIds { get; set; } = new();
    public StatsDto Stats { get; set; } = new();
    public string? EvolvesToId { get; set; }
    public int EvolveLevel { get; set; }
    public bool CanEvolve { get; set; }
}

public class SetActivePetRequest
{
    public int CharacterId { get; set; }
    public int? PetId { get; set; }
}

public class RenamePetRequest
{
    public int CharacterId { get; set; }
    public int PetId { get; set; }
    public string Nickname { get; set; } = "";
}

public class FeedPetRequest
{
    public int CharacterId { get; set; }
    public int PetId { get; set; }
    public int InventoryItemId { get; set; }
}

public class EvolvePetRequest
{
    public int CharacterId { get; set; }
    public int PetId { get; set; }
}
