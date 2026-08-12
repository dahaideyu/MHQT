using Aetherwing.Core.Battle.Models;
using Aetherwing.Core.Config;
using Aetherwing.Core.Config.Defs;

namespace Aetherwing.Core.Battle;

/// <summary>
/// 服务端权威战斗模拟器。输入双方单位，输出完整战报（动作/事件序列）。
/// 两种驱动方式：
/// ① Simulate() 一次性跑完（秘境/扫荡/平衡模拟）——全员 AI，行为与旧版完全一致；
/// ② RunUntilInputOrEnd() + TrySubmitPlayerAction()/TrySubmitItemAction()/TrySubmitFleeAction()/SubmitAutoAction()
///    交互推进——跑到 IsPlayerControlled 单位该行动时暂停等待指令，其余单位仍由 AI 驱动。
///    逃跑成功时战斗立即结束并置 Report.Fled（Result 恒 0：既不算胜也不按战败处理）。
/// 同一种子下"全程 SubmitAutoAction 的交互模式"与 Simulate() 战报逐字节一致（RNG 调用序列相同）。
/// </summary>
public class BattleEngine
{
    public const int MaxTurns = 30;

    private readonly ConfigDatabase _config;
    private readonly Random _rng;
    private readonly List<BattleUnit> _units;
    private readonly SkillExecutor _executor;
    private readonly BattleAI _ai;
    private readonly BattleReport _report;
    private int _turn;

    // ── 交互模式状态 ──
    private List<BattleUnit>? _turnOrder;   // 当前回合行动序列（回合开始时快照）
    private int _orderIndex;                // 下一个行动者下标
    private BattleUnit? _pendingActor;      // 等待玩家指令的单位
    private BattleAction? _pendingAction;   // 其部分构建的动作（已含 DOT 等前置事件）
    private bool _fled;                     // 玩家已逃离战场
    private bool _finalized;

    // ── 速度→行动次数（让"速度"不再是废属性）──
    // 每回合各存活单位按速度相对战场均值的倍率决定行动次数：基础 1 次，
    // 速度 ≥ 均值 × BonusActionRatio 的单位本回合多行动 1 次（封顶 MaxActionsPerTurn）。
    // 同一单位的 DOT/增益减益持续回合/变身持续回合/冷却 每回合只结算一次（在第 1 次行动时），
    // 追加行动只重复"出招"，不重复结算回合级状态——保证"冷却N≈N回合""状态R≈R回合"的
    // 玩家语义在速度差异下仍成立（否则快速单位会把自己的 buff/变身提前耗光）。
    private const double BonusActionRatio = 1.4;   // 速度达战场均值 1.4 倍 → 多 1 次行动
    private const int MaxActionsPerTurn = 2;        // 单回合行动次数上限（含基础 1 次）
    private readonly HashSet<string> _dotTickedThisRound = new();
    private readonly HashSet<string> _eodDoneThisRound = new();

    public IReadOnlyList<BattleUnit> Units => _units;
    public BattleReport Report => _report;
    public int CurrentTurn => _turn;
    public bool AwaitingInput => _pendingActor != null;
    public BattleUnit? PendingActor => _pendingActor;

    public BattleEngine(ConfigDatabase config, List<BattleUnit> team0, List<BattleUnit> team1, int? seed = null)
    {
        _config = config;
        int actualSeed = seed ?? Environment.TickCount;
        _rng = new Random(actualSeed);
        _units = new List<BattleUnit>();
        _units.AddRange(team0);
        _units.AddRange(team1);
        _executor = new SkillExecutor(config, _rng, _units);
        _ai = new BattleAI(config);
        _report = new BattleReport
        {
            Seed = actualSeed,
            InitialUnits = _units.Select(u => u.ToSnapshot()).ToList()
        };
    }

    /// <summary>跑完整场战斗（全员 AI）。</summary>
    public BattleReport Simulate()
    {
        while (!IsBattleOver() && _turn < MaxTurns)
            AdvanceTurn();

        FinalizeReport();
        return _report;
    }

