using Aetherwing.Core.Config;
using Aetherwing.Data;
using Aetherwing.Data.Entities;
using Aetherwing.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Api.Controllers;

[Authorize]
[Route("api/skill")]
public class SkillController : BaseApiController
{
    public const int MaxSkillLevel = 5;

    private readonly AetherwingDbContext _db;
    private readonly ConfigDatabase _config;

    public SkillController(AetherwingDbContext db, ConfigDatabase config)
    {
        _db = db;
        _config = config;
    }

    private static long LearnCost(int learnLevel) => learnLevel * 100L;
    private static long UpgradeCost(int currentLevel) => currentLevel * 200L;

    [HttpGet("mine")]
    public async Task<ApiResponse<List<SkillStateDto>>> Mine([FromQuery] int characterId)
    {
        var character = await LoadOwnedCharacterAsync(_db, characterId);
        if (character == null)
            return ApiResponse<List<SkillStateDto>>.Fail(ErrorCodes.NotFound, "角色不存在");

        var learned = await _db.CharacterSkills
            .Where(s => s.CharacterId == characterId)
            .ToDictionaryAsync(s => s.SkillDefId);

        var cls = _config.Classes[character.ClassId];
        var list = cls.Skills.Select(skillId =>
        {
            var def = _config.Skills[skillId];
            learned.TryGetValue(skillId, out var cs);
            return new SkillStateDto
            {
                SkillId = skillId,
                Learned = cs != null,
                SkillLevel = cs?.SkillLevel ?? 0,
                CanLearn = cs == null && character.Level >= def.LearnLevel
            };
        }).ToList();

        return ApiResponse<List<SkillStateDto>>.Ok(list);
    }

    [HttpPost("learn")]
    public async Task<ApiResponse<SkillStateDto>> Learn(LearnSkillRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<SkillStateDto>.Fail(ErrorCodes.NotFound, "角色不存在");
        if (!_config.Skills.TryGetValue(req.SkillId, out var def))
            return ApiResponse<SkillStateDto>.Fail(ErrorCodes.NotFound, "技能不存在");
        if (def.ClassId != character.ClassId)
            return ApiResponse<SkillStateDto>.Fail(ErrorCodes.InvalidRequest, "职业不符");
        if (character.Level < def.LearnLevel)
            return ApiResponse<SkillStateDto>.Fail(ErrorCodes.LevelTooLow, $"需要等级 {def.LearnLevel}");
        if (await _db.CharacterSkills.AnyAsync(s => s.CharacterId == character.Id && s.SkillDefId == req.SkillId))
            return ApiResponse<SkillStateDto>.Fail(ErrorCodes.SkillAlreadyLearned, "已学会该技能");

        long cost = LearnCost(def.LearnLevel);
        if (character.Gold < cost)
            return ApiResponse<SkillStateDto>.Fail(ErrorCodes.NotEnoughGold, $"需要 {cost} 金币");

        character.Gold -= cost;
        _db.CharacterSkills.Add(new CharacterSkill
        {
            CharacterId = character.Id,
            SkillDefId = req.SkillId,
            SkillLevel = 1
        });
        await _db.SaveChangesAsync();

        return ApiResponse<SkillStateDto>.Ok(new SkillStateDto
        {
            SkillId = req.SkillId, Learned = true, SkillLevel = 1, CanLearn = false
        });
    }

    [HttpPost("upgrade")]
    public async Task<ApiResponse<SkillStateDto>> Upgrade(LearnSkillRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<SkillStateDto>.Fail(ErrorCodes.NotFound, "角色不存在");

        var cs = await _db.CharacterSkills.SingleOrDefaultAsync(
            s => s.CharacterId == character.Id && s.SkillDefId == req.SkillId);
        if (cs == null)
            return ApiResponse<SkillStateDto>.Fail(ErrorCodes.NotFound, "尚未学会该技能");
        if (cs.SkillLevel >= MaxSkillLevel)
            return ApiResponse<SkillStateDto>.Fail(ErrorCodes.InvalidRequest, "技能已满级");

        long cost = UpgradeCost(cs.SkillLevel);
        if (character.Gold < cost)
            return ApiResponse<SkillStateDto>.Fail(ErrorCodes.NotEnoughGold, $"需要 {cost} 金币");

        character.Gold -= cost;
        cs.SkillLevel++;
        await _db.SaveChangesAsync();

        return ApiResponse<SkillStateDto>.Ok(new SkillStateDto
        {
            SkillId = req.SkillId, Learned = true, SkillLevel = cs.SkillLevel, CanLearn = false
        });
    }
}
