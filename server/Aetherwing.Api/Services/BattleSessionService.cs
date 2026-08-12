using System.Collections.Concurrent;
using Aetherwing.Core.Battle;
using Aetherwing.Core.Config.Defs;

namespace Aetherwing.Api.Services;

/// <summary>
/// 一场进行中的交互式战斗（纯内存态）。只存纯数据与引擎，
/// 不持有任何 EF 跟踪实体——结算时由当次请求的 DbContext 重新加载。
/// </summary>
public class BattleSession
{
    public string BattleId { get; } = Guid.NewGuid().ToString("N");
    public int CharacterId { get; init; }
    public required BattleEngine Engine { get; init; }
    public required List<SpawnedMonster> Spawns { get; init; }
    public IReadOnlyList<DropDef>? GroupDrops { get; init; }
    public string EnemyLabel { get; init; } = "";
    public double RewardMult { get; init; } = 1.0;
    public string PlayerUnitId { get; init; } = "";
    /// <summary>开战时的出战宠（结算按此发宠物经验/扣忠诚，战斗中换宠不影响本场）。</summary>
    public int? ActivePetId { get; init; }
    /// <summary>已下发给客户端的动作数（增量分段游标）。</summary>
    public int SentActions { get; set; }
    public DateTime LastActivity { get; set; } = DateTime.UtcNow;

    public bool Expired => DateTime.UtcNow - LastActivity > BattleSessionService.IdleTimeout;
}

/// <summary>
/// 交互式战斗会话表（singleton，每角色最多一场）。
/// 过期会话惰性清理：新建时全表扫一遍（单机 Demo 流量下开销可忽略），读取时单条校验。
/// 过期视为放弃战斗：无奖励无惩罚，客户端收到 2951 后退回地图。
/// </summary>
public class BattleSessionService
{
    public static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(10);

    private readonly ConcurrentDictionary<int, BattleSession> _byCharacter = new();

    /// <summary>创建会话；同角色已有会话时旧会话直接作废（视为放弃旧战斗）。</summary>
    public BattleSession Create(BattleSession session)
    {
        foreach (var (cid, s) in _byCharacter)
            if (s.Expired) _byCharacter.TryRemove(cid, out _);

        _byCharacter[session.CharacterId] = session;
        return session;
    }

    public BattleSession? Get(int characterId, string battleId)
    {
        if (!_byCharacter.TryGetValue(characterId, out var s)) return null;
        if (s.BattleId != battleId) return null;
        if (s.Expired)
        {
            _byCharacter.TryRemove(characterId, out _);
            return null;
        }
        return s;
    }

    public void Remove(int characterId) => _byCharacter.TryRemove(characterId, out _);
}
