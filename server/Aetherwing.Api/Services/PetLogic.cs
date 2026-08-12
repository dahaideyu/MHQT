using System.Text.Json;
using Aetherwing.Core.Config;
using Aetherwing.Core.Formulas;
using Aetherwing.Data.Entities;
using Aetherwing.Shared.Dtos;

namespace Aetherwing.Api.Services;

/// <summary>宠物实例创建、属性计算、升级、DTO 映射。</summary>
public class PetLogic
{
    private readonly ConfigDatabase _config;

    public PetLogic(ConfigDatabase config) => _config = config;

    /// <summary>创建随机资质的宠物实例（缔约/捕捉/任务奖励共用）。</summary>
    public Pet CreatePet(int characterId, string petDefId, Random rng)
    {
        var def = _config.Pets[petDefId];
        var pet = new Pet
        {
            CharacterId = characterId,
            PetDefId = petDefId,
            Nickname = def.Name,
            Level = 1,
            Exp = 0,
            AptitudeHp = GameFormulas.RollAptitude(rng),
            AptitudeAttack = GameFormulas.RollAptitude(rng),
            AptitudeDefense = GameFormulas.RollAptitude(rng),
            AptitudeSpeed = GameFormulas.RollAptitude(rng),
            GrowthRate = GameFormulas.RollGrowthRate(rng),
            Loyalty = 100,
            IsFlying = def.IsFlying,
            CreatedAt = DateTime.UtcNow
        };
        // 1级自动学会技能池第一个技能
        pet.SkillsJson = JsonSerializer.Serialize(def.SkillPool.Take(1).ToList());
        return pet;
    }

    public List<string> GetSkillIds(Pet pet) =>
        JsonSerializer.Deserialize<List<string>>(pet.SkillsJson) ?? new List<string>();

    /// <summary>加经验并升级；每10级从技能池自动学下一个技能。返回是否升级。</summary>
    public bool GainExp(Pet pet, long exp)
    {
        pet.Exp += exp;
        bool leveledUp = false;
        while (pet.Exp >= GameFormulas.PetExpToNext(pet.Level))
        {
            pet.Exp -= GameFormulas.PetExpToNext(pet.Level);
            pet.Level++;
            leveledUp = true;

            if (pet.Level % 10 == 0)
            {
                var def = _config.Pets[pet.PetDefId];
                var known = GetSkillIds(pet);
                var next = def.SkillPool.FirstOrDefault(s => !known.Contains(s));
                if (next != null)
                {
                    known.Add(next);
                    pet.SkillsJson = JsonSerializer.Serialize(known);
                }
            }
        }
        return leveledUp;
    }

    /// <summary>进化：切换 PetDefId，继承等级/经验/资质/成长率/忠诚度；立即额外授予进化目标技能池里
    /// 尚未学会的新技能（通常就是进化专属技，不必再等下一个10级门槛）。</summary>
    public (bool ok, string msg) Evolve(Pet pet)
    {
        var def = _config.Pets[pet.PetDefId];
        if (def.EvolvesToId == null)
            return (false, "已是终形态，无法继续进化");
        if (pet.Level < def.EvolveLevel)
            return (false, $"需要等级 {def.EvolveLevel}");

        var evolvedDef = _config.Pets[def.EvolvesToId];
        var known = GetSkillIds(pet);
        foreach (var s in evolvedDef.SkillPool)
            if (!known.Contains(s)) known.Add(s);
        pet.SkillsJson = JsonSerializer.Serialize(known);
        pet.PetDefId = evolvedDef.Id;
        pet.IsFlying = evolvedDef.IsFlying;
        return (true, "");
    }

    public StatsDto GetStats(Pet pet)
    {
        var def = _config.Pets[pet.PetDefId];
        int maxHp = GameFormulas.PetMaxHp(def, pet.AptitudeHp, pet.Level, pet.GrowthRate);
        int maxMp = GameFormulas.PetMaxMp(def, pet.Level);
        return new StatsDto
        {
            Hp = maxHp, MaxHp = maxHp,
            Mp = maxMp, MaxMp = maxMp,
            Attack = GameFormulas.PetAttack(def, pet.AptitudeAttack, pet.Level, pet.GrowthRate),
            Defense = GameFormulas.PetDefense(def, pet.AptitudeDefense, pet.Level, pet.GrowthRate),
            Speed = GameFormulas.PetSpeed(def, pet.AptitudeSpeed, pet.Level, pet.GrowthRate),
            CritRate = 0.05, CritDamage = 1.5
        };
    }

    public PetDto ToDto(Pet pet, int? activePetId)
    {
        var def = _config.Pets[pet.PetDefId];
        return new PetDto
        {
            Id = pet.Id,
            PetDefId = pet.PetDefId,
            Nickname = pet.Nickname,
            Level = pet.Level,
            Exp = pet.Exp,
            ExpToNext = GameFormulas.PetExpToNext(pet.Level),
            AptitudeHp = pet.AptitudeHp,
            AptitudeAttack = pet.AptitudeAttack,
            AptitudeDefense = pet.AptitudeDefense,
            AptitudeSpeed = pet.AptitudeSpeed,
            GrowthRate = pet.GrowthRate,
            Loyalty = pet.Loyalty,
            IsFlying = pet.IsFlying,
            IsActive = pet.Id == activePetId,
            SkillIds = GetSkillIds(pet),
            Stats = GetStats(pet),
            EvolvesToId = def.EvolvesToId,
            EvolveLevel = def.EvolveLevel,
            CanEvolve = def.EvolvesToId != null && pet.Level >= def.EvolveLevel
        };
    }
}
