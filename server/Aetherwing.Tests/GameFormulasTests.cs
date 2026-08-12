using Aetherwing.Core.Config;
using Aetherwing.Core.Formulas;

namespace Aetherwing.Tests;

/// <summary>等级缩放公式：锚点恒等、单调、负Δ下限。</summary>
public class GameFormulasTests
{
    private static readonly ConfigDatabase Config = TestConfig.Load();

    [Fact]
    public void MonsterStatsAtLevel_AnchorLevelEqualsBase()
    {
        foreach (var def in Config.Monsters.Values)
        {
            var (hp, mp, atk, dfn, spd) = GameFormulas.MonsterStatsAtLevel(def, def.Level);
            Assert.Equal(def.Hp, hp);
            Assert.Equal(def.Mp, mp);
            Assert.Equal(def.Attack, atk);
            Assert.Equal(def.Defense, dfn);
            Assert.Equal(def.Speed, spd);
        }
    }

    [Fact]
    public void MonsterStatsAtLevel_MonotonicIncreasing()
    {
        var def = Config.Monsters["mob_slimewing"];
        int prevHp = 0, prevAtk = 0;
        for (int lv = 1; lv <= 30; lv++)
        {
            var (hp, _, atk, _, _) = GameFormulas.MonsterStatsAtLevel(def, lv);
            Assert.True(hp >= prevHp, $"hp 应随等级单调不减 (lv{lv})");
            Assert.True(atk >= prevAtk, $"atk 应随等级单调不减 (lv{lv})");
            prevHp = hp; prevAtk = atk;
        }
    }

    [Fact]
    public void MonsterStatsAtLevel_NegativeDeltaFloorsAtOne()
    {
        var def = Config.Monsters["mob_shadow_warden"]; // 基准14级
        var (hp, mp, atk, dfn, spd) = GameFormulas.MonsterStatsAtLevel(def, 1);
        Assert.True(hp >= 1 && atk >= 1 && dfn >= 1 && spd >= 1);
        Assert.True(mp >= 0);
        // 负Δ确实降数值
        Assert.True(hp < def.Hp && atk < def.Attack);
    }

    [Fact]
    public void MonsterRewardAtLevel_ScalesAndFloorsAtOne()
    {
        var def = Config.Monsters["mob_slimewing"]; // 基准2级
        var (expAnchor, goldAnchor) = GameFormulas.MonsterRewardAtLevel(def, def.Level);
        Assert.Equal(def.ExpReward, expAnchor);
        Assert.Equal(def.GoldReward, goldAnchor);

        var (expHigh, _) = GameFormulas.MonsterRewardAtLevel(def, def.Level + 10);
        Assert.True(expHigh > expAnchor);

        var (expLow, goldLow) = GameFormulas.MonsterRewardAtLevel(def, 1);
        Assert.True(expLow >= 1 && goldLow >= 1);
    }

    [Fact]
    public void RollEncounterTeamSize_StaysInConfiguredRange()
    {
        var cfg = Config.Encounters.Encounter;
        var rng = new Random(99);
        foreach (var entry in cfg.TeamSize)
            for (int i = 0; i < 200; i++)
            {
                int n = GameFormulas.RollEncounterTeamSize(cfg, entry.PartySize, rng);
                Assert.InRange(n, entry.Min, entry.Max);
            }
    }

    [Fact]
    public void RollRank_RespectsWeights()
    {
        var rng = new Random(123);
        var counts = new Dictionary<string, int>();
        const int n = 20000;
        for (int i = 0; i < n; i++)
        {
            var r = GameFormulas.RollRank(Config.Encounters.Ranks, rng);
            counts[r.Rank] = counts.GetValueOrDefault(r.Rank) + 1;
        }

        int totalWeight = Config.Encounters.Ranks.Sum(r => r.Weight);
        foreach (var rank in Config.Encounters.Ranks)
        {
            double expected = (double)rank.Weight / totalWeight;
            double actual = (double)counts.GetValueOrDefault(rank.Rank) / n;
            Assert.True(Math.Abs(actual - expected) < 0.02,
                $"{rank.Rank} 期望 {expected:P1} 实际 {actual:P1}");
        }
    }
}
