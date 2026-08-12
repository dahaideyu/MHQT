using Aetherwing.Core.Battle;

namespace Aetherwing.Tests;

/// <summary>五行克制矩阵全查：金→木→土→水→火→金，无属性恒中性。</summary>
public class ElementSystemTests
{
    private static readonly Element[] All =
        { Element.None, Element.Metal, Element.Wood, Element.Water, Element.Fire, Element.Earth };

    private static readonly (Element atk, Element def)[] StrongPairs =
    {
        (Element.Metal, Element.Wood),
        (Element.Wood, Element.Earth),
        (Element.Earth, Element.Water),
        (Element.Water, Element.Fire),
        (Element.Fire, Element.Metal)
    };

    [Fact]
    public void Matrix_FullCheck()
    {
        foreach (var a in All)
        foreach (var d in All)
        {
            double expected = 1.0;
            if (StrongPairs.Any(p => p.atk == a && p.def == d)) expected = 1.2;
            else if (StrongPairs.Any(p => p.atk == d && p.def == a)) expected = 0.8;
            Assert.Equal(expected, ElementSystem.Multiplier(a, d));
        }
    }

    [Fact]
    public void None_IsAlwaysNeutral()
    {
        foreach (var e in All)
        {
            Assert.Equal(1.0, ElementSystem.Multiplier(Element.None, e));
            Assert.Equal(1.0, ElementSystem.Multiplier(e, Element.None));
            Assert.Equal(0, ElementSystem.Relation(Element.None, e));
        }
    }

    [Fact]
    public void Relation_IsAntiSymmetricOnRing()
    {
        foreach (var (a, d) in StrongPairs)
        {
            Assert.Equal(1, ElementSystem.Relation(a, d));
            Assert.Equal(-1, ElementSystem.Relation(d, a));
        }
    }

    [Fact]
    public void Parse_RoundTripsAllNames()
    {
        foreach (var e in All)
            Assert.Equal(e, ElementSystem.Parse(ElementSystem.ToConfigString(e)));
        Assert.Equal(Element.None, ElementSystem.Parse(null));
        Assert.Equal(Element.None, ElementSystem.Parse("bogus"));
    }

    [Fact]
    public void RollDifferent_NeverReturnsOriginalOrNone()
    {
        var rng = new Random(7);
        foreach (var e in All)
            for (int i = 0; i < 50; i++)
            {
                var rolled = ElementSystem.RollDifferent(e, rng);
                Assert.NotEqual(e, rolled);
                Assert.NotEqual(Element.None, rolled);
            }
    }
}
