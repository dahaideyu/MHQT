using Aetherwing.Api.Services;
using Aetherwing.Data;
using Aetherwing.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aetherwing.Api.Controllers;

[Authorize]
[Route("api/dungeon")]
public class DungeonController : BaseApiController
{
    private readonly AetherwingDbContext _db;
    private readonly DungeonService _dungeon;

    public DungeonController(AetherwingDbContext db, DungeonService dungeon)
    {
        _db = db;
        _dungeon = dungeon;
    }

    [HttpGet("info")]
    public async Task<ApiResponse<DungeonInfoDto>> Info([FromQuery] int characterId)
    {
        var character = await LoadOwnedCharacterAsync(_db, characterId);
        if (character == null)
            return ApiResponse<DungeonInfoDto>.Fail(ErrorCodes.NotFound, "角色不存在");

        return ApiResponse<DungeonInfoDto>.Ok(await _dungeon.GetInfoAsync(_db, character));
    }

    [HttpPost("challenge")]
    public async Task<ApiResponse<DungeonBattleResultDto>> Challenge(DungeonChallengeRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<DungeonBattleResultDto>.Fail(ErrorCodes.NotFound, "角色不存在");

        var (code, msg, data) = await _dungeon.ChallengeAsync(_db, character, req.StageId);
        return code == 0
            ? ApiResponse<DungeonBattleResultDto>.Ok(data!)
            : ApiResponse<DungeonBattleResultDto>.Fail(code, msg);
    }

    [HttpPost("sweep")]
    public async Task<ApiResponse<DungeonSweepResultDto>> Sweep(DungeonSweepRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<DungeonSweepResultDto>.Fail(ErrorCodes.NotFound, "角色不存在");

        var (code, msg, data) = await _dungeon.SweepAsync(_db, character, req.StageId);
        return code == 0
            ? ApiResponse<DungeonSweepResultDto>.Ok(data!)
            : ApiResponse<DungeonSweepResultDto>.Fail(code, msg);
    }
}