    /// <summary>推进一个完整回合：所有存活单位按速度依次行动（全员 AI，不产生输入暂停）。</summary>
    public void AdvanceTurn()
    {
        _turn++;
        var order = BuildTurnOrder();

        foreach (var actor in order)
        {
            if (!actor.IsAlive) continue; // 可能在本回合前面被击杀
            if (IsBattleOver()) return;

            BeginActorAction(actor, allowPlayerInput: false);

            if (IsBattleOver()) break;
        }
    }

    /// <summary>
    /// 交互模式：推进战斗，直到需要玩家输入（返回 true）或战斗结束（返回 false，战报已定稿）。
    /// </summary>
    public bool RunUntilInputOrEnd()
    {
        if (_finalized) return false;
        if (_pendingActor != null) return true;

        while (true)
        {
            if (IsBattleOver()) break;

            if (_turnOrder == null || _orderIndex >= _turnOrder.Count)
            {
                if (_turn >= MaxTurns) break;
                _turn++;
                _turnOrder = BuildTurnOrder();
                _orderIndex = 0;
            }

            var actor = _turnOrder[_orderIndex++];
            if (!actor.IsAlive) continue;

            if (!BeginActorAction(actor, allowPlayerInput: true))
                return true; // 暂停等待玩家指令
        }

        FinalizeReport();
        return false;
    }

    /// <summary>
    /// 提交玩家指令。skillId=null 表示普通攻击；targetId=null 时单体目标由执行器按默认规则选取。
    /// 校验失败不消耗行动，返回错误文案供客户端提示。
    /// </summary>
    public (bool Ok, string? Error) TrySubmitPlayerAction(string? skillId, string? targetId)
    {
        var actor = _pendingActor;
        if (actor == null) return (false, "当前不在等待指令状态");

        var target = ResolveUnit(targetId);
        SkillDef? skill = null;

        if (skillId != null)
        {
            if (!actor.SkillIds.Contains(skillId) || !_config.Skills.TryGetValue(skillId, out skill))
                return (false, "未学会该技能");
            if (actor.Mp < skill.MpCost) return (false, "法力不足");
            if (actor.Cooldowns.GetValueOrDefault(skill.Id) > 0) return (false, "技能冷却中");
            if (skill.TargetType == "enemy_single" && target != null && (target.Team == actor.Team || !target.IsAlive))
                return (false, "目标无效");
            if (skill.TargetType == "ally_single" && target != null && (target.Team != actor.Team || !target.IsAlive))
                return (false, "目标无效");
        }
        else
        {
            if (target != null && (target.Team == actor.Team || !target.IsAlive))
                return (false, "目标无效");
            target ??= _units.Where(u => u.Team != actor.Team && u.IsAlive).OrderBy(u => u.Hp).FirstOrDefault();
            if (target == null) return (false, "没有可攻击的目标");
        }

        var action = _pendingAction!;
        _pendingActor = null;
        _pendingAction = null;

        if (skill != null)
        {
            action.SkillId = skill.Id;
            action.Events.AddRange(_executor.ExecuteSkill(actor, skill, target));
        }
        else
        {
            action.Events.AddRange(_executor.ExecuteBasicAttack(actor, target!));
        }

        if (_eodDoneThisRound.Add(actor.UnitId))
            EndOfRoundBookkeeping(actor, action.Events);
        _report.Actions.Add(action);
        return (true, null);
    }

