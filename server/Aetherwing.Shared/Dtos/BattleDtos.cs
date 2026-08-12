namespace Aetherwing.Shared.Dtos;

public class StartBattleRequest
{
    public int CharacterId { get; set; }
    public string EnemyGroupId { get; set; } = "";
}

public class RewardItemDto
{
    public string ItemId { get; set; } = "";
    public int Quantity { get; set; }
}

public class BattleRewardDto
{
    public long Exp { get; set; }
    public long Gold { get; set; }
    public long PetExp { get; set; }
    public List<RewardItemDto> Items { get; set; } = new();
    public bool LeveledUp { get; set; }
    public int NewLevel { get; set; }
    public bool PetLeveledUp { get; set; }
}

public class QuestProgressDto
{
    public string QuestId { get; set; } = "";
    public string QuestName { get; set; } = "";
    public int Progress { get; set; }
    public int Required { get; set; }
    public int Status { get; set; }
}

/// <summary>暗雷战斗胜利后的宝宝捕捉资格（弹窗【捕捉/放弃】）。</summary>
public class CaptureOfferDto
{
    public int CaptureId { get; set; }
    public string PetDefId { get; set; } = "";
    public string PetName { get; set; } = "";
    public string MonsterName { get; set; } = "";
}

/// <summary>战斗接口返回：完整战报(JSON透传Core的BattleReport) + 奖励 + 任务进度变化。</summary>
public class BattleResultDto
{
    public string ReportJson { get; set; } = "";
    public int Result { get; set; }
    public BattleRewardDto? Reward { get; set; }
    public List<QuestProgressDto> QuestUpdates { get; set; } = new();
    /// <summary>胜利且本场出了宝宝时非空。</summary>
    public CaptureOfferDto? CaptureOffer { get; set; }
}

/// <summary>POST /api/battle/capture 请求。accept=false 表示放弃。</summary>
public class CaptureRequest
{
    public int CharacterId { get; set; }
    public int CaptureId { get; set; }
    public bool Accept { get; set; } = true;
}

// ───────────── 交互式战斗（逐回合指令） ─────────────

/// <summary>待输入时玩家单位的一个可选技能（普攻不在列表内，客户端固定提供）。</summary>
public class SkillOptionDto
{
    public string SkillId { get; set; } = "";
    public string Name { get; set; } = "";
    public int MpCost { get; set; }
    /// <summary>剩余冷却回合，0=可用。</summary>
    public int CooldownLeft { get; set; }
    /// <summary>attack | heal | buff | debuff | summon</summary>
    public string SkillType { get; set; } = "";
    /// <summary>enemy_single | enemy_all | ally_single | ally_all | ally_pets | self</summary>
    public string TargetType { get; set; } = "";
    public bool Usable { get; set; }
    /// <summary>不可用原因（法力不足/冷却中），可直接展示。</summary>
    public string? Reason { get; set; }
}

/// <summary>待输入时可在战斗中使用的一种道具（背包里的 consumable，且带回血/回蓝效果）。</summary>
public class ItemOptionDto
{
    public string ItemId { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>背包中的持有总量（跨槽位合计）。</summary>
    public int Quantity { get; set; }
    /// <summary>恢复生命值，0=无此效果。</summary>
    public int Heal { get; set; }
    /// <summary>恢复法力值，0=无此效果。</summary>
    public int Mana { get; set; }
}

/// <summary>战斗暂停等待玩家指令的描述。</summary>
public class BattlePendingDto
{
    public string ActorUnitId { get; set; } = "";
    public int Turn { get; set; }
    public List<SkillOptionDto> Skills { get; set; } = new();
    /// <summary>可用道具（效果作用于当前行动单位）。空列表=没有可用的战斗道具。</summary>
    public List<ItemOptionDto> Items { get; set; } = new();
    /// <summary>本场战斗是否允许逃跑（野外战斗恒 true，留给未来的剧情战/秘境关掉）。</summary>
    public bool CanFlee { get; set; } = true;
}

/// <summary>
/// 一段增量战报：自上次下发以来新产生的动作序列。
/// Over=false 时 Pending 非空（等待指令）；Over=true 时结算字段有效（与 BattleResultDto 对齐）。
/// </summary>
public class BattleSegmentDto
{
    /// <summary>List&lt;BattleAction&gt; 的 camelCase JSON（与 BattleReport.actions 同构）。</summary>
    public string ActionsJson { get; set; } = "[]";
    public bool Over { get; set; }
    /// <summary>仅 Over=true 有效。1=胜 0=负。</summary>
    public int Result { get; set; }
    /// <summary>仅 Over=true 有效。玩家主动逃离（Result=0 但不是战败，无奖励也无惩罚）。</summary>
    public bool Fled { get; set; }
    public BattlePendingDto? Pending { get; set; }
    public BattleRewardDto? Reward { get; set; }
    public List<QuestProgressDto> QuestUpdates { get; set; } = new();
    public CaptureOfferDto? CaptureOffer { get; set; }
}

/// <summary>POST /api/battle/start-session 返回：会话句柄 + 初始单位 + 首段战报。</summary>
public class BattleSessionDto
{
    public string BattleId { get; set; } = "";
    /// <summary>List&lt;UnitSnapshot&gt; 的 camelCase JSON（与 BattleReport.initialUnits 同构）。</summary>
    public string InitialUnitsJson { get; set; } = "[]";
    public BattleSegmentDto Segment { get; set; } = new();
}

/// <summary>
/// POST /api/battle/act 请求。指令优先级：Flee &gt; ItemId &gt; Auto &gt; SkillId（null 为普攻）。
/// </summary>
public class BattleActRequest
{
    public int CharacterId { get; set; }
    public string BattleId { get; set; } = "";
    public bool Auto { get; set; }
    public string? SkillId { get; set; }
    /// <summary>
    /// 手选目标：攻击/enemy_single 技能填敌方单位，道具与 ally_single 技能填己方单位。
    /// 缺省或非法时回落到默认选取规则（敌方取最低血量 / 己方取最低血量比例；道具回落到行动者自己）。
    /// </summary>
    public string? TargetId { get; set; }
    /// <summary>使用道具（消耗本次行动，效果作用于 TargetId 指定的己方单位）。</summary>
    public string? ItemId { get; set; }
    /// <summary>逃跑（消耗本次行动，成功则整场战斗结束）。</summary>
    public bool Flee { get; set; }
}

// ───────────── 暗雷遇敌 ─────────────

/// <summary>POST /api/encounter/step 请求：客户端按步距累积上报（顺带更新坐标）。</summary>
public class EncounterStepRequest
{
    public int CharacterId { get; set; }
    public double X { get; set; }
    public double Z { get; set; }
}

/// <summary>暗雷判定结果。kind: battle | adventure_battle | adventure_quest | null。</summary>
public class EncounterStepResult
{
    public bool Triggered { get; set; }
    public string? Kind { get; set; }
    public BattleResultDto? Battle { get; set; }
    /// <summary>交互式战斗会话（暗雷战斗现走逐回合指令模式，Battle 字段保留给老客户端语义）。</summary>
    public BattleSessionDto? Session { get; set; }
    /// <summary>奇遇任务直发时的任务ID。</summary>
    public string? QuestId { get; set; }
    public string? QuestName { get; set; }
}
