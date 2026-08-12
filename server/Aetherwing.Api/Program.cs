using System.Text;
using System.Text.Json;
using Aetherwing.Api.Middleware;
using Aetherwing.Api.Services;
using Aetherwing.Core.Config;
using Aetherwing.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ── 配置表：启动加载 + 引用校验，失败直接拒绝启动 ──
var configDir = builder.Configuration["ConfigDir"] ?? "../configs";
if (!Path.IsPathRooted(configDir))
    configDir = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, configDir));
var configDb = ConfigDatabase.LoadFromDirectory(configDir);
builder.Services.AddSingleton(configDb);

// ── 数据库 ──
builder.Services.AddDbContext<AetherwingDbContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=aetherwing.db"));

// ── 业务服务 ──
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<CharacterLogic>();
builder.Services.AddSingleton<InventoryLogic>();
builder.Services.AddSingleton<PetLogic>();
builder.Services.AddSingleton<QuestLogic>();
builder.Services.AddSingleton<FashionService>();
builder.Services.AddSingleton<BattleSessionService>();
builder.Services.AddScoped<BattleService>();
builder.Services.AddScoped<DungeonService>();
builder.Services.AddScoped<EncounterService>();
builder.Services.AddMemoryCache();

// ── 认证 ──
var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("缺少 Jwt:Key");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "Aetherwing";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtIssuer,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddControllers().AddJsonOptions(opt =>
{
    opt.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// ── 建库（EF Core Migrations；改实体后 dotnet ef migrations add，启动时自动应用）──
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    var db = sp.GetRequiredService<AetherwingDbContext>();
    db.Database.Migrate();
    await SeedData.EnsureDemoAccountAsync(db, configDb,
        sp.GetRequiredService<CharacterLogic>(),
        sp.GetRequiredService<PetLogic>(),
        sp.GetRequiredService<InventoryLogic>());
}

app.UseMiddleware<ExceptionMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
