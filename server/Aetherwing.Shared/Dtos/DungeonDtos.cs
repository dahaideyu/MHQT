namespace Aetherwing.Shared.Dtos;

/// <summary>秘境奖励预览（信息接口自包含，客户端无需读配置表）。</summary>
public class DungeonRewardPreviewDto
{
    public long Exp { get; set; }
    public long Gold { get; set; }
    public List<RewardItemDto> Items { get; set; } = new();
}

public class DungeonStageDto
{
    public string StageId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public bool IsBoss { get; set; }
    public List<string> EnemyNames { get; set; } = new();
    public int StarTurnLimit { get; set; }
    public int DailyLimit { get; set; }
    public int TodayUsed { get; set; }
    /// <summary>0锁定 1可挑战 2已通关</summary>
    public int State { get; set; }
    /// <summary>历史最佳星级 0-3</summary>
    public int Stars { get; set; }
    /// <summary>三星且今日仍有次数时可扫荡</summary>
    public bool CanSweep { get; set; }
    public DungeonRewardPreviewDto FirstClearReward { get; set; } = new();
    public DungeonRewardPreviewDto RepeatReward { get; set; } = new();
}

public class DungeonChapterDto
{
    public string ChapterId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int MinLevel { get; set; }
    public bool Unlocked { get; set; }
    public List<DungeonStageDto> Stages { get; set; } = new();
}

public class DungeonInfoDto
{
    public List<DungeonChapterDto> Chapters { get; set; } = new();
}

public class DungeonChallengeRequest
{
    public int CharacterId { get; set; }
    public string StageId { get; set; } = "";
}

/// <summary>秘境挑战结果：战报奖励已合并进 Battle.Reward，首通部分单列用于展示。</summary>
public class DungeonBattleResultDto
{
    public BattleResultDto Battle { get; set; } = new();
    /// <summary>本次评价 0-3 星</summary>
    public int Stars { get; set; }
    /// <summary>历史最佳星级</summary>
    public int BestStars { get; set; }
    public bool FirstClear { get; set; }
    public List<RewardItemDto> FirstClearItems { get; set; } = new();
    public int TodayUsed { get; set; }
    public int DailyLimit { get; set; }
}

public class DungeonSweepRequest
{
    public int CharacterId { get; set; }
    public string StageId { get; set; } = "";
}

public class DungeonSweepResultDto
{
    public BattleRewardDto Reward { get; set; } = new();
    public List<QuestProgressDto> QuestUpdates { get; set; } = new();
    public int TodayUsed { get; set; }
    public int DailyLimit { get; set; }
}
