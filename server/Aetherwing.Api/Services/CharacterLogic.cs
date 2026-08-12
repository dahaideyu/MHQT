using Aetherwing.Core.Config;
using Aetherwing.Core.Config.Defs;
using Aetherwing.Core.Formulas;
using Aetherwing.Data.Entities;
using Aetherwing.Shared.Dtos;

namespace Aetherwing.Api.Services;

/// <summary>角色属性重算、经验/升级、DTO 映射。</summary>
public class CharacterLogic
{
    private readonly ConfigDatabase _config;

    public CharacterLogic(ConfigDatabase config) => _config = config;

    /// <summary>按 职业基础 + 等级成长 + 已分配加点 + 时装加成 重算总属性。保持当前HP/MP比例。</summary>
    public void RecalculateStats(Character character, CharacterStats stats, bool fullRestore = false)
    {
        var cls = _config.Classes[character.ClassId];
        var (hp, mp, atk, def, spd) = GameFormulas.CharacterBaseStats(cls, character.Level);
        var (bHp, bAtk, bDef, bSpd) = GameFormulas.AllocationBonus(
            stats.AllocHp, stats.AllocAttack, stats.AllocDefense, stats.AllocSpeed);

        double hpRatio = stats.MaxHp > 0 ? (double)stats.Hp / stats.MaxHp : 1;
        double mpRatio = stats.MaxMp > 0 ? (double)stats.Mp / stats.MaxMp : 1;

        FashionStatBonus? fashion = null;
        if (character.EquippedFashionId != null &&
            _config.Fashions.TryGetValue(character.EquippedFashionId, out var fdef))
            fashion = fdef.Bonus;

        stats.MaxHp = ApplyPct(hp + bHp, fashion?.HpPct ?? 0);
        stats.MaxMp = mp;
        stats.Attack = ApplyPct(atk + bAtk, fashion?.AttackPct ?? 0);
        stats.Defense = ApplyPct(def + bDef, fashion?.DefensePct ?? 0);
        stats.Speed = ApplyPct(spd + bSpd, fashion?.SpeedPct ?? 0);
        stats.CritRate = cls.CritRate;
        stats.CritDamage = cls.CritDamage;

        if (fullRestore)
        {
            stats.Hp = stats.MaxHp;
            stats.Mp = stats.MaxMp;
        }
        else
        {
            stats.Hp = Math.Clamp((int)Math.Round(stats.MaxHp * hpRatio), 1, stats.MaxHp);
            stats.Mp = Math.Clamp((int)Math.Round(stats.MaxMp * mpRatio), 0, stats.MaxMp);
        }
    }

    private static int ApplyPct(int value, double pct) => (int)Math.Round(value * (1 + pct));

    /// <summary>基础外观：时装 > 职业（不含变身覆盖）。</summary>
    public string ResolveBaseAppearance(Character c)
    {
        if (c.EquippedFashionId != null && _config.Fashions.TryGetValue(c.EquippedFashionId, out var f))
            return f.AppearanceId;
        return _config.Classes[c.ClassId].AppearanceId;
    }

    /// <summary>当前显示外观：有效变身 > 时装 > 职业。</summary>
    public string ResolveAppearance(Character c)
    {
        if (CheckMorphValid(c) && c.ActiveMorphId != null)
            return _config.Morphs[c.ActiveMorphId].AppearanceId;
        return ResolveBaseAppearance(c);
    }

    public static StatsDto ToStatsDto(CharacterStats s) => new()
    {
        Hp = s.Hp, MaxHp = s.MaxHp, Mp = s.Mp, MaxMp = s.MaxMp,
        Attack = s.Attack, Defense = s.Defense, Speed = s.Speed,
        CritRate = s.CritRate, CritDamage = s.CritDamage,
        StatPoints = s.StatPoints
    };

    /// <summary>加经验并处理升级（可能连升）。升级回满状态、发属性点。</summary>
    public bool GainExp(Character character, CharacterStats stats, long exp)
    {
        character.Exp += exp;
        bool leveledUp = false;
        while (character.Exp >= GameFormulas.CharacterExpToNext(character.Level))
        {
            character.Exp -= GameFormulas.CharacterExpToNext(character.Level);
            character.Level++;
            stats.StatPoints += GameFormulas.StatPointsPerLevel;
            leveledUp = true;
        }
        if (leveledUp) RecalculateStats(character, stats, fullRestore: true);
        return leveledUp;
    }

    public CharacterDetailDto ToDetailDto(Character c, CharacterStats s, List<string> skillIds)
    {
        int morphSecondsLeft = 0;
        if (c.ActiveMorphId != null && c.MorphExpiresAt.HasValue)
            morphSecondsLeft = Math.Max(0, (int)(c.MorphExpiresAt.Value - DateTime.UtcNow).TotalSeconds);

        return new CharacterDetailDto
        {
            Id = c.Id, Name = c.Name, ClassId = c.ClassId,
            Level = c.Level, Exp = c.Exp,
            ExpToNext = GameFormulas.CharacterExpToNext(c.Level),
            Gold = c.Gold,
            CurrentMapId = c.CurrentMapId,
            PosX = c.PosX, PosY = c.PosY, PosZ = c.PosZ,
            ActivePetId = c.ActivePetId,
            ActiveMorphId = c.ActiveMorphId,
            MorphSecondsLeft = morphSecondsLeft,
            EquippedFashionId = c.EquippedFashionId,
            AppearanceId = ResolveAppearance(c),
            SkillIds = skillIds,
            Stats = ToStatsDto(s)
        };
    }

    /// <summary>惰性检查地图变身是否过期，过期则清除。返回是否仍有效。</summary>
    public bool CheckMorphValid(Character character)
    {
        if (character.ActiveMorphId == null) return false;
        if (!character.MorphExpiresAt.HasValue || character.MorphExpiresAt.Value <= DateTime.UtcNow)
        {
            character.ActiveMorphId = null;
            character.MorphExpiresAt = null;
            return false;
        }
        return true;
    }
}
