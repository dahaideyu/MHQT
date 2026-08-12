using System.Text.Json;
using Aetherwing.Core.Battle;
using Aetherwing.Core.Config;
using Aetherwing.Core.Config.Defs;
using Aetherwing.Core.Formulas;
using Aetherwing.Data;
using Aetherwing.Data.Entities;
using Aetherwing.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Api.Services;

/// <summary>
/// 星穹秘境：章节线性推图 → 三星评价（胜利/无伤亡/回合数）→ 每日次数 → 三星解锁扫荡。
/// 战斗复用 BattleService 组队 + BattleEngine 一次性结算，客户端照常回放战报。
/// </summary>
public class DungeonService
{
    private readonly ConfigDatabase _config;
    private readonly BattleService _battle;
    private readonly CharacterLogic _characterLogic;
    private readonly PetLogic _petLogic;
    private readonly InventoryLogic _inventory;
    private readonly QuestLogic _quests;

    public DungeonService(ConfigDatabase config, BattleService battle, CharacterLogic characterLogic,
        PetLogic petLogic, InventoryLogic inventory, QuestLogic quests)
    {
        _config = config;
        _battle = battle;
        _characterLogic = characterLogic;
        _petLogic = petLogic;
        _inventory = inventory;
        _quests = quests;
    }

    // ── 信息 ──

    public async Task<DungeonInfoDto> GetInfoAsync(AetherwingDbContext db, Character character)
    {
        var records = await LoadRecordsAsync(db, character.Id);
        var info = new DungeonInfoDto();
        var today = DateTime.UtcNow.Date;

        bool prevCleared = true; // 全局线性：第一关默认可挑战
        foreach (var ch in _config.DungeonChapters)
        {
            bool chapterUnlocked = character.Level >= ch.MinLevel;
            var chDto = new DungeonChapterDto
            {
                ChapterId = ch.Id,
                Name = ch.Name,
                Description = ch.Description,
                MinLevel = ch.MinLevel,
                Unlocked = chapterUnlocked
            };

            foreach (var st in ch.Stages)
            {
                records.TryGetValue(st.Id, out var rec);
                int stars = rec?.Stars ?? 0;
                int todayUsed = (rec != null && rec.DailyDate == today) ? rec.DailyCount : 0;
                int state = stars > 0 ? 2 : (chapterUnlocked && prevCleared ? 1 : 0);

                chDto.Stages.Add(new DungeonStageDto
                {
                    StageId = st.Id,
                    Name = st.Name,
                    Description = st.Description,
                    IsBoss = st.IsBoss,
                    EnemyNames = st.Enemies.Select(m => _config.Monsters[m].Name).ToList(),
                    StarTurnLimit = st.StarTurnLimit,
                    DailyLimit = st.DailyLimit,
                    TodayUsed = todayUsed,
                    State = state,
                    Stars = stars,
                    CanSweep = stars >= GameFormulas.SweepStarsRequired && todayUsed < st.DailyLimit,
                    FirstClearReward = ToPreview(st.FirstClearReward),
                    RepeatReward = ToPreview(st.RepeatReward)
                });

                prevCleared = stars > 0;
            }

            info.Chapters.Add(chDto);
        }

        return info;
    }

    // ── 挑战 ──

