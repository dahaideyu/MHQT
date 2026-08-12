using Aetherwing.Core.Battle;
using Aetherwing.Core.Battle.Models;
using Aetherwing.Core.Config;
using Aetherwing.Core.Config.Defs;
using Aetherwing.Core.Formulas;

namespace Aetherwing.Tests;

/// <summary>
/// 阶段4.1 平衡模拟：12 角色 × 全部野外暗雷图，各跑 N 场纯 BattleEngine 模拟，统计胜率/回合数。
/// 两种模式对照：①单人出战（隔离"角色自身技能/属性"这一个变量，但会系统性放大治疗/护盾/召唤等
/// 辅助向角色的劣势——她们的技能设计是"保队友"，单人时基本是无效回合）；②带通用宠物出战（更贴近
/// 真实玩法的 partySize=2，用于判断辅助向角色"有队友可保护"时胜率是否回归正常）。
/// 目的是发现结构性问题（0 胜率=技能/属性没生效）与相对失衡，不是给出最终数值——
/// 具体数值调整仍需人工按报告结果改 classes.json/skills.json。
/// </summary>
public class BalanceSimTests
{
    private static readonly ConfigDatabase Config = TestConfig.Load();
    private const int BattlesPerCombo = 50;
    private const string GenericPetId = "pet_windchick"; // SeedData 演示账号出战宠，全角色可得，作为统一对照

    [Fact]
    public void FieldEncounter_WinRateByCharacterAndMap_Solo()
    {
        var rows = RunMatrix(withPet: false);
        PrintReport("单人出战（partySize=1）", rows);

        // 结构性健壮性检查：任何角色不应在全部地图上 0 胜率——那不是"数值弱"而是技能/属性根本没生效
        foreach (var group in rows.GroupBy(r => r.CharId))
        {
            double overall = group.Average(r => r.WinRate);
            Assert.True(overall > 0,
                $"{group.Key} 在所有野外图暗雷模拟中全负(0%), 疑似结构性bug（技能列表/属性未生效），而非数值偏弱");
        }
    }

    [Fact]
    public void FieldEncounter_WinRateByCharacterAndMap_WithPet()
    {
        var rows = RunMatrix(withPet: true);
        PrintReport("带通用宠物出战（partySize=2，宠=" + GenericPetId + "）", rows);

        foreach (var group in rows.GroupBy(r => r.CharId))
        {
            double overall = group.Average(r => r.WinRate);
            Assert.True(overall > 0,
                $"{group.Key} 带宠出战仍在所有野外图暗雷模拟中全负(0%), 疑似结构性bug（技能列表/属性未生效）");
        }
    }

    private static List<Row> RunMatrix(bool withPet)
    {
        var fieldMaps = Config.Maps.Values
            .Where(m => m.MapType == "field" && m.Encounter is { Enabled: true })
            .OrderBy(m => m.MinLevel)
            .ToList();
        Assert.True(fieldMaps.Count > 0, "未找到任何启用暗雷的野外地图");

        var petDef = withPet ? Config.Pets[GenericPetId] : null;
        int partySize = withPet ? 2 : 1;

        var rows = new List<Row>();
        foreach (var cls in Config.Classes.Values.OrderBy(c => c.Id))
        {
            var element = ResolveElement(cls);
            foreach (var map in fieldMaps)
            {
                var enc = map.Encounter!;
                int level = Math.Max(1, (enc.LevelMin + enc.LevelMax) / 2);
                var teamRng = new Random(HashCode.Combine(cls.Id, map.Id, withPet));
                int wins = 0;
                long totalTurns = 0;
                for (int i = 0; i < BattlesPerCombo; i++)
                {
                    var spawns = MonsterSpawner.RollTeam(Config, enc, partySize, teamRng);
                    var team0 = new List<BattleUnit> { BuildPlayerUnit(cls, element, level) };
                    if (petDef != null) team0.Add(BuildPetUnit(petDef, level));
                    var team1 = MonsterSpawner.BuildTeam(Config, spawns);
                    int seed = HashCode.Combine(cls.Id, map.Id, i, withPet);
                    var report = new BattleEngine(Config, team0, team1, seed).Simulate();
                    if (report.Result == 1) wins++;
                    totalTurns += report.Turns;
                }
                rows.Add(new Row(cls.Id, cls.Name, cls.SectId, map.Id, level,
                    (double)wins / BattlesPerCombo, (double)totalTurns / BattlesPerCombo));
            }
        }
        return rows;
    }

    private static BattleUnit BuildPlayerUnit(ClassDef cls, Element element, int level)
    {
        var (hp, mp, atk, def, spd) = GameFormulas.CharacterBaseStats(cls, level);
        var skillIds = Config.Skills.Values
            .Where(s => s.ClassId == cls.Id && s.LearnLevel <= level)
            .Select(s => s.Id)
            .ToList();
        return new BattleUnit
        {
            UnitId = "c_sim",
            Name = cls.Name,
            Kind = UnitKind.Character,
            Team = 0,
            AppearanceId = cls.AppearanceId,
            Hp = hp, MaxHp = hp,
            Mp = mp, MaxMp = mp,
            BaseAttack = atk, BaseDefense = def, BaseSpeed = spd,
            BaseCritRate = cls.CritRate, CritDamage = cls.CritDamage,
            SkillIds = skillIds,
            Element = element,
            Level = level
        };
    }

