using Aetherwing.Core.Config;
using Aetherwing.Data;
using Aetherwing.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aetherwing.Api.Services;

/// <summary>背包堆叠/槽位管理。所有方法只改跟踪实体，由调用方 SaveChanges。</summary>
public class InventoryLogic
{
    public const int MaxSlots = 50;

    private readonly ConfigDatabase _config;

    public InventoryLogic(ConfigDatabase config) => _config = config;

    /// <summary>发放道具：先堆叠到已有槽位，再开新槽。背包满时丢弃多余部分（返回实际发放数）。</summary>
    public async Task<int> AddItemAsync(AetherwingDbContext db, int characterId, string itemDefId, int quantity)
    {
        var def = _config.Items[itemDefId];
        // 经 Local 视图取槽位：同一次 SaveChanges 前连续发放多种道具时，
        // 能看到前一次调用新增但尚未落库的槽位，避免 SlotIndex 唯一约束冲突
        await db.InventoryItems.Where(i => i.CharacterId == characterId).LoadAsync();
        var slots = db.InventoryItems.Local
            .Where(i => i.CharacterId == characterId)
            .OrderBy(i => i.SlotIndex)
            .ToList();

        int remaining = quantity;

        foreach (var slot in slots.Where(s => s.ItemDefId == itemDefId && s.Quantity < def.MaxStack))
        {
            int add = Math.Min(remaining, def.MaxStack - slot.Quantity);
            slot.Quantity += add;
            remaining -= add;
            if (remaining == 0) return quantity;
        }

        var usedSlots = slots.Select(s => s.SlotIndex).ToHashSet();
        for (int idx = 0; idx < MaxSlots && remaining > 0; idx++)
        {
            if (usedSlots.Contains(idx)) continue;
            int add = Math.Min(remaining, def.MaxStack);
            var entity = new InventoryItem
            {
                CharacterId = characterId,
                ItemDefId = itemDefId,
                Quantity = add,
                SlotIndex = idx
            };
            db.InventoryItems.Add(entity);
            usedSlots.Add(idx);
            remaining -= add;
        }

        return quantity - remaining;
    }

    /// <summary>按道具定义ID扣除数量（跨槽位）。数量不足返回 false 且不做任何修改。</summary>
    public async Task<bool> RemoveByDefIdAsync(AetherwingDbContext db, int characterId, string itemDefId, int quantity)
    {
        var slots = await db.InventoryItems
            .Where(i => i.CharacterId == characterId && i.ItemDefId == itemDefId)
            .OrderBy(i => i.Quantity)
            .ToListAsync();

        if (slots.Sum(s => s.Quantity) < quantity) return false;

        int remaining = quantity;
        foreach (var slot in slots)
        {
            int take = Math.Min(remaining, slot.Quantity);
            slot.Quantity -= take;
            remaining -= take;
            if (slot.Quantity == 0) db.InventoryItems.Remove(slot);
            if (remaining == 0) break;
        }
        return true;
    }

    public Task<int> CountItemAsync(AetherwingDbContext db, int characterId, string itemDefId) =>
        db.InventoryItems
            .Where(i => i.CharacterId == characterId && i.ItemDefId == itemDefId)
            .SumAsync(i => i.Quantity);
}