    public async Task<(int Code, string Message, DungeonBattleResultDto? Data)> ChallengeAsync(
        AetherwingDbContext db, Character character, string stageId)
    {
        var (code, msg, stage, rec) = await ValidateStageAsync(db, character, stageId, requireSweepable: false);
        if (code != 0) return (code, msg, null);

        var today = DateTime.UtcNow.Date;
        bool firstAttemptOfDay = rec!.DailyDate != today;
        rec.DailyCount = firstAttemptOfDay ? 1 : rec.DailyCount + 1;
        rec.DailyDate = today;

        // ── 战斗 ──
        var (team0, playerUnit, activePet, stats) = await _battle.BuildPlayerTeamAsync(db, character);
        var petUnit = team0.FirstOrDefault(u => u.UnitId.StartsWith("p_"));
        var team1 = _battle.BuildMonsterTeam(stage!.Enemies);

        var engine = new BattleEngine(_config, team0, team1);
        var report = engine.Simulate();
        bool victory = report.Result == 1;

        stats.Hp = Math.Max(1, playerUnit.Hp);
        stats.Mp = playerUnit.Mp;

        var battleDto = new BattleResultDto
        {
            ReportJson = JsonSerializer.Serialize(report, BattleService.ReportJsonOpts),
            Result = report.Result
        };
        var result = new DungeonBattleResultDto
        {
            Battle = battleDto,
            DailyLimit = stage.DailyLimit,
            TodayUsed = rec.DailyCount
        };

        if (victory)
        {
            bool anyAllyDied = playerUnit.Hp <= 0 || (petUnit != null && petUnit.Hp <= 0);
            int stars = GameFormulas.DungeonStars(true, anyAllyDied, report.Turns, stage.StarTurnLimit);
            bool firstClear = rec.Stars == 0;

            result.Stars = stars;
            result.FirstClear = firstClear;
            rec.Stars = Math.Max(rec.Stars, stars);
            rec.ClearCount++;
            result.BestStars = rec.Stars;

            // 奖励 = 重复奖励，首通额外叠加首通奖励
            var reward = new BattleRewardDto
            {
                Exp = stage.RepeatReward.Exp + (firstClear ? stage.FirstClearReward.Exp : 0),
                Gold = stage.RepeatReward.Gold + (firstClear ? stage.FirstClearReward.Gold : 0)
            };

            character.Gold += reward.Gold;
            reward.LeveledUp = _characterLogic.GainExp(character, stats, reward.Exp);
            reward.NewLevel = character.Level;

            if (activePet != null)
            {
                reward.PetExp = GameFormulas.PetBattleExp(reward.Exp);
                reward.PetLeveledUp = _petLogic.GainExp(activePet, reward.PetExp);
            }

            foreach (var it in stage.RepeatReward.Items)
            {
                int added = await _inventory.AddItemAsync(db, character.Id, it.Id, it.N);
                if (added > 0) reward.Items.Add(new RewardItemDto { ItemId = it.Id, Quantity = added });
            }
            if (firstClear)
            {
                foreach (var it in stage.FirstClearReward.Items)
                {
                    int added = await _inventory.AddItemAsync(db, character.Id, it.Id, it.N);
                    if (added > 0)
                    {
                        reward.Items.Add(new RewardItemDto { ItemId = it.Id, Quantity = added });
                        result.FirstClearItems.Add(new RewardItemDto { ItemId = it.Id, Quantity = added });
                    }
                }
            }

            battleDto.Reward = reward;

            // 任务钩子：秘境击杀同样推进击杀/收集任务
            battleDto.QuestUpdates.AddRange(await _quests.OnMonstersKilledAsync(db, character.Id, stage.Enemies));
            battleDto.QuestUpdates.AddRange(await _quests.RefreshCollectQuestsAsync(db, character.Id));
        }
        else
        {
            result.BestStars = rec.Stars;
            if (activePet != null)
                activePet.Loyalty = Math.Max(0, activePet.Loyalty - 5);
        }

        db.BattleLogs.Add(new BattleLog
        {
            CharacterId = character.Id,
            MapId = character.CurrentMapId,
            EnemyGroupId = stageId,
            Result = report.Result,
            Turns = report.Turns,
            ReportJson = battleDto.ReportJson,
            RewardJson = battleDto.Reward != null ? JsonSerializer.Serialize(battleDto.Reward, BattleService.ReportJsonOpts) : "{}",
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        return (0, "ok", result);
    }

    // ── 扫荡 ──

    public async Task<(int Code, string Message, DungeonSweepResultDto? Data)> SweepAsync(
        AetherwingDbContext db, Character character, string stageId)
    {
        var (code, msg, stage, rec) = await ValidateStageAsync(db, character, stageId, requireSweepable: true);
        if (code != 0) return (code, msg, null);

        var today = DateTime.UtcNow.Date;
        rec!.DailyCount = rec.DailyDate != today ? 1 : rec.DailyCount + 1;
        rec.DailyDate = today;
        rec.ClearCount++;

        var stats = await db.CharacterStats.SingleAsync(s => s.CharacterId == character.Id);
        var reward = new BattleRewardDto
        {
            Exp = stage!.RepeatReward.Exp,
            Gold = stage.RepeatReward.Gold
        };

        character.Gold += reward.Gold;
        reward.LeveledUp = _characterLogic.GainExp(character, stats, reward.Exp);
        reward.NewLevel = character.Level;

        Pet? activePet = character.ActivePetId.HasValue
            ? await db.Pets.SingleOrDefaultAsync(p => p.Id == character.ActivePetId.Value && p.CharacterId == character.Id)
            : null;
        if (activePet != null)
        {
            reward.PetExp = GameFormulas.PetBattleExp(reward.Exp);
            reward.PetLeveledUp = _petLogic.GainExp(activePet, reward.PetExp);
        }

        foreach (var it in stage.RepeatReward.Items)
        {
            int added = await _inventory.AddItemAsync(db, character.Id, it.Id, it.N);
            if (added > 0) reward.Items.Add(new RewardItemDto { ItemId = it.Id, Quantity = added });
        }

        var result = new DungeonSweepResultDto
        {
            Reward = reward,
            TodayUsed = rec.DailyCount,
            DailyLimit = stage.DailyLimit
        };

        // 扫荡视同击杀，推进任务
        result.QuestUpdates.AddRange(await _quests.OnMonstersKilledAsync(db, character.Id, stage.Enemies));
        result.QuestUpdates.AddRange(await _quests.RefreshCollectQuestsAsync(db, character.Id));

        await db.SaveChangesAsync();
        return (0, "ok", result);
    }

    // ── 内部 ──

    private async Task<Dictionary<string, DungeonRecord>> LoadRecordsAsync(AetherwingDbContext db, int characterId) =>
        await db.DungeonRecords
            .Where(r => r.CharacterId == characterId)
            .ToDictionaryAsync(r => r.StageDefId);

    private DungeonRewardPreviewDto ToPreview(QuestRewardDef reward) => new()
    {
        Exp = reward.Exp,
        Gold = reward.Gold,
        Items = reward.Items.Select(i => new RewardItemDto { ItemId = i.Id, Quantity = i.N }).ToList()
    };

    /// <summary>
    /// 公共校验：关卡存在 → 章节等级 → 线性解锁 → 每日次数（→ 扫荡还需三星）。
    /// 通过时返回 get-or-create 的进度记录（新记录已挂到跟踪器，由调用方 SaveChanges 落库）。
    /// </summary>
    private async Task<(int Code, string Message, DungeonStageDef? Stage, DungeonRecord? Record)> ValidateStageAsync(
        AetherwingDbContext db, Character character, string stageId, bool requireSweepable)
    {
        if (!_config.DungeonStages.TryGetValue(stageId, out var stage))
            return (ErrorCodes.NotFound, "秘境关卡不存在", null, null);

        var records = await LoadRecordsAsync(db, character.Id);

        // 线性遍历找到本关，检查章节等级与前一关通关状态
        bool prevCleared = true;
        foreach (var ch in _config.DungeonChapters)
        {
            foreach (var st in ch.Stages)
            {
                if (st.Id == stageId)
                {
                    if (character.Level < ch.MinLevel)
                        return (ErrorCodes.LevelTooLow, $"需要等级 {ch.MinLevel}", null, null);
                    records.TryGetValue(stageId, out var existing);
                    bool cleared = (existing?.Stars ?? 0) > 0;
                    if (!cleared && !prevCleared)
                        return (ErrorCodes.InvalidRequest, "尚未解锁该关卡", null, null);

                    var today = DateTime.UtcNow.Date;
                    int todayUsed = (existing != null && existing.DailyDate == today) ? existing.DailyCount : 0;
                    if (todayUsed >= stage.DailyLimit)
                        return (ErrorCodes.InvalidRequest, "今日挑战次数已用完", null, null);

                    if (requireSweepable && (existing?.Stars ?? 0) < GameFormulas.SweepStarsRequired)
                        return (ErrorCodes.InvalidRequest, "三星通关后才能扫荡", null, null);

                    if (existing == null)
                    {
                        existing = new DungeonRecord { CharacterId = character.Id, StageDefId = stageId };
                        db.DungeonRecords.Add(existing);
                    }
                    return (0, "ok", stage, existing);
                }
                prevCleared = (records.TryGetValue(st.Id, out var r) ? r.Stars : 0) > 0;
            }
        }

        return (ErrorCodes.NotFound, "秘境关卡不存在", null, null);
    }
}
