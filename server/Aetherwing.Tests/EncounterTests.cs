using Aetherwing.Core.Battle;
using Aetherwing.Core.Config;
using Aetherwing.Core.Config.Defs;

namespace Aetherwing.Tests;

/// <summary>暗雷组队 roll：队伍规模区间、宝宝≤1、变异换五行、等级带。</summary>
public class EncounterTests
{
    private static readonly ConfigDatabase Config = TestConfig.Load();

    private static MapEncounterDef Enc(string mapId) => Config.Maps[mapId].Encounter!;

    [Fact]
    public void RollTeam_CountWithinConfiguredRange()
    {
        var enc = Enc("map_chengnan");
        var rng = new Random(42);
        foreach (int partySize in new[] { 1, 2 })
        {
            var entry = Config.Encounters.Encounter.TeamSize.Single(t => t.PartySize == partySize);
            for (int i = 0; i < 300; i++)
            {
                var spawns = MonsterSpawner.RollTeam(Config, enc, partySize, rng);
                Assert.InRange(spawns.Count, entry.Min, entry.Max);
            }
        }
    }

    [Fact]
    public void RollTeam_LevelsWithinBand()
    {
        var enc = Enc("map_luoxia");
        var rng = new Random(43);
        for (int i = 0; i < 300; i++)
            foreach (var s in MonsterSpawner.RollTeam(Config, enc, 2, rng))
                Assert.InRange(s.Level, enc.LevelMin, enc.LevelMax);
    }

    [Fact]
    public void RollTeam_AtMostOneBabyPerBattle()
    {
        var enc = Enc("map_chengnan");
        var rng = new Random(44);
        int battlesWithBaby = 0;
        for (int i = 0; i < 5000; i++)
        {
            var spawns = MonsterSpawner.RollTeam(Config, enc, 2, rng);
            int babies = spawns.Count(s => s.IsBaby);
            Assert.True(babies <= Config.Encounters.Baby.MaxPerBattle, "每场宝宝数不得超上限");
            if (babies > 0) battlesWithBaby++;
        }
        // 2% 概率 × 5000 场 ≈ 100 场，允许波动但必须出现过
        Assert.True(battlesWithBaby > 0, "5000 场里应至少出过一次宝宝");
    }

    [Fact]
    public void RollTeam_BabyUsesBandMinLevelAndOnlyMappedMonsters()
    {
        var enc = Enc("map_chengnan");
        var rng = new Random(45);
        for (int i = 0; i < 5000; i++)
        {
            foreach (var s in MonsterSpawner.RollTeam(Config, enc, 2, rng).Where(s => s.IsBaby))
            {
                Assert.Equal(enc.LevelMin, s.Level);
                Assert.NotNull(s.Def.BabyPetId);
            }
        }
    }

    [Fact]
    public void RollTeam_VariantAlwaysChangesElement()
    {
        var enc = Enc("map_luoxia");
        var rng = new Random(46);
        int variants = 0;
        for (int i = 0; i < 3000 && variants < 30; i++)
        {
            foreach (var s in MonsterSpawner.RollTeam(Config, enc, 2, rng))
            {
                if (s.Rank.Rank != "variant" || s.IsBaby) continue;
                variants++;
                Assert.NotEqual(ElementSystem.Parse(s.Def.Element), s.Element);
                Assert.NotEqual(Element.None, s.Element);
            }
        }
        Assert.True(variants > 0, "应至少 roll 出过变异怪");
    }
}
