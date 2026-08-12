using Aetherwing.Core.Config;
using Aetherwing.Core.Config.Defs;
using Aetherwing.Data;
using Aetherwing.Data.Entities;
using Aetherwing.Shared.Dtos;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Api.Services;

/// <summary>任务进度推进与状态计算。状态: 1进行中 2可提交 3已完成。</summary>
public class QuestLogic
{
    private readonly ConfigDatabase _config;
    private readonly InventoryLogic _inventory;

    public QuestLogic(ConfigDatabase config, InventoryLogic inventory)
    {
        _config = config;
        _inventory = inventory;
    }

    /// <summary>战斗胜利后推进击杀类任务。groupMembers = 被击败的怪物ID列表。</summary>
    public async Task<List<QuestProgressDto>> OnMonstersKilledAsync(
        AetherwingDbContext db, int characterId, List<string> groupMembers)
    {
        var updates = new List<QuestProgressDto>();
        var active = await db.CharacterQuests
            .Where(q => q.CharacterId == characterId && q.Status == 1)
            .ToListAsync();

        foreach (var cq in active)
        {
            var def = _config.Quests[cq.QuestDefId];
            if (def.QuestType != "kill" || def.Target.MonsterId == null) continue;

            int killed = groupMembers.Count(m => m == def.Target.MonsterId);
            if (killed == 0) continue;

            cq.Progress = Math.Min(def.Target.Count, cq.Progress + killed);
            if (cq.Progress >= def.Target.Count) cq.Status = 2;

            updates.Add(new QuestProgressDto
            {
                QuestId = def.Id, QuestName = def.Name,
                Progress = cq.Progress, Required = def.Target.Count, Status = cq.Status
            });
        }
        return updates;
    }

    /// <summary>
    /// 背包变化后刷新收集类任务状态（进度=当前持有数）。
    /// excludeQuestId：跳过刚 turn-in 完成的这个任务——调用方把它的 Status 设为 3（已完成）
    /// 尚未 SaveChanges 时，本方法的 SQL 查询仍会读到数据库里的旧 Status(1/2) 而选中它；
    /// 若不排除，紧跟在提交校验后被清空的库存会被本方法判定"数量不足"，把刚设好的
    /// Status=3 覆盖回 1，导致已完成任务在数据库里被错误打回进行中（bug-184）。
    /// </summary>
    public async Task<List<QuestProgressDto>> RefreshCollectQuestsAsync(
        AetherwingDbContext db, int characterId, string? excludeQuestId = null)
    {
        var updates = new List<QuestProgressDto>();
        var active = await db.CharacterQuests
            .Where(q => q.CharacterId == characterId && (q.Status == 1 || q.Status == 2))
            .ToListAsync();

        foreach (var cq in active)
        {
            if (cq.QuestDefId == excludeQuestId) continue;
            var def = _config.Quests[cq.QuestDefId];
            if (def.QuestType != "collect" || def.Target.ItemId == null) continue;

            int count = await _inventory.CountItemAsync(db, characterId, def.Target.ItemId);
            int newProgress = Math.Min(def.Target.Count, count);
            int newStatus = newProgress >= def.Target.Count ? 2 : 1;
            if (newProgress == cq.Progress && newStatus == cq.Status) continue;

            cq.Progress = newProgress;
            cq.Status = newStatus;
            updates.Add(new QuestProgressDto
            {
                QuestId = def.Id, QuestName = def.Name,
                Progress = cq.Progress, Required = def.Target.Count, Status = cq.Status
            });
        }
        return updates;
    }

    /// <summary>
    /// 系统直发接取（奇遇任务用）：跳过 NPC/前置校验，只查重与等级。
    /// 返回是否实际接取（已持有则 false）。调用方负责 SaveChanges。
    /// </summary>
    public async Task<bool> AcceptQuestInternalAsync(AetherwingDbContext db, Character character, string questId)
    {
        var def = _config.Quests[questId];
        if (character.Level < def.MinLevel) return false;
        bool exists = await db.CharacterQuests
            .AnyAsync(q => q.CharacterId == character.Id && q.QuestDefId == questId);
        if (exists) return false;

        db.CharacterQuests.Add(new CharacterQuest
        {
            CharacterId = character.Id,
            QuestDefId = def.Id,
            Status = def.QuestType == "talk" ? 2 : 1,
            Progress = 0,
            AcceptedAt = DateTime.UtcNow
        });
        return true;
    }

    /// <summary>当前可接任务：前置已完成、等级达标、未接取。</summary>
    public async Task<List<QuestDef>> GetAvailableQuestsAsync(
        AetherwingDbContext db, Character character)
    {
        var mine = await db.CharacterQuests
            .Where(q => q.CharacterId == character.Id)
            .ToDictionaryAsync(q => q.QuestDefId);

        var result = new List<QuestDef>();
        foreach (var def in _config.Quests.Values)
        {
            if (def.Trigger == "adventure") continue; // 奇遇任务只能系统直发
            if (mine.ContainsKey(def.Id)) continue;
            if (character.Level < def.MinLevel) continue;
            if (def.PrereqQuestId != null &&
                (!mine.TryGetValue(def.PrereqQuestId, out var prereq) || prereq.Status != 3))
                continue;
            result.Add(def);
        }
        return result;
    }
}
