using Aetherwing.Api.Services;
using Aetherwing.Data;
using Aetherwing.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aetherwing.Api.Controllers;

[Authorize]
[Route("api/fashion")]
public class FashionController : BaseApiController
{
    private readonly AetherwingDbContext _db;
    private readonly FashionService _fashion;

    public FashionController(AetherwingDbContext db, FashionService fashion)
    {
        _db = db;
        _fashion = fashion;
    }

    [HttpGet("list")]
    public async Task<ApiResponse<FashionListDto>> List([FromQuery] int characterId)
    {
        var character = await LoadOwnedCharacterAsync(_db, characterId);
        if (character == null)
            return ApiResponse<FashionListDto>.Fail(ErrorCodes.NotFound, "角色不存在");

        return ApiResponse<FashionListDto>.Ok(await _fashion.GetListAsync(_db, character));
    }

    [HttpPost("equip")]
    public async Task<ApiResponse<FashionActionResultDto>> Equip(FashionEquipRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<FashionActionResultDto>.Fail(ErrorCodes.NotFound, "角色不存在");

        var (code, msg, data) = await _fashion.EquipAsync(_db, character, req.FashionId);
        return code == 0
            ? ApiResponse<FashionActionResultDto>.Ok(data!)
            : ApiResponse<FashionActionResultDto>.Fail(code, msg);
    }

    [HttpPost("unequip")]
    public async Task<ApiResponse<FashionActionResultDto>> Unequip(FashionUnequipRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<FashionActionResultDto>.Fail(ErrorCodes.NotFound, "角色不存在");

        var (code, msg, data) = await _fashion.UnequipAsync(_db, character);
        return code == 0
            ? ApiResponse<FashionActionResultDto>.Ok(data!)
            : ApiResponse<FashionActionResultDto>.Fail(code, msg);
    }
}
