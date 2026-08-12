using System.Collections.Generic;

// 与服务端 Aetherwing.Shared.Dtos 对应的客户端模型（camelCase JSON）。
// 从 Unity 客户端平移：去掉 [Serializable]（Newtonsoft 不需要），命名空间改 Aetherwing.Godot.Network。
namespace Aetherwing.Godot.Network
{
    public class LoginResult { public string token; public int userId; }

    public class CharacterSummary
    {
        public int id; public string name; public string classId;
        public int level; public string currentMapId;
    }

    public class Stats
    {
        public int hp, maxHp, mp, maxMp, attack, defense, speed;
        public double critRate, critDamage;
        public int statPoints;
    }

    public class CharacterDetail
    {
        public int id; public string name; public string classId;
        public int level; public long exp, expToNext, gold;
        public string currentMapId;
        public double posX, posY, posZ;
        public Stats stats;
        public List<string> skillIds;
        public int? activePetId;
        public string activeMorphId;
        public int morphSecondsLeft;
        public string equippedFashionId;
        /// <summary>服务端解析后的当前显示外观：有效变身 > 时装 > 职业。</summary>
        public string appearanceId;
    }

    public class PetInfo
    {
        public int id; public string petDefId; public string nickname;
        public int level; public long exp, expToNext;
        public double aptitudeHp, aptitudeAttack, aptitudeDefense, aptitudeSpeed, growthRate;
        public int loyalty; public bool isFlying, isActive;
        public List<string> skillIds;
        public Stats stats;
        public string evolvesToId; public int evolveLevel; public bool canEvolve;
    }

    public class InventoryItemInfo
    {
        public int id; public string itemDefId; public int quantity, slotIndex;
    }

    public class QuestState
    {
        public string questId; public int status, progress, required;
    }

    public class RewardItem { public string itemId; public int quantity; }

    public class BattleReward
    {
        public long exp, gold, petExp;
        public List<RewardItem> items;
        public bool leveledUp; public int newLevel; public bool petLeveledUp;
    }

    public class QuestProgressUpdate
    {
        public string questId, questName;
        public int progress, required, status;
    }

    /// <summary>暗雷战斗胜利后的宝宝捕捉资格（弹窗【捕捉/放弃】）。</summary>
    public class CaptureOffer
    {
        public int captureId;
        public string petDefId, petName, monsterName;
    }

    public class BattleResult
    {
        public string reportJson;
        public int result;
        public BattleReward reward;
        public List<QuestProgressUpdate> questUpdates;
        /// <summary>胜利且本场出了宝宝时非空。</summary>
        public CaptureOffer captureOffer;
    }

    // ── 交互式战斗（逐回合指令）──

    /// <summary>待输入时玩家单位的一个可选技能。</summary>
    public class SkillOption
    {
        public string skillId, name, skillType, targetType;
        public int mpCost, cooldownLeft;
        public bool usable;
        public string reason;
    }

    /// <summary>待输入时可在战斗中使用的一种道具（背包里的回血/回蓝药）。</summary>
    public class ItemOption
    {
        public string itemId, name;
        public int quantity, heal, mana;
    }

    /// <summary>战斗暂停等待玩家指令的描述。</summary>
    public class BattlePending
    {
        public string actorUnitId;
        public int turn;
        public List<SkillOption> skills;
        /// <summary>可用道具（效果作用于当前行动单位）。</summary>
        public List<ItemOption> items;
        /// <summary>本场是否允许逃跑。</summary>
        public bool canFlee;
    }

    /// <summary>一段增量战报。over=true 时结算字段有效；否则 pending 非空。</summary>
    public class BattleSegment
    {
        public string actionsJson;
        public bool over;
        public int result;
        /// <summary>玩家主动逃离（result=0 但不是战败）。</summary>
        public bool fled;
        public BattlePending pending;
        public BattleReward reward;
        public List<QuestProgressUpdate> questUpdates;
        public CaptureOffer captureOffer;
    }

    /// <summary>start-session 返回：会话句柄 + 初始单位 + 首段战报。</summary>
    public class BattleSession
    {
        public string battleId;
        public string initialUnitsJson;
        public BattleSegment segment;
    }

    /// <summary>暗雷判定结果。kind: battle | adventure_battle | adventure_quest | null。</summary>
    public class EncounterStepOutcome
    {
        public bool triggered;
        public string kind;
        public BattleResult battle;
        /// <summary>交互式战斗会话（暗雷战斗现走逐回合指令模式）。</summary>
        public BattleSession session;
        public string questId, questName;
    }

    public class UseItemOutcome
    {
        public string effect; public int value;
        public string morphId; public PetInfo capturedPet; public string teleportMapId;
        public string fashionId;
    }

    public class TurnInOutcome
    {
        public long exp, gold;
        public List<RewardItem> items;
        public List<string> grantedPetDefIds;
        public bool leveledUp; public int newLevel;
    }

    public class SkillState { public string skillId; public int skillLevel; public bool learned, canLearn; }

    // ── 星穹秘境 ──

    public class DungeonRewardPreview { public long exp, gold; public List<RewardItem> items; }

    public class DungeonStageInfo
    {
        public string stageId, name, description;
        public bool isBoss;
        public List<string> enemyNames;
        public int starTurnLimit, dailyLimit, todayUsed;
        /// <summary>0锁定 1可挑战 2已通关</summary>
        public int state;
        public int stars;
        public bool canSweep;
        public DungeonRewardPreview firstClearReward, repeatReward;
    }

    public class DungeonChapterInfo
    {
        public string chapterId, name, description;
        public int minLevel;
        public bool unlocked;
        public List<DungeonStageInfo> stages;
    }

    public class DungeonInfo { public List<DungeonChapterInfo> chapters; }

    public class DungeonBattleOutcome
    {
        public BattleResult battle;
        public int stars, bestStars;
        public bool firstClear;
        public List<RewardItem> firstClearItems;
        public int todayUsed, dailyLimit;
    }

    public class DungeonSweepOutcome
    {
        public BattleReward reward;
        public List<QuestProgressUpdate> questUpdates;
        public int todayUsed, dailyLimit;
    }

    public class MorphState
    {
        public string activeMorphId; public int secondsLeft;
        public List<string> unlockedMorphIds;
    }

    // ── 时装 ──

    public class FashionEntry
    {
        public string fashionId, name, description, appearanceId;
        /// <summary>品质 1-3</summary>
        public int quality;
        public double attackPct, defensePct, hpPct, speedPct;
        public bool owned, equipped;
    }

    public class FashionList
    {
        public List<FashionEntry> fashions;
        public string equippedFashionId;
    }

    public class FashionActionOutcome
    {
        public string equippedFashionId;
        public string appearanceId;
        public Stats stats;
    }
}
