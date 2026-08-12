using Aetherwing.Api.Services;
using Aetherwing.Core.Config;
using Aetherwing.Data;
using Aetherwing.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Api.Controllers;

[Authorize]
[Route("api/inventory")]
public class InventoryController : BaseApiController
{
    private readonly AetherwingDbContext _db;
    private readonly ConfigDatabase _config;
    private readonly InventoryLogic _inventory;
    private readonly QuestLogic _quests;
    private readonly PetLogic _petLogic;
    private readonly CharacterLogic _characterLogic;
    private readonly FashionService _fashion;

    public InventoryController(AetherwingDbContext db, ConfigDatabase config,
        InventoryLogic inventory, QuestLogic quests, PetLogic petLogic, CharacterLogic characterLogic,
        FashionService fashion)
    {
        _db = db;
        _config = config;
        _inventory = inventory;
        _quests = quests;
        _petLogic = petLogic;
        _characterLogic = characterLogic;
        _fashion = fashion;
    }

    [HttpGet]
    public async Task<ApiResponse<List<InventoryItemDto>>> List([FromQuery] int characterId)
    {
        var character = await LoadOwnedCharacterAsync(_db, characterId);
        if (character == null)
            return ApiResponse<List<InventoryItemDto>>.Fail(ErrorCodes.NotFound, "角色不存在");

        var items = await _db.InventoryItems
            .Where(i => i.CharacterId == characterId)
            .OrderBy(i => i.SlotIndex)
            .Select(i => new InventoryItemDto
            {
                Id = i.Id, ItemDefId = i.ItemDefId,
                Quantity = i.Quantity, SlotIndex = i.SlotIndex
            })
            .ToListAsync();
        return ApiResponse<List<InventoryItemDto>>.Ok(items);
    }

    [HttpPost("use")]
    public async Task<ApiResponse<UseItemResult>> Use(UseItemRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<UseItemResult>.Fail(ErrorCodes.NotFound, "角色不存在");

        var slot = await _db.InventoryItems.SingleOrDefaultAsync(
            i => i.Id == req.InventoryItemId && i.CharacterId == character.Id);
        if (slot == null || slot.Quantity < 1)
            return ApiResponse<UseItemResult>.Fail(ErrorCodes.NotFound, "道具不存在");

        var def = _config.Items[slot.ItemDefId];
        var result = new UseItemResult();

        switch (def.ItemType)
        {
            case "consumable":
            {
                var stats = await _db.CharacterStats.SingleAsync(s => s.CharacterId == character.Id);
                if (def.Effect.Heal > 0)
                {
                    int healed = Math.Min(def.Effect.Heal, stats.MaxHp - stats.Hp);
                    stats.Hp += healed;
                    result.Effect = "heal";
                    result.Value = healed;
                }
                else if (def.Effect.Mana > 0)
                {
                    int restored = Math.Min(def.Effect.Mana, stats.MaxMp - stats.Mp);
                    stats.Mp += restored;
                    result.Effect = "mana";
                    result.Value = restored;
                }
                else if (def.Effect.TeleportMapId != null)
                {
                    var map = _config.Maps[def.Effect.TeleportMapId];
                    character.CurrentMapId = map.Id;
                    character.PosX = map.SpawnPoint.X;
                    character.PosY = map.SpawnPoint.Y;
                    character.PosZ = map.SpawnPoint.Z;
                    result.Effect = "teleport";
                    result.TeleportMapId = map.Id;
                }
                break;
            }
            case "morph_card":
            {
                var morph = _config.Morphs[def.Effect.MorphId!];
                character.ActiveMorphId = morph.Id;
                character.MorphExpiresAt = DateTime.UtcNow.AddSeconds(morph.WorldDurationSec);
                result.Effect = "morph";
                result.MorphId = morph.Id;
                break;
            }
            case "capture":
            {
                var candidates = _config.Pets.Values
                    .Where(p => p.CaptureMaps.Contains(character.CurrentMapId))
                    .ToList();
                if (candidates.Count == 0)
                    return ApiResponse<UseItemResult>.Fail(ErrorCodes.ItemNotUsable, "当前地图没有可缔约的飞灵");

                var rng = new Random();
                var picked = candidates[rng.Next(candidates.Count)];
                var pet = _petLogic.CreatePet(character.Id, picked.Id, rng);
                _db.Pets.Add(pet);
                await _db.SaveChangesAsync();
                character.ActivePetId ??= pet.Id;

                result.Effect = "capture";
                result.CapturedPet = _petLogic.ToDto(pet, character.ActivePetId);
                break;
            }
            case "fashion":
            {
                string fashionId = def.Effect.FashionId!;
                if (!await _fashion.UnlockAsync(_db, character.Id, fashionId))
                    return ApiResponse<UseItemResult>.Fail(ErrorCodes.FashionAlreadyOwned, "已拥有该时装");
                result.Effect = "fashion";
                result.FashionId = fashionId;
                break;
            }
            default:
                return ApiResponse<UseItemResult>.Fail(ErrorCodes.ItemNotUsable,
                    def.ItemType == "pet_food" ? "宠物食品请在宠物界面使用" : "该道具不能直接使用");
        }

        slot.Quantity--;
        if (slot.Quantity == 0) _db.InventoryItems.Remove(slot);

        await _quests.RefreshCollectQuestsAsync(_db, character.Id);
        await _db.SaveChangesAsync();
        return ApiResponse<UseItemResult>.Ok(result);
    }

    [HttpPost("discard")]
    public async Task<ApiResponse<bool>> Discard(DiscardItemRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<bool>.Fail(ErrorCodes.NotFound, "角色不存在");

        var slot = await _db.InventoryItems.SingleOrDefaultAsync(
            i => i.Id == req.InventoryItemId && i.CharacterId == character.Id);
        if (slot == null)
            return ApiResponse<bool>.Fail(ErrorCodes.NotFound, "道具不存在");

        slot.Quantity -= Math.Clamp(req.Quantity, 1, slot.Quantity);
        if (slot.Quantity <= 0) _db.InventoryItems.Remove(slot);

        await _quests.RefreshCollectQuestsAsync(_db, character.Id);
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }
}
