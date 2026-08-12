using System.Security.Claims;
using Aetherwing.Data;
using Aetherwing.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Api.Controllers;

[ApiController]
public abstract class BaseApiController : ControllerBase
{
    protected int UserId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? throw new InvalidOperationException("Token缺少用户标识"));

    /// <summary>加载属于当前用户的角色，不存在或越权返回 null。</summary>
    protected async Task<Character?> LoadOwnedCharacterAsync(AetherwingDbContext db, int characterId) =>
        await db.Characters.SingleOrDefaultAsync(c => c.Id == characterId && c.UserId == UserId);
}
