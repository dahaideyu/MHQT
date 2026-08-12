using Aetherwing.Core.Battle;
using Aetherwing.Core.Config;
using Aetherwing.Core.Config.Defs;
using Aetherwing.Core.Formulas;
using Aetherwing.Data;
using Aetherwing.Data.Entities;
using Aetherwing.Shared.Dtos;
using Microsoft.Extensions.Caching.Memory;

namespace Aetherwing.Api.Services;

/// <summary>
/// 暗雷遇敌：客户端上报坐标，触发判定/队伍组成/三型/宝宝/奇遇全部服务端裁决。
/// 伪随机保底（miss 递增概率）+ 免战窗口 + 最小间隔节流 + 位置采样（防"原地/瞬移刷判定"）。
/// </summary>
public class EncounterService
{
    private readonly ConfigDatabase _config;
    private readonly BattleService _battle;
    private readonly QuestLogic _quests;
    private readonly IMemoryCache _cache;

    /// <summary>服务端认可的最大移动速度（m/s）。骑乘 4.5×1.5=6.75，留余量抗网络抖动/批量上报延迟。</summary>
    private const double MaxSpeedMps = 10.0;

    public EncounterService(ConfigDatabase config, BattleService battle, QuestLogic quests, IMemoryCache cache)
    {
        _config = config;
        _battle = battle;
        _quests = quests;
        _cache = cache;
    }

    /// <summary>
    /// AccumMeters=服务端裁定的"可信移动距离"累积（达到 checkIntervalMeters 才判定一次，
    /// 每次上报按 距离/耗时 与 MaxSpeedMps 取较小值入账——原地狂点或瞬移伪造坐标都攒不出可信距离）。
    /// LastMapId 变化（含首次进图/服务端重启后首个请求）视为新基准，不倒扣/不判定，只落位置。
    /// </summary>
    private record EncounterState(int MissCount, DateTime LastCheckAt, DateTime LastBattleAt,
        string? LastMapId, double LastX, double LastZ, DateTime LastPosAt, double AccumMeters);

    private string CacheKey(int characterId) => $"enc_{characterId}";

    private EncounterState GetState(int characterId) =>
        _cache.Get<EncounterState>(CacheKey(characterId))
        ?? new EncounterState(0, DateTime.MinValue, DateTime.MinValue, null, 0, 0, DateTime.MinValue, 0);

    private void SetState(int characterId, EncounterState state) =>
        _cache.Set(CacheKey(characterId), state, TimeSpan.FromHours(2));

    /// <summary>战斗结束（含明雷）后调用可重置免战窗；暗雷内部自动调。</summary>
    public void MarkBattleEnded(int characterId)
    {
        var s = GetState(characterId);
        SetState(characterId, s with { LastBattleAt = DateTime.UtcNow, MissCount = 0 });
    }