    /// <summary>
    /// 提交"使用道具"指令：消耗行动者本次行动。targetId=己方受益单位（缺省/非法回落到行动者自己），
    /// 允许隔位补人（宠物先手时也能给本体嗑药）。道具归属/扣除由服务层校验并落库，
    /// 引擎只负责把效果与事件写进战报。
    /// </summary>
    public (bool Ok, string? Error) TrySubmitItemAction(string itemId, int healHp, int healMp, string? targetId = null)
    {
        var actor = _pendingActor;
        if (actor == null) return (false, "当前不在等待指令状态");
        if (healHp <= 0 && healMp <= 0) return (false, "该道具在战斗中没有效果");

        var target = ResolveUnit(targetId) ?? actor;
        if (target.Team != actor.Team || !target.IsAlive) return (false, "目标无效");

        var action = _pendingAction!;
        _pendingActor = null;
        _pendingAction = null;

        // ItemUse 挂在使用者身上（谁掏的药），效果事件挂在受益者身上（药进了谁的嘴）
        action.Events.Add(new BattleEvent
        {
            Type = BattleEventType.ItemUse,
            TargetId = actor.UnitId,
            Param = itemId
        });

        if (healHp > 0)
        {
            int before = target.Hp;
            target.Hp = Math.Min(target.MaxHp, target.Hp + healHp);
            action.Events.Add(new BattleEvent
            {
                Type = BattleEventType.Heal,
                TargetId = target.UnitId,
                Value = target.Hp - before
            });
        }

        if (healMp > 0)
        {
            int before = target.Mp;
            target.Mp = Math.Min(target.MaxMp, target.Mp + healMp);
            // MpCost 取负值 = 回复（复用既有事件类型，老客户端本就忽略该事件）
            action.Events.Add(new BattleEvent
            {
                Type = BattleEventType.MpCost,
                TargetId = target.UnitId,
                Value = -(target.Mp - before)
            });
        }

        if (_eodDoneThisRound.Add(actor.UnitId))
            EndOfRoundBookkeeping(actor, action.Events);
        _report.Actions.Add(action);
        return (true, null);
    }

    /// <summary>
    /// 提交"逃跑"指令：成功则整场战斗立即结束（Fled=true, Result=0）；失败则白白消耗本次行动。
    /// 成功率 = 我方存活均速 / 敌方存活均速 × 0.5，钳在 15%~90%——逃跑是全队行为，
    /// 故用队伍均速而不是当前行动单位的速度，免得"轮到宠物"和"轮到本体"时成功率跳来跳去。
    /// </summary>
    public (bool Ok, string? Error, bool Escaped) TrySubmitFleeAction()
    {
        var actor = _pendingActor;
        if (actor == null) return (false, "当前不在等待指令状态", false);

        var action = _pendingAction!;
        _pendingActor = null;
        _pendingAction = null;

        bool escaped = _rng.NextDouble() < FleeChance(actor.Team);
        action.Events.Add(new BattleEvent
        {
            Type = BattleEventType.Flee,
            TargetId = actor.UnitId,
            Value = escaped ? 1 : 0
        });

        if (escaped)
        {
            // 战斗到此为止：不再跑 EndOfAction（冷却/Buff 已无后续回合可言）
            _fled = true;
            _report.Actions.Add(action);
            return (true, null, true);
        }

        if (_eodDoneThisRound.Add(actor.UnitId))
            EndOfRoundBookkeeping(actor, action.Events);
        _report.Actions.Add(action);
        return (true, null, false);
    }

    private double FleeChance(int team)
    {
        double mine = AvgSpeed(team);
        double theirs = AvgSpeed(1 - team);
        return Math.Clamp(0.5 * mine / Math.Max(1.0, theirs), 0.15, 0.9);
    }

    private double AvgSpeed(int team)
    {
        var alive = _units.Where(u => u.Team == team && u.IsAlive).ToList();
        return alive.Count == 0 ? 1.0 : alive.Average(u => (double)u.EffectiveSpeed);
    }

    /// <summary>自动战斗：待输入单位这一步由 AI 代打（与批量模式同一套 AI，保证同种子战报一致）。</summary>
    public void SubmitAutoAction()
    {
        var actor = _pendingActor ?? throw new InvalidOperationException("当前不在等待指令状态");
        var action = _pendingAction!;
        _pendingActor = null;
        _pendingAction = null;

        AiAct(actor, action);
        if (_eodDoneThisRound.Add(actor.UnitId))
            EndOfRoundBookkeeping(actor, action.Events);
        _report.Actions.Add(action);
    }

