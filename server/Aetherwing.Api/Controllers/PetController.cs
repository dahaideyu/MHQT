using Aetherwing.Api.Services;
using Aetherwing.Core.Config;
using Aetherwing.Data;
using Aetherwing.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Api.Controllers;

[Authorize]
[Route("api/pet")]
public class PetController : BaseApiController
{
    private readonly AetherwingDbContext _db;
    private readonly ConfigDatabase _config;
    private readonly PetLogic _petLogic;

    public PetController(AetherwingDbContext db, ConfigDatabase config, PetLogic petLogic)
    {
        _db = db;
        _config = config;
        _petLogic = petLogic;
    }

    [HttpGet("list")]
    public async Task<ApiResponse<List<PetDto>>> List([FromQuery] int characterId)
    {
        var character = await LoadOwnedCharacterAsync(_db, characterId);
        if (character == null)
            return ApiResponse<List<PetDto>>.Fail(ErrorCodes.NotFound, "角色不存在");

        var pets = await _db.Pets.Where(p => p.CharacterId == characterId).ToListAsync();
        return ApiResponse<List<PetDto>>.Ok(
            pets.Select(p => _petLogic.ToDto(p, character.ActivePetId)).ToList());
    }

    [HttpPost("set-active")]
    public async Task<ApiResponse<bool>> SetActive(SetActivePetRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<bool>.Fail(ErrorCodes.NotFound, "角色不存在");

        if (req.PetId.HasValue)
        {
            bool owns = await _db.Pets.AnyAsync(p => p.Id == req.PetId.Value && p.CharacterId == character.Id);
            if (!owns)
                return ApiResponse<bool>.Fail(ErrorCodes.PetNotFound, "宠物不存在");
        }
        character.ActivePetId = req.PetId;
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    [HttpPost("rename")]
    public async Task<ApiResponse<bool>> Rename(RenamePetRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Nickname) || req.Nickname.Length is < 1 or > 12)
            return ApiResponse<bool>.Fail(ErrorCodes.InvalidRequest, "昵称长度需在1~12之间");

        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<bool>.Fail(ErrorCodes.NotFound, "角色不存在");

        var pet = await _db.Pets.SingleOrDefaultAsync(
            p => p.Id == req.PetId && p.CharacterId == character.Id);
        if (pet == null)
            return ApiResponse<bool>.Fail(ErrorCodes.PetNotFound, "宠物不存在");

        pet.Nickname = req.Nickname.Trim();
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }

    [HttpPost("feed")]
    public async Task<ApiResponse<PetDto>> Feed(FeedPetRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<PetDto>.Fail(ErrorCodes.NotFound, "角色不存在");

        var pet = await _db.Pets.SingleOrDefaultAsync(
            p => p.Id == req.PetId && p.CharacterId == character.Id);
        if (pet == null)
            return ApiResponse<PetDto>.Fail(ErrorCodes.PetNotFound, "宠物不存在");

        var slot = await _db.InventoryItems.SingleOrDefaultAsync(
            i => i.Id == req.InventoryItemId && i.CharacterId == character.Id);
        if (slot == null || slot.Quantity < 1)
            return ApiResponse<PetDto>.Fail(ErrorCodes.NotFound, "道具不存在");

        var def = _config.Items[slot.ItemDefId];
        if (def.ItemType != "pet_food")
            return ApiResponse<PetDto>.Fail(ErrorCodes.ItemNotUsable, "该道具不能喂给宠物");

        if (def.Effect.PetExp > 0) _petLogic.GainExp(pet, def.Effect.PetExp);
        if (def.Effect.Loyalty > 0) pet.Loyalty = Math.Min(100, pet.Loyalty + def.Effect.Loyalty);
        if (def.Effect.GrowthRate > 0) pet.GrowthRate = Math.Round(pet.GrowthRate + def.Effect.GrowthRate, 3);

        slot.Quantity--;
        if (slot.Quantity == 0) _db.InventoryItems.Remove(slot);

        await _db.SaveChangesAsync();
        return ApiResponse<PetDto>.Ok(_petLogic.ToDto(pet, character.ActivePetId));
    }

    [HttpPost("evolve")]
    public async Task<ApiResponse<PetDto>> Evolve(EvolvePetRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<PetDto>.Fail(ErrorCodes.NotFound, "角色不存在");

        var pet = await _db.Pets.SingleOrDefaultAsync(
            p => p.Id == req.PetId && p.CharacterId == character.Id);
        if (pet == null)
            return ApiResponse<PetDto>.Fail(ErrorCodes.PetNotFound, "宠物不存在");

        var (ok, msg) = _petLogic.Evolve(pet);
        if (!ok)
            return ApiResponse<PetDto>.Fail(ErrorCodes.PetNotEvolvable, msg);

        await _db.SaveChangesAsync();
        return ApiResponse<PetDto>.Ok(_petLogic.ToDto(pet, character.ActivePetId));
    }
}
