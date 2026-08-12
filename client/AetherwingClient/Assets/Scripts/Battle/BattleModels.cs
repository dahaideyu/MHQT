using System;
using System.Collections.Generic;

namespace Aetherwing.Client.Battle
{
    // 与服务端 BattleReport JSON (camelCase) 对应的回放模型。

    public static class BattleEventTypes
    {
        public const int Damage = 0, Heal = 1, MpCost = 2, Crit = 3, Combo = 4,
            BuffApply = 5, BuffExpire = 6, BuffTick = 7, Cleanse = 8, Summon = 9,
            MorphTrigger = 10, MorphExpire = 11, Stunned = 12, Idle = 13, Death = 14;
    }

    [Serializable]
    public class ReportEvent
    {
        public int type;
        public string targetId;
        public int value;
        public string param;
    }

    [Serializable]
    public class ReportAction
    {
        public int turn;
        public string actorId;
        public string skillId;
        public List<ReportEvent> events;
    }

    [Serializable]
    public class ReportUnit
    {
        public string unitId, name, appearanceId;
        public int kind;   // 0角色 1宠物 2怪物 3召唤物
        public int team;
        public int hp, maxHp, mp, maxMp, speed;
    }

    [Serializable]
    public class Report
    {
        public string battleId;
        public int seed;
        public List<ReportUnit> initialUnits;
        public List<ReportAction> actions;
        public int result;
        public int turns;
    }

    /// <summary>地图场景与战斗场景之间传递数据的静态信箱。</summary>
    public static class BattleContext
    {
        public static string PendingReportJson;
        public static Network.BattleReward PendingReward;
        public static Action OnBattleFinished;
    }
}
