using Aetherwing.Api.Services;
using Aetherwing.Data;
using Aetherwing.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aetherwing.Api.Controllers;

/// <summary>
/// 暗雷遇敌：POST /api/encounter/step。客户端按步距累积上报，
/// 触发判定与战斗必须服务端原子完成（防"丢弃不利判定"）。
/// </summary>
[Authorize]
[Route("api/encounter")]
public class EncounterController : BaseApiController
{
    private readonly AetherwingDbContext _db;
    private readonly EncounterService _encounter;

    public EncounterController(AetherwingDbContext db, EncounterService encounter)
    {
        _db = db;
        _encounter = encounter;
    }

    [HttpPost("step")]
    public async Task<ApiResponse<EncounterStepResult>> Step(EncounterStepRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<EncounterStepResult>.Fail(ErrorCodes.NotFound, "角色不存在");

        var (code, msg, result) = await _encounter.StepAsync(_db, character, req);
        return code == 0
            ? ApiResponse<EncounterStepResult>.Ok(result!)
            : ApiResponse<EncounterStepResult>.Fail(code, msg);
    }
}
