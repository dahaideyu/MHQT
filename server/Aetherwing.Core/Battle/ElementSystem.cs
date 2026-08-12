namespace Aetherwing.Core.Battle;

/// <summary>五行属性。None=无属性（天机门/蚀系），恒定不克不被克。</summary>
public enum Element { None, Metal, Wood, Water, Fire, Earth }

/// <summary>战斗单位三型（+宝宝）。数值倍率由 encounters.json ranks 配置。</summary>
public enum UnitRank { Normal, Elite, Variant, Baby }

/// <summary>
/// 五行克制系统。克制环单点定义：金→克→木→克→土→克→水→克→火→克→金。
/// 攻击方克制目标 ×1.2；被目标克制 ×0.8；无属性参战恒 ×1.0。
/// </summary>
public static class ElementSystem
{
    public const double StrongMultiplier = 1.2;
    public const double WeakMultiplier = 0.8;

    /// <summary>克制环：Beats[x] = x 所克制的属性。</summary>
    private static readonly Dictionary<Element, Element> BeatsRing = new()
    {
        [Element.Metal] = Element.Wood,
        [Element.Wood] = Element.Earth,
        [Element.Earth] = Element.Water,
        [Element.Water] = Element.Fire,
        [Element.Fire] = Element.Metal
    };

    public static bool Beats(Element attacker, Element defender) =>
        BeatsRing.TryGetValue(attacker, out var target) && target == defender;

    /// <summary>克制关系：1=攻击方克制目标(strong)，-1=攻击方被目标克制(weak)，0=无关系。</summary>
    public static int Relation(Element attacker, Element defender)
    {
        if (Beats(attacker, defender)) return 1;
        if (Beats(defender, attacker)) return -1;
        return 0;
    }

    public static double Multiplier(Element attacker, Element defender) => Relation(attacker, defender) switch
    {
        1 => StrongMultiplier,
        -1 => WeakMultiplier,
        _ => 1.0
    };

    /// <summary>配置表字符串 → 枚举（metal|wood|water|fire|earth|none，空/未知按 none）。</summary>
    public static Element Parse(string? s) => s?.ToLowerInvariant() switch
    {
        "metal" => Element.Metal,
        "wood" => Element.Wood,
        "water" => Element.Water,
        "fire" => Element.Fire,
        "earth" => Element.Earth,
        _ => Element.None
    };

    public static string ToConfigString(Element e) => e switch
    {
        Element.Metal => "metal",
        Element.Wood => "wood",
        Element.Water => "water",
        Element.Fire => "fire",
        Element.Earth => "earth",
        _ => "none"
    };

    /// <summary>合法的配置字符串集合（Validate 用）。</summary>
    public static readonly HashSet<string> ValidNames = new() { "metal", "wood", "water", "fire", "earth", "none" };

    /// <summary>中文名（客户端徽标/名字前缀用，服务端拼名也用得到）。</summary>
    public static string DisplayName(Element e) => e switch
    {
        Element.Metal => "金",
        Element.Wood => "木",
        Element.Water => "水",
        Element.Fire => "火",
        Element.Earth => "土",
        _ => "无"
    };

    /// <summary>变异换五行：从五行中随机 roll 一个与原属性不同的（原属性为 None 也会 roll 出五行之一）。</summary>
    public static Element RollDifferent(Element original, Random rng)
    {
        var pool = new[] { Element.Metal, Element.Wood, Element.Water, Element.Fire, Element.Earth }
            .Where(e => e != original).ToArray();
        return pool[rng.Next(pool.Length)];
    }
}
