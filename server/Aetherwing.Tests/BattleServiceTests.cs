using Aetherwing.Core.Battle;
using Aetherwing.Core.Config;
using Aetherwing.Core.Formulas;

namespace Aetherwing.Tests;

/// <summary>
/// 结算管线纯逻辑（MonsterSpawner）：奖励=实际单位求和×倍率、三型/宝宝数值折算、
/// 名字前缀、暗雷战斗回合数上限（风险5：等级缩放 × MaxTurns=30 超时判负）。
/// </summary>
public class BattleServiceTests
{
    private static readonly ConfigDatabase Config = TestConfig.Load();

    [Fact]
    public void SpawnReward_NormalAtAnchorEqualsConfigReward()
    {
        var group = Config.MonsterGroups["grp_starter_slime"];
        var spawns = MonsterSpawner.FromMonsterIds(Config, group.Members);
        long exp = spawns.Sum(s => MonsterSpawner.SpawnReward(Config, s).exp);
        long expected = group.Members.Sum(m => (long)Config.Monsters[m].ExpReward);
        Assert.Equal(expected, exp); // Δ=0 普通型 → 与旧公式完全一致
    }

    [Fact]
    public void SpawnReward_EliteMultiplies()
    {
        var def = Config.Monsters["mob_slimewing"];
        var elite = Config.Encounters.Ranks.Single(r => r.Rank == "elite");
        var s = new SpawnedMonster(def, def.Level, elite, false, Element.Wood);
        var (exp, _) = MonsterSpawner.SpawnReward(Config, s);
        Assert.Equal((long)Math.Round(def.ExpReward * elite.RewardMult.Exp), exp);
    }

    [Fact]
    public void BuildTeam_EliteStatsAndNamePrefix()
    {
        var def = Config.Monsters["mob_rockpup"];
        var elite = Config.Encounters.Ranks.Single(r => r.Rank == "elite");
        var unit = MonsterSpawner.BuildTeam(Config,
            new List<SpawnedMonster> { new(def, def.Level, elite, false, Element.Earth) }).Single();

        Assert.Equal((int)Math.Round(def.Hp * elite.StatMult.Hp * MonsterSpawner.GlobalHpMult), unit.MaxHp);
        Assert.Equal((int)Math.Round(def.Attack * elite.StatMult.Atk * MonsterSpawner.GlobalAtkMult), unit.BaseAttack);
        Assert.StartsWith("精英·", unit.Name);
        Assert.Equal(UnitRank.Elite, unit.Rank);
    }

    [Fact]
    public void BuildTeam_BabyIsWeakSmallAndNamed()
    {
        var def = Config.Monsters["mob_rockpup"];
        var normal = MonsterSpawner.NormalRank(Config);
        var unit = MonsterSpawner.BuildTeam(Config,
            new List<SpawnedMonster> { new(def, def.Level, normal, true, Element.Earth) }).Single();

        double m = Config.Encounters.Baby.StatMult;
        Assert.Equal((int)Math.Round(def.Hp * m * MonsterSpawner.GlobalHpMult), unit.MaxHp);
        Assert.EndsWith("宝宝", unit.Name);
        Assert.Equal(UnitRank.Baby, unit.Rank);
    }

    [Fact]
    public void BuildTeam_SnapshotCarriesElementRankLevel()
    {
        var def = Config.Monsters["mob_cloudserpent"];
        var variant = Config.Encounters.Ranks.Single(r => r.Rank == "variant");
        var unit = MonsterSpawner.BuildTeam(Config,
            new List<SpawnedMonster> { new(def, 6, variant, false, Element.Fire) }).Single();
        var snap = unit.ToSnapshot();

        Assert.Equal("fire", snap.Element);
        Assert.Equal("variant", snap.Rank);
        Assert.Equal(6, snap.Level);
    }

    /// <summary>风险5兜底：标称等级角色打本图暗雷，平均回合应远低于 MaxTurns=30。</summary>
    [Fact]
    public void EncounterBattle_AverageTurnsBelow25()
    {
        var cls = Config.Classes["char_metal_m"];
        var enc = Config.Maps["map_chengnan"].Encounter!;
        int level = 3; // 等级带中位
        var (hp, mp, atk, dfn, spd) = GameFormulas.CharacterBaseStats(cls, level);

        var rng = new Random(20260710); // 固定种子保证测试确定性
        int totalTurns = 0, wins = 0;
        const int sims = 30;
        for (int i = 0; i < sims; i++)
        {
            var player = new BattleUnit
            {
                UnitId = "c_1", Name = "测试者", Kind = Core.Battle.Models.UnitKind.Character, Team = 0,
                Hp = hp, MaxHp = hp, Mp = mp, MaxMp = mp,
                BaseAttack = atk, BaseDefense = dfn, BaseSpeed = spd,
                BaseCritRate = cls.CritRate, CritDamage = cls.CritDamage,
                SkillIds = cls.Skills.Where(s => Config.Skills[s].LearnLevel <= level).ToList(),
                Element = ElementSystem.Parse(Config.Sects[cls.SectId].Element),
                Level = level
            };
            var spawns = MonsterSpawner.RollTeam(Config, enc, 1, rng);
            var enemies = MonsterSpawner.BuildTeam(Config, spawns);
            var report = new BattleEngine(Config, new List<BattleUnit> { player }, enemies, seed: i * 31 + 7).Simulate();
            totalTurns += report.Turns;
            if (report.Result == 1) wins++;
        }

        double avgTurns = (double)totalTurns / sims;
        Assert.True(avgTurns < 25, $"平均回合 {avgTurns:F1} 应 < 25");
        Assert.True(wins > sims / 2, $"标称等级胜率应过半（实际 {wins}/{sims}）");
    }
}
