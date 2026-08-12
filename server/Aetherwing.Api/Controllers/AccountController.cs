using Aetherwing.Api.Services;
using Aetherwing.Data;
using Aetherwing.Data.Entities;
using Aetherwing.Shared.Dtos;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Api.Controllers;

[Route("api/account")]
public class AccountController : BaseApiController
{
    private readonly AetherwingDbContext _db;
    private readonly JwtTokenService _jwt;

    public AccountController(AetherwingDbContext db, JwtTokenService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    [HttpPost("register")]
    public async Task<ApiResponse<LoginResult>> Register(RegisterRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Username) || req.Username.Length is < 3 or > 20)
            return ApiResponse<LoginResult>.Fail(ErrorCodes.InvalidRequest, "用户名长度需在3~20之间");
        if (string.IsNullOrEmpty(req.Password) || req.Password.Length < 6)
            return ApiResponse<LoginResult>.Fail(ErrorCodes.InvalidRequest, "密码至少6位");

        if (await _db.Users.AnyAsync(u => u.Username == req.Username))
            return ApiResponse<LoginResult>.Fail(ErrorCodes.UsernameTaken, "用户名已被占用");

        var user = new User
        {
            Username = req.Username,
            PasswordHash = PasswordHasher.Hash(req.Password),
            CreatedAt = DateTime.UtcNow
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return ApiResponse<LoginResult>.Ok(new LoginResult
        {
            Token = _jwt.CreateToken(user.Id, user.Username),
            UserId = user.Id
        });
    }

    [HttpPost("login")]
    public async Task<ApiResponse<LoginResult>> Login(LoginRequest req)
    {
        var user = await _db.Users.SingleOrDefaultAsync(u => u.Username == req.Username);
        if (user == null || !PasswordHasher.Verify(req.Password, user.PasswordHash))
            return ApiResponse<LoginResult>.Fail(ErrorCodes.WrongCredentials, "用户名或密码错误");

        user.LastLoginAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return ApiResponse<LoginResult>.Ok(new LoginResult
        {
            Token = _jwt.CreateToken(user.Id, user.Username),
            UserId = user.Id
        });
    }
}
