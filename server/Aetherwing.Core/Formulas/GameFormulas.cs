using Aetherwing.Core.Config.Defs;

namespace Aetherwing.Core.Formulas;

/// <summary>所有数值公式集中地，方便调平衡。</summary>
public static class GameFormulas
{
    /// <summary>角色从 level 升到 level+1 所需经验。</summary>
    public static long CharacterExpToNext(int level) => (long)level * level * 50;

    /// <summary>宠物从 level 升到 level+1 所需经验。</summary>
    public static long PetExpToNext(int level) => (long)level * level * 30;

    /// <summary>宠物获得的战斗经验 = 角色经验 × 60%。</summary>
    public static long PetBattleExp(long characterExp) => (long)(characterExp * 0.6);

    public static int PetMaxHp(PetDef def, double aptitude, int level, double growth) =>
        Math.Max(1, (int)Math.Round(def.BaseHp * aptitude * (1 + level * 0.10 * growth)));

    public static int PetAttack(PetDef def, double aptitude, int level, double growth) =>
        Math.Max(1, (int)Math.Round(def.BaseAttack * aptitude * (1 + level * 0.08 * growth)));

    public static int PetDefense(PetDef def, double aptitude, int level, double growth) =>
        Math.Max(1, (int)Math.Round(def.BaseDefense * aptitude * (1 + level * 0.06 * growth)));

    public static int PetSpeed(PetDef def, double aptitude, int level, double growth) =>
        Math.Max(1, (int)Math.Round(def.BaseSpeed * aptitude * (1 + level * 0.05 * growth)));

    public static int PetMaxMp(PetDef def, int level) => def.BaseMp + level * 5;

    /// <summary>召唤物基础数值是按 SummonBaselineLevel 校准的，实际召唤时按召唤者等级等比缩放，
    /// 否则高等级角色召唤出的仍是固定弱召唤物（数值不随等级增长）。</summary>
    public const int SummonBaselineLevel = 11;

    public static (int hp, int atk, int def, int spd) SummonStats(SummonDef def, int level)
    {
        double mult = Math.Max(1.0, (double)level / SummonBaselineLevel);
        return (
            Math.Max(1, (int)Math.Round(def.Hp * mult)),
            Math.Max(1, (int)Math.Round(def.Attack * mult)),
            Math.Max(1, (int)Math.Round(def.Defense * mult)),
            Math.Max(1, (int)Math.Round(def.Speed * (1 + (mult - 1) * 0.5)))
        );
    }

    /// <summary>角色某等级的基础属性（不含手动加点）。</summary>
    public static (int hp, int mp, int atk, int def, int spd) CharacterBaseStats(ClassDef cls, int level)
    {
        int l = level - 1;
        return (
            (int)Math.Round(cls.BaseHp + cls.HpPerLevel * l),
            (int)Math.Round(cls.BaseMp + cls.MpPerLevel * l),
            (int)Math.Round(cls.BaseAttack + cls.AtkPerLevel * l),
            (int)Math.Round(cls.BaseDefense + cls.DefPerLevel * l),
            (int)Math.Round(cls.BaseSpeed + cls.SpdPerLevel * l)
        );
    }

    /// <summary>每级获得的自由属性点。</summary>
    public const int StatPointsPerLevel = 5;

    /// <summary>加点换算：1点生命=+12HP，1点攻击=+2，1点防御=+2，1点速度=+1。</summary>
    public static (int hp, int atk, int def, int spd) AllocationBonus(int hpPts, int atkPts, int defPts, int spdPts) =>
        (hpPts * 12, atkPts * 2, defPts * 2, spdPts * 1);

    /// <summary>
    /// 秘境三星评价：胜利=1星；我方无人倒下=+1星；回合数≤关卡标准=+1星。失败=0星。
    /// </summary>
    public static int DungeonStars(bool victory, bool anyAllyDied, int turns, int starTurnLimit)
    {
        if (!victory) return 0;
        int stars = 1;
        if (!anyAllyDied) stars++;
        if (turns <= starTurnLimit) stars++;
        return stars;
    }

    /// <summary>扫荡解锁所需星数。</summary>
    public const int SweepStarsRequired = 3;

    // ───────────── 暗雷/三型/等级缩放（逆命重构）─────────────

    /// <summary>
    /// 怪物按等级缩放属性：以 def.Level 为锚，Δ=目标等级−基准等级，
    /// 每级 hp+10% / atk+8% / def+6% / spd+4%（负Δ同比例衰减），全部下限 1。
    /// </summary>
    public static (int hp, int mp, int atk, int def, int spd) MonsterStatsAtLevel(MonsterDef def, int level)
    {
        int delta = level - def.Level;
        return (
            Math.Max(1, (int)Math.Round(def.Hp * (1 + 0.10 * delta))),
            Math.Max(0, (int)Math.Round(def.Mp * (1 + 0.08 * delta))),
            Math.Max(1, (int)Math.Round(def.Attack * (1 + 0.08 * delta))),
            Math.Max(1, (int)Math.Round(def.Defense * (1 + 0.06 * delta))),
            Math.Max(1, (int)Math.Round(def.Speed * (1 + 0.04 * delta)))
        );
    }

    /// <summary>怪物按等级缩放奖励：×(1+0.08Δ)，下限 1。</summary>
    public static (long exp, long gold) MonsterRewardAtLevel(MonsterDef def, int level)
    {
        int delta = level - def.Level;
        double mult = Math.Max(0.1, 1 + 0.08 * delta);
        return (
            Math.Max(1, (long)Math.Round(def.ExpReward * mult)),
            Math.Max(1, (long)Math.Round(def.GoldReward * mult))
        );
    }

    /// <summary>暗雷敌方数量：按 partySize 查表 roll（无匹配条目取最近的），结果限 1-5。</summary>
    public static int RollEncounterTeamSize(EncounterGlobalDef cfg, int partySize, Random rng)
    {
        var entry = cfg.TeamSize.FirstOrDefault(t => t.PartySize == partySize)
                    ?? cfg.TeamSize.OrderBy(t => Math.Abs(t.PartySize - partySize)).FirstOrDefault();
        if (entry == null) return Math.Clamp(partySize, 1, 5);
        return Math.Clamp(rng.Next(entry.Min, entry.Max + 1), 1, 5);
    }

    /// <summary>三型权重 roll。</summary>
    public static RankDef RollRank(IReadOnlyList<RankDef> ranks, Random rng)
    {
        int total = ranks.Sum(r => r.Weight);
        int roll = rng.Next(total);
        foreach (var r in ranks)
        {
            roll -= r.Weight;
            if (roll < 0) return r;
        }
        return ranks[^1];
    }

    /// <summary>宠物出生资质：0.5 ~ 1.5 随机。</summary>
    public static double RollAptitude(Random rng) => Math.Round(0.5 + rng.NextDouble(), 3);

    /// <summary>宠物出生成长率：0.8 ~ 1.2 随机。</summary>
    public static double RollGrowthRate(Random rng) => Math.Round(0.8 + rng.NextDouble() * 0.4, 3);
}
