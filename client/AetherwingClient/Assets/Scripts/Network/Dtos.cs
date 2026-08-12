using System;
using System.Collections.Generic;

// 与服务端 Aetherwing.Shared.Dtos 对应的客户端模型（camelCase JSON）。
namespace Aetherwing.Client.Network
{
    [Serializable] public class LoginResult { public string token; public int userId; }

    [Serializable]
    public class CharacterSummary
    {
        public int id; public string name; public string classId;
        public int level; public string currentMapId;
    }

    [Serializable]
    public class Stats
    {
        public int hp, maxHp, mp, maxMp, attack, defense, speed;
        public double critRate, critDamage;
        public int statPoints;
    }

    [Serializable]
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
    }

    [Serializable]
    public class PetInfo
    {
        public int id; public string petDefId; public string nickname;
        public int level; public long exp, expToNext;
        public double aptitudeHp, aptitudeAttack, aptitudeDefense, aptitudeSpeed, growthRate;
        public int loyalty; public bool isFlying, isActive;
        public List<string> skillIds;
        public Stats stats;
    }

    [Serializable]
    public class InventoryItemInfo
    {
        public int id; public string itemDefId; public int quantity, slotIndex;
    }

    [Serializable]
    public class QuestState
    {
        public string questId; public int status, progress, required;
    }

    [Serializable]
    public class RewardItem { public string itemId; public int quantity; }

    [Serializable]
    public class BattleReward
    {
        public long exp, gold, petExp;
        public List<RewardItem> items;
        public bool leveledUp; public int newLevel; public bool petLeveledUp;
    }

    [Serializable]
    public class QuestProgressUpdate
    {
        public string questId, questName;
        public int progress, required, status;
    }

    [Serializable]
    public class BattleResult
    {
        public string reportJson;
        public int result;
        public BattleReward reward;
        public List<QuestProgressUpdate> questUpdates;
    }

    [Serializable]
    public class UseItemOutcome
    {
        public string effect; public int value;
        public string morphId; public PetInfo capturedPet; public string teleportMapId;
    }

    [Serializable]
    public class TurnInOutcome
    {
        public long exp, gold;
        public List<RewardItem> items;
        public List<string> grantedPetDefIds;
        public bool leveledUp; public int newLevel;
    }

    [Serializable]
    public class SkillState { public string skillId; public int skillLevel; public bool learned, canLearn; }

    [Serializable]
    public class MorphState
    {
        public string activeMorphId; public int secondsLeft;
        public List<string> unlockedMorphIds;
    }
}
