using Aetherwing.Core.Config;
using Aetherwing.Data;
using Aetherwing.Data.Entities;
using Aetherwing.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Api.Services;

/// <summary>
/// 时装系统：解锁（时装礼盒道具）/ 穿戴 / 卸下。
/// 拥有记录在 FashionRecord，穿戴状态在 Character.EquippedFashionId；
/// 属性加成由 CharacterLogic.RecalculateStats 统一乘算。
/// </summary>
public class FashionService
{
    private readonly ConfigDatabase _config;
    private readonly CharacterLogic _characterLogic;

    public FashionService(ConfigDatabase config, CharacterLogic characterLogic)
    {
        _config = config;
        _characterLogic = characterLogic;
    }

    /// <summary>全部时装 + 本角色拥有/穿戴状态（自包含，客户端无需配置表）。</summary>
    public async Task<FashionListDto> GetListAsync(AetherwingDbContext db, Character character)
    {
        var owned = await db.FashionRecords
            .Where(f => f.CharacterId == character.Id)
            .Select(f => f.FashionDefId)
            .ToListAsync();
        var ownedSet = owned.ToHashSet();

        return new FashionListDto
        {
            EquippedFashionId = character.EquippedFashionId,
            Fashions = _config.Fashions.Values
                .OrderByDescending(f => f.Quality).ThenBy(f => f.Id)
                .Select(f => new FashionEntryDto
                {
                    FashionId = f.Id,
                    Name = f.Name,
                    Description = f.Description,
                    AppearanceId = f.AppearanceId,
                    Quality = f.Quality,
                    AttackPct = f.Bonus.AttackPct,
                    DefensePct = f.Bonus.DefensePct,
                    HpPct = f.Bonus.HpPct,
                    SpeedPct = f.Bonus.SpeedPct,
                    Owned = ownedSet.Contains(f.Id),
                    Equipped = character.EquippedFashionId == f.Id
                }).ToList()
        };
    }

    /// <summary>解锁时装（只加跟踪实体，由调用方 SaveChanges）。已拥有返回 false。</summary>
    public async Task<bool> UnlockAsync(AetherwingDbContext db, int characterId, string fashionId)
    {
        bool exists = await db.FashionRecords.AnyAsync(
            f => f.CharacterId == characterId && f.FashionDefId == fashionId);
        if (exists) return false;

        db.FashionRecords.Add(new FashionRecord
        {
            CharacterId = characterId,
            FashionDefId = fashionId,
            ObtainedAt = DateTime.UtcNow
        });
        return true;
    }

    public async Task<(int Code, string Msg, FashionActionResultDto? Data)> EquipAsync(
        AetherwingDbContext db, Character character, string fashionId)
    {
        if (!_config.Fashions.ContainsKey(fashionId))
            return (ErrorCodes.NotFound, "时装不存在", null);

        bool owned = await db.FashionRecords.AnyAsync(
            f => f.CharacterId == character.Id && f.FashionDefId == fashionId);
        if (!owned)
            return (ErrorCodes.FashionNotOwned, "尚未拥有该时装", null);

        character.EquippedFashionId = fashionId;
        return (0, "ok", await RecalcAndSaveAsync(db, character));
    }

    public async Task<(int Code, string Msg, FashionActionResultDto? Data)> UnequipAsync(
        AetherwingDbContext db, Character character)
    {
        if (character.EquippedFashionId == null)
            return (ErrorCodes.InvalidRequest, "当前没有穿戴时装", null);

        character.EquippedFashionId = null;
        return (0, "ok", await RecalcAndSaveAsync(db, character));
    }

    private async Task<FashionActionResultDto> RecalcAndSaveAsync(AetherwingDbContext db, Character character)
    {
        var stats = await db.CharacterStats.SingleAsync(s => s.CharacterId == character.Id);
        _characterLogic.RecalculateStats(character, stats);
        await db.SaveChangesAsync();
        return new FashionActionResultDto
        {
            EquippedFashionId = character.EquippedFashionId,
            AppearanceId = _characterLogic.ResolveAppearance(character),
            Stats = CharacterLogic.ToStatsDto(stats)
        };
    }
}
