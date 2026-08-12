using Aetherwing.Core.Battle.Models;
using Aetherwing.Core.Config;
using Aetherwing.Core.Config.Defs;
using Aetherwing.Core.Formulas;

namespace Aetherwing.Core.Battle;

/// <summary>
/// 运行时生成的敌方单位：模板 × 等级 × 三型 × 宝宝 × 五行（变异可换）。
/// 明雷（静态组）/暗雷（动态 roll）/秘境三入口统一折算成 SpawnedMonster 列表进结算管线。
/// </summary>
public record SpawnedMonster(MonsterDef Def, int Level, RankDef Rank, bool IsBaby, Element Element);

/// <summary>敌方队伍生成器（纯函数，无 DB 依赖，可单测）。</summary>
public static class MonsterSpawner
{
    // 速度→追加行动机制上线后，玩家方因普遍更快而整体变强；等比上调怪物 HP/攻击以恢复挑战度与战斗节奏。
    // 集中常量便于后续调平衡（仅作用于 BuildTeam 生成端，不污染 GameFormulas 的纯等级缩放语义/单测）。
    public const double GlobalHpMult = 1.2;
    public const double GlobalAtkMult = 1.10;
    /// <summary>三型表里的"普通"，明雷/秘境静态组默认使用。</summary>
    public static RankDef NormalRank(ConfigDatabase config) =>
        config.Encounters.Ranks.FirstOrDefault(r => r.Rank == "normal") ?? new RankDef();

    /// <summary>静态怪物ID列表 → 基准等级普通型 spawn 列表（旧 groupId 契约的适配）。</summary>
    public static List<SpawnedMonster> FromMonsterIds(ConfigDatabase config, IReadOnlyList<string> monsterIds)
    {
        var normal = NormalRank(config);
        return monsterIds
            .Select(id => config.Monsters[id])
            .Select(def => new SpawnedMonster(def, def.Level, normal, false, ElementSystem.Parse(def.Element)))
            .ToList();
    }

    /// <summary>按 spawn 列表组建战斗单位：等级缩放 → 三型/宝宝倍率 → 注入五行/型/等级 → 名字拼前缀。</summary>
    public static List<BattleUnit> BuildTeam(ConfigDatabase config, IReadOnlyList<SpawnedMonster> spawns)
    {
        var baby = config.Encounters.Baby;
        var team = new List<BattleUnit>();
        for (int i = 0; i < spawns.Count; i++)
        {
            var s = spawns[i];
            var (hp, mp, atk, def, spd) = GameFormulas.MonsterStatsAtLevel(s.Def, s.Level);

            double hpMult, atkMult, defMult, spdMult;
            UnitRank rank;
            string name;
            if (s.IsBaby)
            {
                hpMult = atkMult = defMult = spdMult = baby.StatMult;
                rank = UnitRank.Baby;
                name = $"{s.Def.Name}宝宝";
            }
            else
            {
                hpMult = s.Rank.StatMult.Hp;
                atkMult = s.Rank.StatMult.Atk;
                defMult = s.Rank.StatMult.Def;
                spdMult = s.Rank.StatMult.Spd;
                rank = s.Rank.Rank switch
                {
                    "elite" => UnitRank.Elite,
                    "variant" => UnitRank.Variant,
                    _ => UnitRank.Normal
                };
                name = s.Rank.NamePrefix + s.Def.Name;
            }

            int finalHp = Math.Max(1, (int)Math.Round(hp * hpMult * GlobalHpMult));
            team.Add(new BattleUnit
            {
                UnitId = $"m_{i}",
                Name = name,
                Kind = UnitKind.Monster,
                Team = 1,
                AppearanceId = s.Def.AppearanceId,
                Hp = finalHp, MaxHp = finalHp,
                Mp = mp, MaxMp = mp,
                BaseAttack = Math.Max(1, (int)Math.Round(atk * atkMult * GlobalAtkMult)),
                BaseDefense = Math.Max(1, (int)Math.Round(def * defMult)),
                BaseSpeed = Math.Max(1, (int)Math.Round(spd * spdMult)),
                BaseCritRate = s.Def.CritRate, CritDamage = s.Def.CritDamage,
                SkillIds = new List<string>(s.Def.Skills),
                Element = s.Element,
                Rank = rank,
                Level = s.Level
            });
        }
        return team;
    }

    /// <summary>单只怪的经验/金币奖励（等级缩放 × 三型/宝宝奖励倍率）。</summary>
    public static (long exp, long gold) SpawnReward(ConfigDatabase config, SpawnedMonster s)
    {
        var (exp, gold) = GameFormulas.MonsterRewardAtLevel(s.Def, s.Level);
        double expMult = s.IsBaby ? config.Encounters.Baby.RewardMult : s.Rank.RewardMult.Exp;
        double goldMult = s.IsBaby ? config.Encounters.Baby.RewardMult : s.Rank.RewardMult.Gold;
        return (Math.Max(1, (long)Math.Round(exp * expMult)), Math.Max(1, (long)Math.Round(gold * goldMult)));
    }

    /// <summary>
    /// 常规暗雷组队：队伍规模 roll → 逐只 roll 怪/等级/三型（变异换五行）→ 宝宝替换（每场≤maxPerBattle）。
    /// </summary>
    public static List<SpawnedMonster> RollTeam(ConfigDatabase config, MapEncounterDef enc, int partySize, Random rng)
    {
        var e = config.Encounters;
        int count = GameFormulas.RollEncounterTeamSize(e.Encounter, partySize, rng);
        var normal = NormalRank(config);

        var spawns = new List<SpawnedMonster>();
        for (int i = 0; i < count; i++)
        {
            var def = config.Monsters[enc.Monsters[rng.Next(enc.Monsters.Count)]];
            int level = rng.Next(enc.LevelMin, enc.LevelMax + 1);
            var rank = GameFormulas.RollRank(e.Ranks, rng);
            var element = ElementSystem.Parse(def.Element);
            if (rank.Rank == "variant")
                element = ElementSystem.RollDifferent(element, rng); // 变异换五行
            spawns.Add(new SpawnedMonster(def, level, rank, false, element));
        }

        // 宝宝：每场一次 roll，命中则替换一只可出宝宝的怪（等级=带内最低、普通型）
        int babyBudget = e.Baby.MaxPerBattle;
        if (babyBudget > 0 && rng.NextDouble() < e.Baby.Chance)
        {
            var candidates = Enumerable.Range(0, spawns.Count)
                .Where(i => spawns[i].Def.BabyPetId != null).ToList();
            if (candidates.Count > 0)
            {
                int idx = candidates[rng.Next(candidates.Count)];
                var def = spawns[idx].Def;
                spawns[idx] = new SpawnedMonster(def, enc.LevelMin, normal, true, ElementSystem.Parse(def.Element));
            }
            else
            {
                // 队伍里没有可出宝宝的怪 → 从本图怪池挑一只可出宝宝的替换末位
                var babyDefs = enc.Monsters.Select(m => config.Monsters[m])
                    .Where(d => d.BabyPetId != null).ToList();
                if (babyDefs.Count > 0)
                {
                    var def = babyDefs[rng.Next(babyDefs.Count)];
                    spawns[^1] = new SpawnedMonster(def, enc.LevelMin, normal, true, ElementSystem.Parse(def.Element));
                }
            }
        }

        return spawns;
    }
}
