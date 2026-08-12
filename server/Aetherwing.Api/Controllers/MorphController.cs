using Aetherwing.Api.Services;
using Aetherwing.Core.Config;
using Aetherwing.Data;
using Aetherwing.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Api.Controllers;

[Authorize]
[Route("api/morph")]
public class MorphController : BaseApiController
{
    private readonly AetherwingDbContext _db;
    private readonly ConfigDatabase _config;
    private readonly CharacterLogic _characterLogic;

    public MorphController(AetherwingDbContext db, ConfigDatabase config, CharacterLogic characterLogic)
    {
        _db = db;
        _config = config;
        _characterLogic = characterLogic;
    }

    /// <summary>当前变身状态 + 背包里持有变身卡可用的形态。</summary>
    [HttpGet("list")]
    public async Task<ApiResponse<MorphStateDto>> List([FromQuery] int characterId)
    {
        var character = await LoadOwnedCharacterAsync(_db, characterId);
        if (character == null)
            return ApiResponse<MorphStateDto>.Fail(ErrorCodes.NotFound, "角色不存在");

        _characterLogic.CheckMorphValid(character);
        await _db.SaveChangesAsync();

        var cardItemIds = _config.Items.Values
            .Where(i => i.ItemType == "morph_card")
            .Select(i => i.Id)
            .ToList();
        var ownedCards = await _db.InventoryItems
            .Where(i => i.CharacterId == characterId && cardItemIds.Contains(i.ItemDefId))
            .Select(i => i.ItemDefId)
            .Distinct()
            .ToListAsync();

        int secondsLeft = 0;
        if (character.ActiveMorphId != null && character.MorphExpiresAt.HasValue)
            secondsLeft = Math.Max(0, (int)(character.MorphExpiresAt.Value - DateTime.UtcNow).TotalSeconds);

        return ApiResponse<MorphStateDto>.Ok(new MorphStateDto
        {
            ActiveMorphId = character.ActiveMorphId,
            SecondsLeft = secondsLeft,
            UnlockedMorphIds = ownedCards
                .Select(c => _config.Items[c].Effect.MorphId!)
                .Where(m => m != null)
                .Distinct()
                .ToList()
        });
    }

    /// <summary>解除变身。变身的施加通过使用变身卡（inventory/use）完成。</summary>
    [HttpPost("revert")]
    public async Task<ApiResponse<bool>> Revert(ApplyMorphRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<bool>.Fail(ErrorCodes.NotFound, "角色不存在");
        if (character.ActiveMorphId == null)
            return ApiResponse<bool>.Fail(ErrorCodes.MorphNotActive, "当前没有变身");

        character.ActiveMorphId = null;
        character.MorphExpiresAt = null;
        await _db.SaveChangesAsync();
        return ApiResponse<bool>.Ok(true);
    }
}
