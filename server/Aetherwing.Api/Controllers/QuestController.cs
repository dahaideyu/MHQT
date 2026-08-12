using Aetherwing.Api.Services;
using Aetherwing.Core.Config;
using Aetherwing.Data;
using Aetherwing.Data.Entities;
using Aetherwing.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Api.Controllers;

[Authorize]
[Route("api/quest")]
public class QuestController : BaseApiController
{
    private readonly AetherwingDbContext _db;
    private readonly ConfigDatabase _config;
    private readonly QuestLogic _quests;
    private readonly CharacterLogic _characterLogic;
    private readonly InventoryLogic _inventory;
    private readonly PetLogic _petLogic;

    public QuestController(AetherwingDbContext db, ConfigDatabase config, QuestLogic quests,
        CharacterLogic characterLogic, InventoryLogic inventory, PetLogic petLogic)
    {
        _db = db;
        _config = config;
        _quests = quests;
        _characterLogic = characterLogic;
        _inventory = inventory;
        _petLogic = petLogic;
    }

    [HttpGet("available")]
    public async Task<ApiResponse<List<string>>> Available([FromQuery] int characterId)
    {
        var character = await LoadOwnedCharacterAsync(_db, characterId);
        if (character == null)
            return ApiResponse<List<string>>.Fail(ErrorCodes.NotFound, "角色不存在");

        var quests = await _quests.GetAvailableQuestsAsync(_db, character);
        return ApiResponse<List<string>>.Ok(quests.Select(q => q.Id).ToList());
    }

    [HttpGet("mine")]
    public async Task<ApiResponse<List<QuestStateDto>>> Mine([FromQuery] int characterId)
    {
        var character = await LoadOwnedCharacterAsync(_db, characterId);
        if (character == null)
            return ApiResponse<List<QuestStateDto>>.Fail(ErrorCodes.NotFound, "角色不存在");

        // 收集类任务进度依赖背包，先刷新
        await _quests.RefreshCollectQuestsAsync(_db, characterId);
        await _db.SaveChangesAsync();

        var mine = await _db.CharacterQuests
            .Where(q => q.CharacterId == characterId)
            .Select(q => new QuestStateDto
            {
                QuestId = q.QuestDefId,
                Status = q.Status,
                Progress = q.Progress,
                Required = 0
            })
            .ToListAsync();

        foreach (var q in mine)
            q.Required = _config.Quests[q.QuestId].Target.Count;

        return ApiResponse<List<QuestStateDto>>.Ok(mine);
    }

    [HttpPost("accept")]
    public async Task<ApiResponse<QuestStateDto>> Accept(AcceptQuestRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<QuestStateDto>.Fail(ErrorCodes.NotFound, "角色不存在");
        if (!_config.Quests.TryGetValue(req.QuestId, out var def))
            return ApiResponse<QuestStateDto>.Fail(ErrorCodes.NotFound, "任务不存在");

        var available = await _quests.GetAvailableQuestsAsync(_db, character);
        if (available.All(q => q.Id != req.QuestId))
            return ApiResponse<QuestStateDto>.Fail(ErrorCodes.QuestUnavailable, "任务不可接取（等级或前置不满足）");

        var cq = new CharacterQuest
        {
            CharacterId = character.Id,
            QuestDefId = def.Id,
            Status = def.QuestType == "talk" ? 2 : 1, // 对话任务接取后即可去目标NPC提交
            Progress = 0,
            AcceptedAt = DateTime.UtcNow
        };
        _db.CharacterQuests.Add(cq);
        await _quests.RefreshCollectQuestsAsync(_db, character.Id);
        await _db.SaveChangesAsync();

        return ApiResponse<QuestStateDto>.Ok(new QuestStateDto
        {
            QuestId = def.Id, Status = cq.Status,
            Progress = cq.Progress, Required = def.Target.Count
        });
    }

    [HttpPost("turn-in")]
    public async Task<ApiResponse<TurnInQuestResult>> TurnIn(TurnInQuestRequest req)
    {
        var character = await LoadOwnedCharacterAsync(_db, req.CharacterId);
        if (character == null)
            return ApiResponse<TurnInQuestResult>.Fail(ErrorCodes.NotFound, "角色不存在");
        if (!_config.Quests.TryGetValue(req.QuestId, out var def))
            return ApiResponse<TurnInQuestResult>.Fail(ErrorCodes.NotFound, "任务不存在");

        var cq = await _db.CharacterQuests.SingleOrDefaultAsync(
            q => q.CharacterId == character.Id && q.QuestDefId == req.QuestId);
        if (cq == null || cq.Status == 3)
            return ApiResponse<TurnInQuestResult>.Fail(ErrorCodes.QuestUnavailable, "任务未接取或已完成");

        // 提交校验
        if (def.QuestType == "kill" && cq.Progress < def.Target.Count)
            return ApiResponse<TurnInQuestResult>.Fail(ErrorCodes.QuestNotComplete, "击杀数量未达成");
        if (def.QuestType == "collect")
        {
            bool removed = await _inventory.RemoveByDefIdAsync(_db, character.Id, def.Target.ItemId!, def.Target.Count);
            if (!removed)
                return ApiResponse<TurnInQuestResult>.Fail(ErrorCodes.QuestNotComplete, "收集物品数量不足");
        }

        cq.Status = 3;
        cq.CompletedAt = DateTime.UtcNow;

        // 发奖
        var stats = await _db.CharacterStats.SingleAsync(s => s.CharacterId == character.Id);
        var result = new TurnInQuestResult { Exp = def.Reward.Exp, Gold = def.Reward.Gold };

        character.Gold += def.Reward.Gold;
        result.LeveledUp = _characterLogic.GainExp(character, stats, def.Reward.Exp);
        result.NewLevel = character.Level;

        foreach (var item in def.Reward.Items)
        {
            int added = await _inventory.AddItemAsync(_db, character.Id, item.Id, item.N);
            if (added > 0)
                result.Items.Add(new RewardItemDto { ItemId = item.Id, Quantity = added });
        }

        var rng = new Random();
        foreach (var petDefId in def.Reward.Pets)
        {
            var pet = _petLogic.CreatePet(character.Id, petDefId, rng);
            _db.Pets.Add(pet);
            result.GrantedPetDefIds.Add(petDefId);
            await _db.SaveChangesAsync(); // 拿到 pet.Id
            character.ActivePetId ??= pet.Id; // 第一只自动出战
        }

        await _quests.RefreshCollectQuestsAsync(_db, character.Id, excludeQuestId: req.QuestId);
        await _db.SaveChangesAsync();
        return ApiResponse<TurnInQuestResult>.Ok(result);
    }
}
