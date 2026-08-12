using System;
using System.Collections.Generic;

namespace Aetherwing.Godot.Battle
{
    // 与服务端 BattleReport JSON (camelCase) 对应的回放模型（平移自 Unity，去掉 [Serializable]）。

    public static class BattleEventTypes
    {
        public const int Damage = 0, Heal = 1, MpCost = 2, Crit = 3, Combo = 4,
            BuffApply = 5, BuffExpire = 6, BuffTick = 7, Cleanse = 8, Summon = 9,
            MorphTrigger = 10, MorphExpire = 11, Stunned = 12, Idle = 13, Death = 14,
            ItemUse = 15, Flee = 16;
    }

    public class ReportEvent
    {
        public int type;
        public string targetId;
        public int value;
        public string param;
    }

    public class ReportAction
    {
        public int turn;
        public string actorId;
        public string skillId;
        public List<ReportEvent> events;
    }

    public class ReportUnit
    {
        public string unitId, name, appearanceId;
        public int kind;   // 0角色 1宠物 2怪物 3召唤物
        public int team;
        public int hp, maxHp, mp, maxMp, speed;
        /// <summary>五行（metal|wood|water|fire|earth|none），老战报为空。</summary>
        public string element;
        /// <summary>三型/宝宝（normal|elite|variant|baby），老战报为空。</summary>
        public string rank;
        public int level;
    }

    public class Report
    {
        public string battleId;
        public int seed;
        public List<ReportUnit> initialUnits;
        public List<ReportAction> actions;
        public int result;
        public int turns;
    }

    /// <summary>地图场景与战斗场景之间传递数据的静态信箱（平移自 Unity）。</summary>
    public static class BattleContext
    {
        public static string PendingReportJson;
        public static Network.BattleReward PendingReward;
        /// <summary>宝宝捕捉资格（结算面板关闭前弹【捕捉/放弃】）。</summary>
        public static Network.CaptureOffer PendingCaptureOffer;
        public static Action OnBattleFinished;

        /// <summary>交互式战斗会话；非空时 BattleDirector 走逐回合指令模式（优先于 PendingReportJson）。</summary>
        public static Network.BattleSession PendingSession;
        /// <summary>交互战斗结束时的任务进度（回地图刷新会话后再 Toast）。</summary>
        public static System.Collections.Generic.List<Network.QuestProgressUpdate> PendingQuestUpdates;
    }
}
