using Aetherwing.Api.Services;
using Aetherwing.Core.Config;
using Aetherwing.Data;
using Aetherwing.Data.Entities;
using Aetherwing.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Api.Controllers;

[Authorize]
[Route("api/character")]
public class CharacterController : BaseApiController
{
    private const int MaxCharactersPerUser = 3;

    private readonly AetherwingDbContext _db;
    private readonly ConfigDatabase _config;
    private readonly CharacterLogic _logic;

    public CharacterController(AetherwingDbContext db, ConfigDatabase config, CharacterLogic logic)
    {
        _db = db;
        _config = config;
        _logic = logic;
    }

    [HttpPost("create")]
    public async Task<ApiResponse<CharacterSummaryDto>> Create(CreateCharacterRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name) || req.Name.Length is < 2 or > 12)
            return ApiResponse<CharacterSummaryDto>.Fail(ErrorCodes.InvalidRequest, "角色名长度需在2~12之间");
        if (!_config.Classes.TryGetValue(req.ClassId, out var cls))
            return ApiResponse<CharacterSummaryDto>.Fail(ErrorCodes.InvalidRequest, "职业不存在");
        if (await _db.Characters.AnyAsync(c => c.Name == req.Name))
            return ApiResponse<CharacterSummaryDto>.Fail(ErrorCodes.NameTaken, "角色名已被占用");
        if (await _db.Characters.CountAsync(c => c.UserId == UserId) >= MaxCharactersPerUser)
            return ApiResponse<CharacterSummaryDto>.Fail(ErrorCodes.CharacterLimit, $"每个账号最多{MaxCharactersPerUser}个角色");

        var startMap = _config.Maps["map_starter"];
        var character = new Character
        {
            UserId = UserId,
            Name = req.Name,
            ClassId = req.ClassId,
            Level = 1,
            Gold = 100,
            CurrentMapId = startMap.Id,
            PosX = startMap.SpawnPoint.X, PosY = startMap.SpawnPoint.Y, PosZ = startMap.SpawnPoint.Z,
            CreatedAt = DateTime.UtcNow,
            Stats = new CharacterStats()
        };
        _db.Characters.Add(character);

        _logic.RecalculateStats(character, character.Stats, fullRestore: true);

        // 自动习得1级技能
        foreach (var skillId in cls.Skills.Where(s => _config.Skills[s].LearnLevel <= 1))
            character.Skills.Add(new CharacterSkill { SkillDefId = skillId });

        await _db.SaveChangesAsync();

        return ApiResponse<CharacterSummaryDto>.Ok(new CharacterSummaryDto
        {
            Id = character.Id, Name = character.Name,
            ClassId = character.ClassId, Level = character.Level,
            CurrentMapId = character.CurrentMapId
        });
    }

    [HttpGet("list")]
    public async Task<ApiResponse<List<CharacterSummaryDto>>> List()
    {
        var list = await _db.Characters
            .Where(c => c.UserId == UserId)
            .Select(c => new CharacterSummaryDto
            {
                Id = c.Id, Name = c.Name, ClassId = c.ClassId,
                Level = c.Level, CurrentMapId = c.CurrentMapId
            })
            .ToListAsync();
        return ApiResponse<List<CharacterSummaryDto>>.Ok(list);
    }

    [HttpPost("select")]
    public async Task<ApiResponse<CharacterDetailDto>> Select(SelectCharacterRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<CharacterDetailDto>.Fail(ErrorCodes.NotFound, "角色不存在");

        _logic.CheckMorphValid(character);
        await _db.SaveChangesAsync();

        var stats = await _db.CharacterStats.SingleAsync(s => s.CharacterId == character.Id);
        var skills = await _db.CharacterSkills
            .Where(s => s.CharacterId == character.Id)
            .Select(s => s.SkillDefId)
            .ToListAsync();

        return ApiResponse<CharacterDetailDto>.Ok(_logic.ToDetailDto(character, stats, skills));
    }

    [HttpPost("allocate-stats")]
    public async Task<ApiResponse<StatsDto>> AllocateStats(AllocateStatsRequest req)
    {
        if (req.Hp < 0 || req.Attack < 0 || req.Defense < 0 || req.Speed < 0)
            return ApiResponse<StatsDto>.Fail(ErrorCodes.InvalidRequest, "加点数不能为负");

        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<StatsDto>.Fail(ErrorCodes.NotFound, "角色不存在");

        var stats = await _db.CharacterStats.SingleAsync(s => s.CharacterId == character.Id);
        int total = req.Hp + req.Attack + req.Defense + req.Speed;
        if (total == 0 || total > stats.StatPoints)
            return ApiResponse<StatsDto>.Fail(ErrorCodes.NotEnoughStatPoints, "可用属性点不足");

        stats.AllocHp += req.Hp;
        stats.AllocAttack += req.Attack;
        stats.AllocDefense += req.Defense;
        stats.AllocSpeed += req.Speed;
        stats.StatPoints -= total;
        _logic.RecalculateStats(character, stats);
        await _db.SaveChangesAsync();

        return ApiResponse<StatsDto>.Ok(new StatsDto
        {
            Hp = stats.Hp, MaxHp = stats.MaxHp, Mp = stats.Mp, MaxMp = stats.MaxMp,
            Attack = stats.Attack, Defense = stats.Defense, Speed = stats.Speed,
            CritRate = stats.CritRate, CritDamage = stats.CritDamage,
            StatPoints = stats.StatPoints
        });
    }
}
