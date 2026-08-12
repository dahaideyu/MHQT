using Aetherwing.Api.Services;
using Aetherwing.Core.Config;
using Aetherwing.Data;
using Aetherwing.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Api.Controllers;

[Authorize]
[Route("api/battle")]
public class BattleController : BaseApiController
{
    private readonly AetherwingDbContext _db;
    private readonly ConfigDatabase _config;
    private readonly BattleService _battle;
    private readonly PetLogic _petLogic;
    private readonly EncounterService _encounter;

    public BattleController(AetherwingDbContext db, ConfigDatabase config, BattleService battle,
        PetLogic petLogic, EncounterService encounter)
    {
        _db = db;
        _config = config;
        _battle = battle;
        _petLogic = petLogic;
        _encounter = encounter;
    }

    [HttpPost("start")]
    public async Task<ApiResponse<BattleResultDto>> Start(StartBattleRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<BattleResultDto>.Fail(ErrorCodes.NotFound, "角色不存在");
        if (!_config.MonsterGroups.TryGetValue(req.EnemyGroupId, out var group))
            return ApiResponse<BattleResultDto>.Fail(ErrorCodes.NotFound, "怪物组不存在");
        if (group.MapId != character.CurrentMapId)
            return ApiResponse<BattleResultDto>.Fail(ErrorCodes.InvalidRequest, "该怪物组不在当前地图");

        var result = await _battle.StartBattleAsync(_db, character, req.EnemyGroupId);
        return ApiResponse<BattleResultDto>.Ok(result);
    }

    /// <summary>交互式明雷战斗：创建会话，返回初始单位 + 首段战报 + 待输入描述。</summary>
    [HttpPost("start-session")]
    public async Task<ApiResponse<BattleSessionDto>> StartSession(StartBattleRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<BattleSessionDto>.Fail(ErrorCodes.NotFound, "角色不存在");
        if (!_config.MonsterGroups.TryGetValue(req.EnemyGroupId, out var group))
            return ApiResponse<BattleSessionDto>.Fail(ErrorCodes.NotFound, "怪物组不存在");
        if (group.MapId != character.CurrentMapId)
            return ApiResponse<BattleSessionDto>.Fail(ErrorCodes.InvalidRequest, "该怪物组不在当前地图");

        var result = await _battle.StartBattleInteractiveAsync(_db, character, req.EnemyGroupId);
        return ApiResponse<BattleSessionDto>.Ok(result);
    }

    /// <summary>交互式战斗指令：auto=AI 代打一步；否则 skillId=null 为普攻。返回增量战报段。</summary>
    [HttpPost("act")]
    public async Task<ApiResponse<BattleSegmentDto>> Act(BattleActRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<BattleSegmentDto>.Fail(ErrorCodes.NotFound, "角色不存在");

        var (code, msg, seg) = await _battle.ActAsync(_db, character, req);
        if (code != 0)
            return ApiResponse<BattleSegmentDto>.Fail(code, msg ?? "指令无效");

        if (seg!.Over)
            _encounter.MarkBattleEnded(character.Id); // 免战窗从战斗真正结束时起算（明雷/暗雷通用）

        return ApiResponse<BattleSegmentDto>.Ok(seg);
    }

    /// <summary>宝宝捕捉：accept=true 入宠物栏，false 放弃。资格一次性，处理后作废。</summary>
    [HttpPost("capture")]
    public async Task<ApiResponse<PetDto?>> Capture(CaptureRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<PetDto?>.Fail(ErrorCodes.NotFound, "角色不存在");

        var capture = await _db.PendingCaptures.SingleOrDefaultAsync(
            c => c.Id == req.CaptureId && c.CharacterId == character.Id);
        if (capture == null || capture.ClaimedAt != null)
            return ApiResponse<PetDto?>.Fail(ErrorCodes.CaptureUnavailable, "捕捉资格不存在或已处理");

        capture.ClaimedAt = DateTime.UtcNow;
        if (!req.Accept)
        {
            await _db.SaveChangesAsync();
            return ApiResponse<PetDto?>.Ok(null);
        }

        var pet = _petLogic.CreatePet(character.Id, capture.PetDefId, new Random());
        _db.Pets.Add(pet);
        await _db.SaveChangesAsync();
        character.ActivePetId ??= pet.Id; // 没有出战宠时自动出战
        await _db.SaveChangesAsync();

        return ApiResponse<PetDto?>.Ok(_petLogic.ToDto(pet, character.ActivePetId));
    }
}