    /// <summary>统一对照宠物：资质/成长率固定取量表中点（0.5~1.5→1.0，0.8~1.2→1.0），代表"养得中规中矩"的宠物。</summary>
    private static BattleUnit BuildPetUnit(PetDef def, int level)
    {
        const double aptitude = 1.0, growth = 1.0;
        int maxHp = GameFormulas.PetMaxHp(def, aptitude, level, growth);
        int maxMp = GameFormulas.PetMaxMp(def, level);
        int skillCount = Math.Min(def.SkillPool.Count, 1 + level / 10);
        return new BattleUnit
        {
            UnitId = "p_sim",
            Name = def.Name,
            Kind = UnitKind.Pet,
            Team = 0,
            AppearanceId = def.AppearanceId,
            Hp = maxHp, MaxHp = maxHp,
            Mp = maxMp, MaxMp = maxMp,
            BaseAttack = GameFormulas.PetAttack(def, aptitude, level, growth),
            BaseDefense = GameFormulas.PetDefense(def, aptitude, level, growth),
            BaseSpeed = GameFormulas.PetSpeed(def, aptitude, level, growth),
            SkillIds = def.SkillPool.Take(skillCount).ToList(),
            Loyalty = 100,
            Element = ElementSystem.Parse(def.Element),
            Level = level
        };
    }

    private static Element ResolveElement(ClassDef cls) =>
        cls.SectId != "" && Config.Sects.TryGetValue(cls.SectId, out var sect)
            ? ElementSystem.Parse(sect.Element)
            : Element.None;

    private static void PrintReport(string modeLabel, List<Row> rows)
    {
        Console.WriteLine();
        Console.WriteLine($"── 阶段4.1 平衡模拟报告 [{modeLabel}]（每格 {BattlesPerCombo} 场）──");

        Console.WriteLine();
        Console.WriteLine("按角色汇总（全部野外图均值，按胜率升序=最弱在前）：");
        Console.WriteLine($"{"角色",-14}{"门派",-10}{"均胜率",8}{"最低",8}{"最高",8}{"均回合",8}");
        foreach (var g in rows.GroupBy(r => (r.CharId, r.CharName, r.SectId)).OrderBy(g => g.Average(r => r.WinRate)))
        {
            double avg = g.Average(r => r.WinRate);
            double min = g.Min(r => r.WinRate);
            double max = g.Max(r => r.WinRate);
            double turns = g.Average(r => r.AvgTurns);
            Console.WriteLine($"{g.Key.CharName,-14}{g.Key.SectId,-10}{avg,7:P0} {min,7:P0} {max,7:P0} {turns,7:F1}");
        }

        Console.WriteLine();
        Console.WriteLine("按门派汇总：");
        foreach (var g in rows.GroupBy(r => r.SectId).OrderBy(g => g.Average(r => r.WinRate)))
        {
            double avg = g.Average(r => r.WinRate);
            double turns = g.Average(r => r.AvgTurns);
            Console.WriteLine($"  {g.Key,-10}均胜率 {avg,7:P0}  均回合 {turns,7:F1}");
        }

        // 按地图汇总：同一张图对全部 12 角色的均值，用来区分"这个角色弱"和"这张图整体超模"
        Console.WriteLine();
        Console.WriteLine("按地图汇总（全部角色均值，按胜率升序=最难在前）：");
        Console.WriteLine($"{"地图",-16}{"Lv",5}{"均胜率",8}{"最低",8}{"最高",8}{"均回合",8}{"异常格",7}");
        foreach (var g in rows.GroupBy(r => (r.MapId, r.Level)).OrderBy(g => g.Average(r => r.WinRate)))
        {
            double avg = g.Average(r => r.WinRate);
            double min = g.Min(r => r.WinRate);
            double max = g.Max(r => r.WinRate);
            double turns = g.Average(r => r.AvgTurns);
            int bad = g.Count(IsOutlier);
            Console.WriteLine($"{g.Key.MapId,-16}{g.Key.Level,5}{avg,7:P0} {min,7:P0} {max,7:P0} {turns,7:F1} {bad,6}");
        }

        var outliers = rows.Where(IsOutlier).ToList();
        Console.WriteLine();
        Console.WriteLine($"异常格（胜率<45%或>98%，或均回合>=27，超时判负风险）：{outliers.Count} 个");
        foreach (var r in outliers.OrderBy(r => r.WinRate))
            Console.WriteLine($"  {r.CharName}({r.SectId}) @ {r.MapId} Lv{r.Level}: 胜率 {r.WinRate:P0}, 均回合 {r.AvgTurns:F1}");
    }

    private static bool IsOutlier(Row r) => r.WinRate < 0.45 || r.WinRate > 0.98 || r.AvgTurns >= 27;

    private record Row(string CharId, string CharName, string SectId, string MapId, int Level, double WinRate, double AvgTurns);
}
