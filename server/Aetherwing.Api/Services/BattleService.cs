using System.Text.Json;
using Aetherwing.Core.Battle;
using Aetherwing.Core.Battle.Models;
using Aetherwing.Core.Config;
using Aetherwing.Core.Config.Defs;
using Aetherwing.Core.Formulas;
using Aetherwing.Data;
using Aetherwing.Data.Entities;
using Aetherwing.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Api.Services;

/// <summary>战斗全流程：组队 → 模拟 → 奖励结算 → 任务钩子 → 落库。</summary>
public class BattleService
{
    internal static readonly JsonSerializerOptions ReportJsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ConfigDatabase _config;
    private readonly CharacterLogic _characterLogic;
    private readonly PetLogic _petLogic;
    private readonly InventoryLogic _inventory;
    private readonly QuestLogic _quests;
    private readonly BattleSessionService _sessions;

    public BattleService(ConfigDatabase config, CharacterLogic characterLogic,
        PetLogic petLogic, InventoryLogic inventory, QuestLogic quests, BattleSessionService sessions)
    {
        _config = config;
        _characterLogic = characterLogic;
        _petLogic = petLogic;
        _inventory = inventory;
        _quests = quests;
        _sessions = sessions;
    }

    /// <summary>三型表里的"普通"，明雷/秘境静态组默认使用。</summary>
    public RankDef NormalRank => MonsterSpawner.NormalRank(_config);

    /// <summary>组建我方队伍：角色（含变身修正）+ 出战宠。野外战斗与秘境共用。</summary>
    public async Task<(List<BattleUnit> Team, BattleUnit Player, Pet? ActivePet, CharacterStats Stats)>
        BuildPlayerTeamAsync(AetherwingDbContext db, Character character)
    {
        var stats = await db.CharacterStats.SingleAsync(s => s.CharacterId == character.Id);
        var skillIds = await db.CharacterSkills
            .Where(s => s.CharacterId == character.Id)
            .Select(s => s.SkillDefId)
            .ToListAsync();

        var team = new List<BattleUnit>();
        var playerUnit = new BattleUnit
        {
            UnitId = $"c_{character.Id}",
            Name = character.Name,
            Kind = UnitKind.Character,
            Team = 0,
            AppearanceId = _characterLogic.ResolveBaseAppearance(character),
            Hp = stats.Hp, MaxHp = stats.MaxHp,
            Mp = stats.Mp, MaxMp = stats.MaxMp,
            BaseAttack = stats.Attack, BaseDefense = stats.Defense, BaseSpeed = stats.Speed,
            BaseCritRate = stats.CritRate, CritDamage = stats.CritDamage,
            SkillIds = new List<string>(skillIds),
            Element = ResolveClassElement(character.ClassId),
            Level = character.Level
        };

        // 地图变身带入战斗（惰性过期检查后）
        if (_characterLogic.CheckMorphValid(character) && character.ActiveMorphId != null)
            BattleEngine.ApplyMorph(playerUnit, _config.Morphs[character.ActiveMorphId]);

        team.Add(playerUnit);

        Pet? activePet = null;
        if (character.ActivePetId.HasValue)
        {
            activePet = await db.Pets.SingleOrDefaultAsync(
                p => p.Id == character.ActivePetId.Value && p.CharacterId == character.Id);
            if (activePet != null)
            {
                var petStats = _petLogic.GetStats(activePet);
                var petDef = _config.Pets[activePet.PetDefId];
                team.Add(new BattleUnit
                {
                    UnitId = $"p_{activePet.Id}",
                    Name = activePet.Nickname,
                    Kind = UnitKind.Pet,
                    Team = 0,
                    AppearanceId = petDef.AppearanceId,
                    Hp = petStats.MaxHp, MaxHp = petStats.MaxHp,
                    Mp = petStats.MaxMp, MaxMp = petStats.MaxMp,
                    BaseAttack = petStats.Attack, BaseDefense = petStats.Defense, BaseSpeed = petStats.Speed,
                    BaseCritRate = petStats.CritRate, CritDamage = petStats.CritDamage,
                    SkillIds = _petLogic.GetSkillIds(activePet),
                    Loyalty = activePet.Loyalty,
                    Element = ElementSystem.Parse(petDef.Element),
                    Level = activePet.Level
                });
            }
        }

        return (team, playerUnit, activePet, stats);
    }

