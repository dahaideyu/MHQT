using Aetherwing.Core.Config;
using Aetherwing.Core.Formulas;

namespace Aetherwing.Tests;

public class DungeonTests
{
    private static readonly ConfigDatabase Config = TestConfig.Load();

    // ── 配置表 ──

    [Fact]
    public void Config_ChaptersAndStagesLoaded()
    {
        Assert.True(Config.DungeonChapters.Count >= 2);
        Assert.True(Config.DungeonStages.Count >= 8);
    }

    [Fact]
    public void Config_FlattenedIndexMatchesChapters()
    {
        foreach (var ch in Config.DungeonChapters)
            foreach (var st in ch.Stages)
                Assert.True(ReferenceEquals(Config.DungeonStages[st.Id], st));
    }

    [Fact]
    public void Config_EveryChapterEndsWithBoss()
    {
        foreach (var ch in Config.DungeonChapters)
            Assert.True(ch.Stages[^1].IsBoss);
    }

    // ── 三星评价 ──

    [Fact]
    public void Stars_LossIsZero() =>
        Assert.Equal(0, GameFormulas.DungeonStars(false, false, 1, 10));

    [Fact]
    public void Stars_SlowWinWithDeathIsOne() =>
        Assert.Equal(1, GameFormulas.DungeonStars(true, true, 99, 10));

    [Fact]
    public void Stars_NoDeathAddsOne() =>
        Assert.Equal(2, GameFormulas.DungeonStars(true, false, 99, 10));

    [Fact]
    public void Stars_FastWinAddsOne() =>
        Assert.Equal(2, GameFormulas.DungeonStars(true, true, 10, 10));

    [Fact]
    public void Stars_PerfectClearIsThree() =>
        Assert.Equal(3, GameFormulas.DungeonStars(true, false, 10, 10));
}