    public async Task<(int code, string msg, EncounterStepResult? result)> StepAsync(
        AetherwingDbContext db, Character character, EncounterStepRequest req)
    {
        var result = new EncounterStepResult { Triggered = false };

        // 顺带更新坐标（省一次 map/move）
        character.PosX = req.X;
        character.PosZ = req.Z;

        if (!_config.Maps.TryGetValue(character.CurrentMapId, out var map))
            return (1002, "当前地图不存在", null);
        if (map.MapType != "field" || map.Encounter is not { Enabled: true })
        {
            await db.SaveChangesAsync();
            return (0, "", result); // 安全区：只存坐标，不判定
        }

        var cfg = _config.Encounters.Encounter;
        var now = DateTime.UtcNow;
        var state = GetState(character.Id);

        // 位置采样：换图/首次请求只落新基准，不判定；否则按"距离/耗时"与 MaxSpeedMps 取较小值入账，
        // 原地狂点(distance≈0)或伪造瞬移坐标(超速部分被砍掉)都攒不出可信的 checkIntervalMeters
        bool freshBaseline = state.LastMapId != map.Id;
        double accum = state.AccumMeters;
        if (!freshBaseline)
        {
            double rawDist = Math.Sqrt(Math.Pow(req.X - state.LastX, 2) + Math.Pow(req.Z - state.LastZ, 2));
            double elapsedSec = Math.Max(0.01, (now - state.LastPosAt).TotalSeconds);
            double credited = Math.Min(rawDist, MaxSpeedMps * elapsedSec);
            accum += credited;
        }
        else
        {
            accum = 0;
        }
        var posState = state with { LastMapId = map.Id, LastX = req.X, LastZ = req.Z, LastPosAt = now, AccumMeters = accum };

        // 节流：位置采样不足一档 / 判定间隔过短 / 免战窗口内 → 只落基准，不判定（不计 miss）
        if (freshBaseline || accum < cfg.CheckIntervalMeters ||
            (now - state.LastCheckAt).TotalSeconds < cfg.MinCheckIntervalSec ||
            (now - state.LastBattleAt).TotalSeconds < cfg.PostBattleCooldownSec)
        {
            SetState(character.Id, posState);
            await db.SaveChangesAsync();
            return (0, "", result);
        }
        accum -= cfg.CheckIntervalMeters; // 消耗一档，允许多余距离结转下一档
        posState = posState with { AccumMeters = accum };

        // 伪随机保底：chance = base + miss × increment，clamp 到 max
        double chance = Math.Min(cfg.MaxChance,
            (cfg.BaseChance + state.MissCount * cfg.ChanceIncrementPerMiss) * map.Encounter.ChanceMult);
        var rng = new Random();
        if (rng.NextDouble() >= chance)
        {
            SetState(character.Id, posState with { MissCount = state.MissCount + 1, LastCheckAt = now });
            await db.SaveChangesAsync();
            return (0, "", result);
        }

        // ── 命中：先 roll 奇遇，再走常规暗雷 ──
        var adventure = RollAdventure(map.Id, rng);
        if (adventure is { Type: "quest", QuestId: not null })
        {
            var quest = _config.Quests[adventure.QuestId];
            var accepted = await _quests.AcceptQuestInternalAsync(db, character, quest.Id);
            SetState(character.Id, posState with { MissCount = 0, LastCheckAt = now });
            await db.SaveChangesAsync();
            result.Triggered = true;
            result.Kind = "adventure_quest";
            result.QuestId = accepted ? quest.Id : null;
            result.QuestName = accepted ? quest.Name : null;
            if (!accepted) result.Triggered = false; // 已接过 → 视为未触发，客户端无感
            return (0, "", result);
        }

        List<SpawnedMonster> spawns;
        string kind, label;
        double rewardMult = 1.0;
        if (adventure is { Type: "battle" })
        {
            var normal = MonsterSpawner.NormalRank(_config);
            spawns = adventure.Monsters
                .Select(id => _config.Monsters[id])
                .Select(def => new SpawnedMonster(def, RollLevel(def, map.Encounter, rng),
                    normal, false, ElementSystem.Parse(def.Element)))
                .ToList();
            rewardMult = adventure.RewardMult;
            kind = "adventure_battle";
            label = $"adventure:{adventure.Id}";
        }
        else
        {
            int partySize = 1 + (character.ActivePetId.HasValue ? 1 : 0);
            spawns = MonsterSpawner.RollTeam(_config, map.Encounter, partySize, rng);
            kind = "battle";
            label = $"encounter:{map.Id}";
        }

        // 交互式战斗：触发判定与建会话服务端原子完成（客户端丢弃会话=放弃战斗，无收益）
        var session = await _battle.StartInteractiveAsync(db, character, spawns, null, label, rewardMult);
        SetState(character.Id, posState with { MissCount = 0, LastCheckAt = now, LastBattleAt = DateTime.UtcNow });

        result.Triggered = true;
        result.Kind = kind;
        result.Session = session;
        return (0, "", result);
    }

    /// <summary>怪物等级 roll：在地图等级带内均匀 roll（配置负责合理性）。</summary>
    private static int RollLevel(MonsterDef def, MapEncounterDef enc, Random rng) =>
        rng.Next(enc.LevelMin, enc.LevelMax + 1);

    /// <summary>触发奇遇 roll：先 roll 总概率，再按权重挑一条本图可用的奇遇。无可用则 null。</summary>
    private AdventureDef? RollAdventure(string mapId, Random rng)
    {
        var e = _config.Encounters;
        if (e.Adventures.Count == 0) return null;
        if (rng.NextDouble() >= e.AdventureChance) return null;

        var eligible = e.Adventures
            .Where(a => a.Maps.Count == 0 || a.Maps.Contains(mapId))
            .ToList();
        if (eligible.Count == 0) return null;

        int total = eligible.Sum(a => a.Weight);
        int roll = rng.Next(total);
        foreach (var a in eligible)
        {
            roll -= a.Weight;
            if (roll < 0) return a;
        }
        return eligible[^1];
    }
}
