namespace Aetherwing.Shared.Dtos;

public class InventoryItemDto
{
    public int Id { get; set; }
    public string ItemDefId { get; set; } = "";
    public int Quantity { get; set; }
    public int SlotIndex { get; set; }
}

public class UseItemRequest
{
    public int CharacterId { get; set; }
    public int InventoryItemId { get; set; }
}

public class UseItemResult
{
    public string Effect { get; set; } = "";       // heal|mana|morph|capture|teleport|pet_food|fashion
    public int Value { get; set; }
    public string? MorphId { get; set; }
    public PetDto? CapturedPet { get; set; }
    public string? TeleportMapId { get; set; }
    public string? FashionId { get; set; }
}

public class DiscardItemRequest
{
    public int CharacterId { get; set; }
    public int InventoryItemId { get; set; }
    public int Quantity { get; set; }
}

public class QuestStateDto
{
    public string QuestId { get; set; } = "";
    public int Status { get; set; }    // 0未接 1进行中 2可提交 3已完成
    public int Progress { get; set; }
    public int Required { get; set; }
}

public class AcceptQuestRequest
{
    public int CharacterId { get; set; }
    public string QuestId { get; set; } = "";
}

public class TurnInQuestRequest
{
    public int CharacterId { get; set; }
    public string QuestId { get; set; } = "";
}

public class TurnInQuestResult
{
    public long Exp { get; set; }
    public long Gold { get; set; }
    public List<RewardItemDto> Items { get; set; } = new();
    public List<string> GrantedPetDefIds { get; set; } = new();
    public bool LeveledUp { get; set; }
    public int NewLevel { get; set; }
}

public class MoveRequest
{
    public int CharacterId { get; set; }
    public string MapId { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
}

public class LearnSkillRequest
{
    public int CharacterId { get; set; }
    public string SkillId { get; set; } = "";
}

public class SkillStateDto
{
    public string SkillId { get; set; } = "";
    public int SkillLevel { get; set; }
    public bool Learned { get; set; }
    public bool CanLearn { get; set; }
}

public class ApplyMorphRequest
{
    public int CharacterId { get; set; }
    public string MorphId { get; set; } = "";
}

public class MorphStateDto
{
    public string? ActiveMorphId { get; set; }
    public int SecondsLeft { get; set; }
    public List<string> UnlockedMorphIds { get; set; } = new();
}
