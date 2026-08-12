using Aetherwing.Core.Config;
using Aetherwing.Core.Config.Defs;
using Aetherwing.Data;
using Aetherwing.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aetherwing.Api.Controllers;

[Authorize]
[Route("api/map")]
public class MapController : BaseApiController
{
    private readonly AetherwingDbContext _db;
    private readonly ConfigDatabase _config;

    public MapController(AetherwingDbContext db, ConfigDatabase config)
    {
        _db = db;
        _config = config;
    }

    [HttpGet("{mapId}")]
    public ApiResponse<object> GetMap(string mapId)
    {
        if (!_config.Maps.TryGetValue(mapId, out var map))
            return ApiResponse<object>.Fail(ErrorCodes.NotFound, "地图不存在");

        var npcs = map.Npcs.Select(id => _config.Npcs[id]).ToList();
        return ApiResponse<object>.Ok(new { map, npcs });
    }

    [HttpPost("move")]
    public async Task<ApiResponse<object>> Move(MoveRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<object>.Fail(ErrorCodes.NotFound, "角色不存在");
        if (!_config.Maps.TryGetValue(req.MapId, out var map))
            return ApiResponse<object>.Fail(ErrorCodes.NotFound, "地图不存在");

        bool switchedMap = character.CurrentMapId != req.MapId;
        if (switchedMap)
        {
            if (character.Level < map.MinLevel)
                return ApiResponse<object>.Fail(ErrorCodes.LevelTooLow, $"需要等级 {map.MinLevel} 才能进入{map.Name}");
            character.CurrentMapId = req.MapId;
            character.PosX = map.SpawnPoint.X;
            character.PosY = map.SpawnPoint.Y;
            character.PosZ = map.SpawnPoint.Z;
        }
        else
        {
            character.PosX = req.X;
            character.PosY = req.Y;
            character.PosZ = req.Z;
        }

        await _db.SaveChangesAsync();
        return ApiResponse<object>.Ok(new
        {
            mapId = character.CurrentMapId,
            x = character.PosX, y = character.PosY, z = character.PosZ
        });
    }
}