    private List<BattleUnit> BuildTurnOrder()
    {
        // 新回合开始：重置每单位每回合的状态结算守卫
        _dotTickedThisRound.Clear();
        _eodDoneThisRound.Clear();

        var alive = _units.Where(u => u.IsAlive).ToList();
        if (alive.Count == 0) return new List<BattleUnit>();

        // 速度→行动次数：基础 1 次；速度 ≥ 战场均值 × BonusActionRatio 的单位本回合多行动 1 次。
        // 这让"高速脆皮刺客 / 高速先手怪"真正成立（见 cerebrum「速度是废属性」根因记录）。
        double avg = alive.Average(u => (double)u.EffectiveSpeed);
        int CountFor(BattleUnit u) =>
            (avg > 0 && u.EffectiveSpeed >= avg * BonusActionRatio) ? MaxActionsPerTurn : 1;

        // 交错排布：第 0 趟全体按速度各行动 1 次，第 1 趟只有"提速"单位再行动 1 次……
        // 追加行动落在所有人首轮行动之后，观感自然且种子可复现。
        var result = new List<BattleUnit>();
        for (int pass = 0; ; pass++)
        {
            var layer = alive.Where(u => CountFor(u) > pass)
                .OrderByDescending(u => u.EffectiveSpeed)
                .ThenBy(_ => _rng.Next()) // 同速随机，种子保证可回放
                .ToList();
            if (layer.Count == 0) break;
            result.AddRange(layer);
        }
        return result;
    }

    /// <summary>
    /// 单个单位的行动流程。返回 true = 行动完成；false = 该单位等待玩家指令
    /// （仅 allowPlayerInput 且 IsPlayerControlled 且未被控制/未死于 DOT 时发生）。
    /// </summary>
    private bool BeginActorAction(BattleUnit actor, bool allowPlayerInput)
    {
        var action = new BattleAction { Turn = _turn, ActorId = actor.UnitId };

        // 1. 回合开始钩子：持续伤害（每回合每单位仅 1 次：追加行动不重复掉 DOT）
        if (_dotTickedThisRound.Add(actor.UnitId))
            TickDots(actor, action.Events);
        if (!actor.IsAlive)
        {
            _report.Actions.Add(action);
            return true;
        }

        // 2. 控制判定
        if (actor.IsActionBlocked)
        {
            action.Events.Add(new BattleEvent { Type = BattleEventType.Stunned, TargetId = actor.UnitId });
        }
        // 3. 宠物低忠诚发呆
        else if (actor.Kind == UnitKind.Pet && actor.Loyalty < 30 && _rng.NextDouble() < 0.2)
        {
            action.Events.Add(new BattleEvent { Type = BattleEventType.Idle, TargetId = actor.UnitId });
        }
        // 4a. 玩家操控单位：暂停等待指令
        else if (allowPlayerInput && actor.IsPlayerControlled)
        {
            _pendingActor = actor;
            _pendingAction = action;
            return false;
        }
        // 4b. AI 选技能并执行
        else
        {
            AiAct(actor, action);
        }

        // 5. 回合级结算（冷却-1、Buff过期、变身回合数-1）：每回合每单位仅 1 次
        if (_eodDoneThisRound.Add(actor.UnitId))
            EndOfRoundBookkeeping(actor, action.Events);

        _report.Actions.Add(action);
        return true;
    }

    private void AiAct(BattleUnit actor, BattleAction action)
    {
        var skill = _ai.ChooseSkill(actor, _units);
        if (skill != null)
        {
            action.SkillId = skill.Id;
            action.Events.AddRange(_executor.ExecuteSkill(actor, skill));
        }
        else
        {
            var target = _units.Where(u => u.Team != actor.Team && u.IsAlive)
                .OrderBy(u => u.Hp).FirstOrDefault();
            if (target != null)
                action.Events.AddRange(_executor.ExecuteBasicAttack(actor, target));
        }
    }

    private BattleUnit? ResolveUnit(string? unitId) =>
        unitId == null ? null : _units.FirstOrDefault(u => u.UnitId == unitId);

    private void FinalizeReport()
    {
        if (_finalized) return;
        _finalized = true;
        _report.Turns = _turn;
        _report.Fled = _fled;
        _report.Result = !_fled && Team0Alive() ? 1 : 0; // 超时/逃跑按失败处理：超时时双方都活着→判负
        if (_turn >= MaxTurns && Team1Alive()) _report.Result = 0;
    }

