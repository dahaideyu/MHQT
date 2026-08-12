using Aetherwing.Core.Config;

namespace Aetherwing.Tests;

public class FashionTests
{
    private static readonly ConfigDatabase Config = TestConfig.Load();

    [Fact]
    public void Config_FashionsLoaded()
    {
        Assert.True(Config.Fashions.Count >= 3);
    }

    [Fact]
    public void Config_EveryFashionWellFormed()
    {
        foreach (var f in Config.Fashions.Values)
        {
            Assert.False(string.IsNullOrEmpty(f.Name));
            Assert.True(f.AppearanceId.StartsWith("app_fashion_"));
            Assert.True(f.Quality >= 1 && f.Quality <= 3);
            // 至少一项加成，且各项在 Demo 合理区间 [0, 0.2]
            double sum = f.Bonus.AttackPct + f.Bonus.DefensePct + f.Bonus.HpPct + f.Bonus.SpeedPct;
            Assert.True(sum > 0);
            Assert.True(f.Bonus.AttackPct is >= 0 and <= 0.2);
            Assert.True(f.Bonus.DefensePct is >= 0 and <= 0.2);
            Assert.True(f.Bonus.HpPct is >= 0 and <= 0.2);
            Assert.True(f.Bonus.SpeedPct is >= 0 and <= 0.2);
        }
    }

    [Fact]
    public void Config_FashionChestItemsValid()
    {
        var chests = Config.Items.Values.Where(i => i.ItemType == "fashion").ToList();
        Assert.True(chests.Count >= 3);
        foreach (var item in chests)
        {
            Assert.False(item.Effect.FashionId == null);
            Assert.True(Config.Fashions.ContainsKey(item.Effect.FashionId!));
        }
    }

    [Fact]
    public void Config_EveryFashionObtainable()
    {
        // 每件时装都有对应礼盒道具可解锁
        var grantable = Config.Items.Values
            .Where(i => i.Effect.FashionId != null)
            .Select(i => i.Effect.FashionId!)
            .ToHashSet();
        foreach (var f in Config.Fashions.Keys)
            Assert.True(grantable.Contains(f));
    }
}