    /// <summary>角色五行 = 所属门派五行（旧数据无门派 → 无属性）。</summary>
    public Element ResolveClassElement(string classId)
    {
        if (_config.Classes.TryGetValue(classId, out var cls) &&
            cls.SectId != "" && _config.Sects.TryGetValue(cls.SectId, out var sect))
            return ElementSystem.Parse(sect.Element);
        return Element.None;
    }

    /// <summary>按怪物ID列表组建敌方队伍（薄包装：基准等级+普通型，秘境/明雷旧契约不变）。</summary>
    public List<BattleUnit> BuildMonsterTeam(IReadOnlyList<string> monsterIds) =>
        MonsterSpawner.BuildTeam(_config, MonsterSpawner.FromMonsterIds(_config, monsterIds));

    /// <summary>明雷入口：静态怪物组（旧契约 groupId 不变）。fieldRankRoll 开启时逐只 roll 三型（不出宝宝）。</summary>
    public async Task<BattleResultDto> StartBattleAsync(AetherwingDbContext db, Character character, string enemyGroupId)
    {
        var group = _config.MonsterGroups[enemyGroupId];
        return await ResolveBattleAsync(db, character, RollGroupSpawns(group), group.Drops, enemyGroupId);
    }

    /// <summary>明雷交互入口：同一 roll 规则，但创建逐回合指令会话。</summary>
    public async Task<BattleSessionDto> StartBattleInteractiveAsync(AetherwingDbContext db, Character character, string enemyGroupId)
    {
        var group = _config.MonsterGroups[enemyGroupId];
        return await StartInteractiveAsync(db, character, RollGroupSpawns(group), group.Drops, enemyGroupId);
    }

    private List<SpawnedMonster> RollGroupSpawns(MonsterGroupDef group)
    {
        var spawns = MonsterSpawner.FromMonsterIds(_config, group.Members);

        if (_config.Encounters.FieldRankRoll)
        {
            var rng = new Random();
            for (int i = 0; i < spawns.Count; i++)
            {
                var rank = GameFormulas.RollRank(_config.Encounters.Ranks, rng);
                var element = spawns[i].Element;
                if (rank.Rank == "variant")
                    element = ElementSystem.RollDifferent(element, rng); // 变异换五行
                spawns[i] = spawns[i] with { Rank = rank, Element = element };
            }
        }

        return spawns;
    }

    /// <summary>
    /// 通用结算管线（明雷/暗雷/奇遇共用）：模拟 → 按实际生成单位求和奖励 → 组掉落 + 单怪掉落 →
    /// 任务钩子 → 宝宝捕捉资格 → 落库。rewardMult 供奇遇加成。
    /// </summary>
    public async Task<BattleResultDto> ResolveBattleAsync(AetherwingDbContext db, Character character,
        List<SpawnedMonster> spawns, IReadOnlyList<DropDef>? groupDrops, string enemyLabel, double rewardMult = 1.0)
    {
        var (team0, playerUnit, activePet, stats) = await BuildPlayerTeamAsync(db, character);
        var team1 = MonsterSpawner.BuildTeam(_config, spawns);

        // ── 模拟 ──
        var engine = new BattleEngine(_config, team0, team1);
        var report = engine.Simulate();

        return await SettleBattleAsync(db, character, stats, playerUnit, activePet,
            report, spawns, groupDrops, enemyLabel, rewardMult);
    }