    private void TickDots(BattleUnit actor, List<BattleEvent> events)
    {
        foreach (var buff in actor.Buffs.Where(b => b.TickDamage > 0).ToList())
        {
            int dmg = buff.TickDamage * buff.Stacks;
            actor.Hp = Math.Max(0, actor.Hp - dmg);
            events.Add(new BattleEvent { Type = BattleEventType.BuffTick, TargetId = actor.UnitId, Value = dmg, Param = buff.Def.Id });
            if (!actor.IsAlive)
            {
                events.Add(new BattleEvent { Type = BattleEventType.Death, TargetId = actor.UnitId });
                return;
            }
        }
    }

    /// <summary>回合级结算（每单位每回合仅 1 次，由各行动入口经 _eodDoneThisRound 守卫调用）。
    /// 冷却-1、Buff过期、变身回合数-1。追加行动不重复触发。</summary>
    private void EndOfRoundBookkeeping(BattleUnit actor, List<BattleEvent> events)
    {
        foreach (var key in actor.Cooldowns.Keys.ToList())
            if (actor.Cooldowns[key] > 0) actor.Cooldowns[key]--;

        foreach (var buff in actor.Buffs.ToList())
        {
            buff.RemainingTurns--;
            if (buff.RemainingTurns <= 0)
            {
                actor.Buffs.Remove(buff);
                events.Add(new BattleEvent { Type = BattleEventType.BuffExpire, TargetId = actor.UnitId, Param = buff.Def.Id });
            }
        }

        if (actor.MorphTurnsLeft > 0)
        {
            actor.MorphTurnsLeft--;
            if (actor.MorphTurnsLeft == 0 && actor.ActiveMorphId != null)
            {
                RevertMorph(actor);
                events.Add(new BattleEvent { Type = BattleEventType.MorphExpire, TargetId = actor.UnitId, Param = actor.ActiveMorphId });
                actor.ActiveMorphId = null;
            }
        }
    }

    /// <summary>战斗开始前应用变身：属性修正 + 追加技能。</summary>
    public static void ApplyMorph(BattleUnit unit, Config.Defs.MorphDef morph)
    {
        var m = morph.StatModifiers;
        unit.BaseAttack = Math.Max(1, (int)Math.Round(unit.BaseAttack * (1 + m.AttackPct)));
        unit.BaseDefense = Math.Max(1, (int)Math.Round(unit.BaseDefense * (1 + m.DefensePct)));
        unit.BaseSpeed = Math.Max(1, (int)Math.Round(unit.BaseSpeed * (1 + m.SpeedPct)));
        if (m.HpPct != 0)
        {
            unit.MaxHp = Math.Max(1, (int)Math.Round(unit.MaxHp * (1 + m.HpPct)));
            unit.Hp = Math.Min(unit.Hp, unit.MaxHp);
        }

        if (morph.SkillMode == "replace")
            unit.SkillIds = new List<string>(morph.GrantedSkills);
        else
            unit.SkillIds.AddRange(morph.GrantedSkills.Where(s => !unit.SkillIds.Contains(s)));

        unit.ActiveMorphId = morph.Id;
        unit.MorphTurnsLeft = morph.BattleDuration;
        unit.AppearanceId = morph.AppearanceId;
    }

    private void RevertMorph(BattleUnit unit)
    {
        if (unit.ActiveMorphId == null) return;
        var morph = _config.Morphs[unit.ActiveMorphId];
        var m = morph.StatModifiers;
        unit.BaseAttack = Math.Max(1, (int)Math.Round(unit.BaseAttack / (1 + m.AttackPct)));
        unit.BaseDefense = Math.Max(1, (int)Math.Round(unit.BaseDefense / (1 + m.DefensePct)));
        unit.BaseSpeed = Math.Max(1, (int)Math.Round(unit.BaseSpeed / (1 + m.SpeedPct)));
        foreach (var s in morph.GrantedSkills)
            unit.SkillIds.Remove(s);
    }

    public bool IsBattleOver() => _fled || !Team0Alive() || !Team1Alive();
    private bool Team0Alive() => _units.Any(u => u.Team == 0 && u.IsAlive);
    private bool Team1Alive() => _units.Any(u => u.Team == 1 && u.IsAlive);
}
