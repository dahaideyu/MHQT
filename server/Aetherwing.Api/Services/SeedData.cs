using Aetherwing.Core.Config;
using Aetherwing.Core.Formulas;
using Aetherwing.Data;
using Aetherwing.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Api.Services;

/// <summary>
/// 演示账号种子：demo / demo123，带一个 5 级战士、出战飞宠和一包体验道具。
/// 只在账号不存在时写入，不影响正常注册流程。
/// </summary>
public static class SeedData
{
    public const string DemoUsername = "demo";
    public const string DemoPassword = "demo123";

    public static async Task EnsureDemoAccountAsync(
        AetherwingDbContext db, ConfigDatabase config,
        CharacterLogic characterLogic, PetLogic petLogic, InventoryLogic inventoryLogic)
    {
        if (await db.Users.AnyAsync(u => u.Username == DemoUsername)) return;

        var user = new User
        {
            Username = DemoUsername,
            PasswordHash = PasswordHasher.Hash(DemoPassword),
            CreatedAt = DateTime.UtcNow
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var cls = config.Classes["char_metal_m"];
        var startMap = config.Maps["map_starter"];
        var character = new Character
        {
            UserId = user.Id,
            Name = "演示行者",
            ClassId = cls.Id,
            Level = 5,
            Gold = 500,
            CurrentMapId = startMap.Id,
            PosX = startMap.SpawnPoint.X, PosY = startMap.SpawnPoint.Y, PosZ = startMap.SpawnPoint.Z,
            CreatedAt = DateTime.UtcNow,
            Stats = new CharacterStats
            {
                // 2~5 级的升级属性点（建角走 API 时由 GainExp 发放，种子直达5级需手动补）
                StatPoints = 4 * GameFormulas.StatPointsPerLevel
            }
        };
        db.Characters.Add(character);
        characterLogic.RecalculateStats(character, character.Stats, fullRestore: true);

        foreach (var skillId in cls.Skills.Where(s => config.Skills[s].LearnLevel <= character.Level))
            character.Skills.Add(new CharacterSkill { SkillDefId = skillId });

        await db.SaveChangesAsync();

        var pet = petLogic.CreatePet(character.Id, "pet_windchick", new Random(20260612));
        db.Pets.Add(pet);
        await db.SaveChangesAsync();
        character.ActivePetId = pet.Id;

        await inventoryLogic.AddItemAsync(db, character.Id, "potion_hp_small", 10);
        await inventoryLogic.AddItemAsync(db, character.Id, "potion_mp_small", 10);
        await inventoryLogic.AddItemAsync(db, character.Id, "morph_card_flamefox", 2);
        await inventoryLogic.AddItemAsync(db, character.Id, "soulbead", 3);
        await inventoryLogic.AddItemAsync(db, character.Id, "pet_food_basic", 5);
        await inventoryLogic.AddItemAsync(db, character.Id, "fashion_chest_starweave", 1);
        await db.SaveChangesAsync();
    }
}