    /// <summary>
    /// 战后结算（一次性与交互式共用）：状态回写 → 奖励 → 掉落 → 任务钩子 → 捕捉资格 → 落库。
    /// </summary>
    private async Task<BattleResultDto> SettleBattleAsync(AetherwingDbContext db, Character character,
        CharacterStats stats, BattleUnit playerUnit, Pet? activePet, BattleReport report,
        List<SpawnedMonster> spawns, IReadOnlyList<DropDef>? groupDrops, string enemyLabel, double rewardMult)
    {
        bool victory = report.Result == 1;

        // ── 战后状态回写 ──
        stats.Hp = Math.Max(1, playerUnit.Hp);
        stats.Mp = playerUnit.Mp;

        var result = new BattleResultDto
        {
            ReportJson = JsonSerializer.Serialize(report, ReportJsonOpts),
            Result = report.Result
        };

        if (victory)
        {
            long expSum = 0, goldSum = 0;
            foreach (var s in spawns)
            {
                var (exp, gold) = MonsterSpawner.SpawnReward(_config, s);
                expSum += exp;
                goldSum += gold;
            }

            var reward = new BattleRewardDto
            {
                Exp = Math.Max(1, (long)Math.Round(expSum * rewardMult)),
                Gold = Math.Max(1, (long)Math.Round(goldSum * rewardMult))
            };

            character.Gold += reward.Gold;
            reward.LeveledUp = _characterLogic.GainExp(character, stats, reward.Exp);
            reward.NewLevel = character.Level;

            if (activePet != null)
            {
                reward.PetExp = GameFormulas.PetBattleExp(reward.Exp);
                reward.PetLeveledUp = _petLogic.GainExp(activePet, reward.PetExp);
            }

            // 掉落：静态组掉落（明雷/秘境）+ 单怪掉落（暗雷动态队伍）
            var rng = new Random(report.Seed ^ 0x5f3759df);
            if (groupDrops != null)
            {
                foreach (var drop in groupDrops)
                {
                    if (rng.NextDouble() >= drop.Chance) continue;
                    int qty = rng.Next(drop.Min, drop.Max + 1);
                    int added = await _inventory.AddItemAsync(db, character.Id, drop.ItemId, qty);
                    if (added > 0)
                        reward.Items.Add(new RewardItemDto { ItemId = drop.ItemId, Quantity = added });
                }
            }
            foreach (var s in spawns)
            {
                double dropMult = s.IsBaby ? _config.Encounters.Baby.RewardMult : s.Rank.RewardMult.Drop;
                foreach (var drop in s.Def.Drops)
                {
                    if (rng.NextDouble() >= Math.Clamp(drop.Chance * dropMult, 0, 1)) continue;
                    int qty = rng.Next(drop.Min, drop.Max + 1);
                    int added = await _inventory.AddItemAsync(db, character.Id, drop.ItemId, qty);
                    if (added > 0)
                        reward.Items.Add(new RewardItemDto { ItemId = drop.ItemId, Quantity = added });
                }
            }

            result.Reward = reward;

            // 任务钩子：击杀（按实际生成单位）+ 收集
            var killedIds = spawns.Select(s => s.Def.Id).ToList();
            result.QuestUpdates.AddRange(await _quests.OnMonstersKilledAsync(db, character.Id, killedIds));
            result.QuestUpdates.AddRange(await _quests.RefreshCollectQuestsAsync(db, character.Id));

            // 宝宝捕捉资格：胜利即获资格 → 结算弹窗【捕捉/放弃】
            var babySpawn = spawns.FirstOrDefault(s => s.IsBaby && s.Def.BabyPetId != null);
            if (babySpawn != null)
            {
                var capture = new PendingCapture
                {
                    CharacterId = character.Id,
                    PetDefId = babySpawn.Def.BabyPetId!,
                    MonsterDefId = babySpawn.Def.Id,
                    CreatedAt = DateTime.UtcNow
                };
                db.PendingCaptures.Add(capture);
                await db.SaveChangesAsync(); // 拿 capture.Id
                result.CaptureOffer = new CaptureOfferDto
                {
                    CaptureId = capture.Id,
                    PetDefId = capture.PetDefId,
                    PetName = _config.Pets[capture.PetDefId].Name,
                    MonsterName = $"{babySpawn.Def.Name}宝宝"
                };
            }
        }
        else if (activePet != null && !report.Fled)
        {
            // 逃跑不算战败：不发奖励，也不扣宠物忠诚
            activePet.Loyalty = Math.Max(0, activePet.Loyalty - 5);
        }

        db.BattleLogs.Add(new BattleLog
        {
            CharacterId = character.Id,
            MapId = character.CurrentMapId,
            EnemyGroupId = enemyLabel,
            Result = report.Result,
            Turns = report.Turns,
            ReportJson = result.ReportJson,
            RewardJson = result.Reward != null ? JsonSerializer.Serialize(result.Reward, ReportJsonOpts) : "{}",
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        return result;
    }

    // ───────────── 交互式战斗（逐回合指令） ─────────────

    /// <summary>
    /// 通用交互入口（明雷/暗雷共用）：组队 → 建会话 → 推进到首个决策点。
    /// 极端情况下（玩家方未及行动即全灭）战斗直接结束并当场结算。
    /// </summary>
    public async Task<BattleSessionDto> StartInteractiveAsync(AetherwingDbContext db, Character character,
        List<SpawnedMonster> spawns, IReadOnlyList<DropDef>? groupDrops, string enemyLabel, double rewardMult = 1.0)
    {
        var (team0, playerUnit, activePet, _) = await BuildPlayerTeamAsync(db, character);
        playerUnit.IsPlayerControlled = true;
        // 出战宠物同样交给玩家指挥：引擎会在轮到它时再暂停一次（忠诚过低发呆的分支在更早处理，不会误等指令）。
        // 召唤物不给操控——它是技能的产物，寿命短且可能一回合出现多个，交由 AI 更顺手。
        foreach (var u in team0.Where(u => u.Kind == UnitKind.Pet))
            u.IsPlayerControlled = true;
        var team1 = MonsterSpawner.BuildTeam(_config, spawns);
        var engine = new BattleEngine(_config, team0, team1);

        var session = _sessions.Create(new BattleSession
        {
            CharacterId = character.Id,
            Engine = engine,
            Spawns = spawns,
            GroupDrops = groupDrops,
            EnemyLabel = enemyLabel,
            RewardMult = rewardMult,
            PlayerUnitId = playerUnit.UnitId,
            ActivePetId = activePet?.Id
        });

        bool awaiting = engine.RunUntilInputOrEnd();
        return new BattleSessionDto
        {
            BattleId = session.BattleId,
            InitialUnitsJson = JsonSerializer.Serialize(engine.Report.InitialUnits, ReportJsonOpts),
            Segment = await BuildSegmentAsync(db, character, session, awaiting)
        };
    }

    /// <summary>玩家指令 → 推进到下个决策点或战斗结束。返回 (错误码, 错误文案, 增量段)。</summary>
    public async Task<(int Code, string? Msg, BattleSegmentDto? Segment)> ActAsync(
        AetherwingDbContext db, Character character, BattleActRequest req)
    {
        var session = _sessions.Get(character.Id, req.BattleId);
        if (session == null)
            return (ErrorCodes.BattleSessionNotFound, "战斗已结束或已过期", null);

        var engine = session.Engine;
        if (!engine.AwaitingInput)
            return (ErrorCodes.BattleInvalidAction, "当前不在等待指令状态", null);

        if (req.Flee)
        {
            var (ok, err, _) = engine.TrySubmitFleeAction();
            if (!ok)
                return (ErrorCodes.BattleInvalidAction, err ?? "指令无效", null);
        }
        else if (!string.IsNullOrEmpty(req.ItemId))
        {
            var (code, msg) = await UseBattleItemAsync(db, character, engine, req.ItemId!, req.TargetId);
            if (code != 0)
                return (code, msg, null);
        }
        else if (req.Auto)
        {
            engine.SubmitAutoAction();
        }
        else
        {
            var (ok, err) = engine.TrySubmitPlayerAction(req.SkillId, req.TargetId);
            if (!ok)
                return (ErrorCodes.BattleInvalidAction, err ?? "指令无效", null);
        }

        session.LastActivity = DateTime.UtcNow;
        bool awaiting = engine.RunUntilInputOrEnd();
        return (0, null, await BuildSegmentAsync(db, character, session, awaiting));
    }

    /// <summary>
    /// 战斗中使用道具：校验可用性 → 引擎结算效果 → 扣背包。
    /// 只放行 consumable 且带回血/回蓝效果的道具；回城符/变身卡/捕捉道具战斗中一律不可用。
    /// </summary>
    private async Task<(int Code, string? Msg)> UseBattleItemAsync(
        AetherwingDbContext db, Character character, BattleEngine engine, string itemId, string? targetId)
    {
        if (!_config.Items.TryGetValue(itemId, out var def))
            return (ErrorCodes.NotFound, "道具不存在");
        if (!IsBattleUsable(def))
            return (ErrorCodes.BattleInvalidAction, "该道具无法在战斗中使用");
        if (await _inventory.CountItemAsync(db, character.Id, itemId) <= 0)
            return (ErrorCodes.BattleInvalidAction, "道具数量不足");

        var (ok, err) = engine.TrySubmitItemAction(itemId, def.Effect.Heal, def.Effect.Mana, targetId);
        if (!ok)
            return (ErrorCodes.BattleInvalidAction, err ?? "指令无效");

        await _inventory.RemoveByDefIdAsync(db, character.Id, itemId, 1);
        await db.SaveChangesAsync();
        return (0, null);
    }

    private static bool IsBattleUsable(ItemDef def) =>
        def.ItemType == "consumable" && (def.Effect.Heal > 0 || def.Effect.Mana > 0);

    /// <summary>打包自上次下发以来的增量动作；战斗结束时附结算并销毁会话。</summary>
    private async Task<BattleSegmentDto> BuildSegmentAsync(
        AetherwingDbContext db, Character character, BattleSession session, bool awaiting)
    {
        var engine = session.Engine;
        var newActions = engine.Report.Actions.Skip(session.SentActions).ToList();
        session.SentActions = engine.Report.Actions.Count;

        var seg = new BattleSegmentDto
        {
            ActionsJson = JsonSerializer.Serialize(newActions, ReportJsonOpts)
        };

        if (awaiting)
        {
            seg.Pending = await BuildPendingAsync(db, character, engine);
            return seg;
        }

        seg.Over = true;
        seg.Result = engine.Report.Result;
        seg.Fled = engine.Report.Fled;

        var stats = await db.CharacterStats.SingleAsync(s => s.CharacterId == character.Id);
        Pet? activePet = session.ActivePetId.HasValue
            ? await db.Pets.SingleOrDefaultAsync(p => p.Id == session.ActivePetId.Value && p.CharacterId == character.Id)
            : null;
        var playerUnit = engine.Units.First(u => u.UnitId == session.PlayerUnitId);

        var result = await SettleBattleAsync(db, character, stats, playerUnit, activePet,
            engine.Report, session.Spawns, session.GroupDrops, session.EnemyLabel, session.RewardMult);

        seg.Reward = result.Reward;
        seg.QuestUpdates = result.QuestUpdates;
        seg.CaptureOffer = result.CaptureOffer;
        _sessions.Remove(session.CharacterId);
        return seg;
    }

    private async Task<BattlePendingDto> BuildPendingAsync(
        AetherwingDbContext db, Character character, BattleEngine engine)
    {
        var actor = engine.PendingActor!;
        var dto = new BattlePendingDto { ActorUnitId = actor.UnitId, Turn = engine.CurrentTurn };

        foreach (var id in actor.SkillIds)
        {
            if (!_config.Skills.TryGetValue(id, out var s)) continue;
            int cd = Math.Max(0, actor.Cooldowns.GetValueOrDefault(id));
            bool mpOk = actor.Mp >= s.MpCost;
            dto.Skills.Add(new SkillOptionDto
            {
                SkillId = s.Id,
                Name = s.Name,
                MpCost = s.MpCost,
                CooldownLeft = cd,
                SkillType = s.SkillType,
                TargetType = s.TargetType,
                Usable = mpOk && cd <= 0,
                Reason = cd > 0 ? $"冷却中({cd})" : (!mpOk ? "法力不足" : null)
            });
        }

        // 背包里能在战斗中用的道具（同一 defId 跨槽位合并计数）
        var owned = await db.InventoryItems
            .Where(i => i.CharacterId == character.Id)
            .GroupBy(i => i.ItemDefId)
            .Select(g => new { ItemDefId = g.Key, Quantity = g.Sum(i => i.Quantity) })
            .ToListAsync();

        foreach (var row in owned)
        {
            if (row.Quantity <= 0) continue;
            if (!_config.Items.TryGetValue(row.ItemDefId, out var def) || !IsBattleUsable(def)) continue;
            dto.Items.Add(new ItemOptionDto
            {
                ItemId = def.Id,
                Name = def.Name,
                Quantity = row.Quantity,
                Heal = def.Effect.Heal,
                Mana = def.Effect.Mana
            });
        }
        dto.Items.Sort((a, b) => string.CompareOrdinal(a.ItemId, b.ItemId)); // 顺序稳定，便于测试与UI

        return dto;
    }
}
