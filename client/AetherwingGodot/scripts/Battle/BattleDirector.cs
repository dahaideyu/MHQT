using System.Collections.Generic;
using Godot;
using Newtonsoft.Json;
using Aetherwing.Godot.Data;

namespace Aetherwing.Godot.Battle
{
    /// <summary>
    /// 战报回放器（对应 Unity 版 BattleDirector）：把服务端 BattleReport 逐 Action / 逐 Event 播成画面。
    /// Unity 协程 → Godot async/await + GetTree().CreateTimer。单位与 HUD 全程序化生成。
    /// </summary>
    public partial class BattleDirector : Node3D
    {
        public float ActionInterval = 0.19f;
        public float HitInterval = 0.18f;

        private readonly Dictionary<string, BattleUnitView> _views = new Dictionary<string, BattleUnitView>();
        private BattleHud _hud;
        private Report _report;

        // ── 交互模式状态 ──
        private Network.BattleSession _session;   // 非空 = 逐回合指令模式
        private bool _auto;                       // 自动战斗开关
        private bool _awaitingCommand;            // 正在等玩家点按钮/选目标
        private string _selectedTargetId;         // 敌方目标（普攻 / enemy_single 技能用）
        private string _selectedAllyId;           // 己方目标（道具 / ally_single 技能用）
        private MeshInstance3D _targetMarker;     // 脚下红色选中环（Label3D 默认字体缺 ▼ 字形，改用网格）
        private MeshInstance3D _allyMarker;       // 脚下绿色己方选中环
        private MeshInstance3D _actorMarker;      // 脚下青色行动者环（本体/宠物轮流下指令时指示当前是谁）
        private System.Threading.Tasks.TaskCompletionSource<PlayerCmd> _cmdTcs;
        private Network.BattlePending _lastPending;   // 当前等待中的指令描述（道具面板/测试钩子用）
        private int _bannerTurn;

        private struct PlayerCmd
        {
            public bool auto;
            public string skillId;
            public string targetId;
            public string itemId;   // 非空 = 使用道具
            public bool flee;       // true = 逃跑
        }

        private SignalAwaiter Wait(double s) =>
            ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);

        public override async void _Ready()
        {
            _hud = BattleHud.Create(this);

            // 交互式会话优先
            if (BattleContext.PendingSession != null)
            {
                _session = BattleContext.PendingSession;
                BattleContext.PendingSession = null;
                var units = JsonConvert.DeserializeObject<List<ReportUnit>>(_session.initialUnitsJson);
                SpawnUnitsFrom(units);
                await RunInteractive();
                return;
            }

            if (string.IsNullOrEmpty(BattleContext.PendingReportJson))
            {
                GD.PrintErr("[Battle] 没有待播放的战报");
                Finish();
                return;
            }

            _report = JsonConvert.DeserializeObject<Report>(BattleContext.PendingReportJson);
            BattleContext.PendingReportJson = null;

            SpawnUnitsFrom(_report.initialUnits);
            await PlayReport();
        }

        private void SpawnUnitsFrom(List<ReportUnit> units)
        {
            int[] teamCount = { 0, 0 };
            foreach (var u in units)
            {
                _views[u.unitId] = BattleUnitView.Create(this, u, teamCount[u.team]);
                teamCount[u.team]++;
            }
        }

        private async System.Threading.Tasks.Task PlayReport()
        {
            await Wait(0.6); // 开场停顿
            await PlayActionList(_report.actions);
            _hud.ShowResult(_report.result == 1, BattleContext.PendingReward, Finish);
        }

        /// <summary>逐动作播放（回放整场与交互分段共用）。回合横幅跨段连续。</summary>
        private async System.Threading.Tasks.Task PlayActionList(List<ReportAction> actions)
        {
            if (actions == null) return;
            foreach (var action in actions)
            {
                if (action.turn != _bannerTurn)
                {
                    _bannerTurn = action.turn;
                    _hud.ShowTurn(_bannerTurn);
                    await Wait(0.35);
                }
                await PlayAction(action);
                await Wait(ActionInterval);
            }
        }

        // ── 交互式主循环：播段 → 等指令 → act → 播下一段 ──

        private async System.Threading.Tasks.Task RunInteractive()
        {
            await Wait(0.6);
            var seg = _session.segment;

            while (true)
            {
                var actions = JsonConvert.DeserializeObject<List<ReportAction>>(seg.actionsJson ?? "[]");
                await PlayActionList(actions);

                if (seg.over)
                {
                    BattleOver = true;
                    _hud.HideCommandBar();
                    HideTargetMarker();
                    HideAllyMarker();
                    HideActorMarker();
                    BattleContext.PendingReward = seg.reward;
                    BattleContext.PendingCaptureOffer = seg.captureOffer;
                    BattleContext.PendingQuestUpdates = seg.questUpdates;
                    _hud.ShowResult(seg.result == 1, seg.reward, Finish, seg.fled);
                    return;
                }

                var cmd = await AwaitCommand(seg.pending);

                Network.ApiResponse<Network.BattleSegment> resp = null;
                try
                {
                    var session = Core.GameManager.Instance.Session;
                    resp = await Network.GameApi.BattleAct(
                        session.CharacterId, _session.battleId, cmd.auto, cmd.skillId, cmd.targetId,
                        cmd.itemId, cmd.flee);
                }
                catch (System.Exception ex)
                {
                    GD.PrintErr($"[Battle] act 异常: {ex.Message}");
                }

                if (resp == null || !resp.Ok)
                {
                    if (resp != null && resp.code == 2951) // 会话过期：无奖励退场
                    {
                        _hud.ShowNotice("战斗已过期");
                        await Wait(0.9);
                        Finish();
                        return;
                    }
                    _hud.ShowNotice(resp?.message ?? "网络异常，请重试");
                    _auto = false; // 出错退回手动，避免自动重试风暴
                    continue;      // pending 未消耗，重新等指令
                }

                seg = resp.data;
            }
        }

        private async System.Threading.Tasks.Task<PlayerCmd> AwaitCommand(Network.BattlePending pending)
        {
            EnsureTargetValid();
            EnsureAllyValid(pending?.actorUnitId);

            if (_auto)
            {
                _hud.ShowAutoIndicator(() => _auto = false);
                await Wait(0.35); // 自动节奏停顿，期间可点「手动」
                if (_auto) return new PlayerCmd { auto = true };
            }

            _awaitingCommand = true;
            _lastPending = pending;
            UpdateTargetMarker();
            UpdateAllyMarker();
            UpdateActorMarker(pending?.actorUnitId);
            string actorName = pending?.actorUnitId != null
                && _views.TryGetValue(pending.actorUnitId, out var av) && IsInstanceValid(av)
                    ? av.UnitName : null;
            _cmdTcs = new System.Threading.Tasks.TaskCompletionSource<PlayerCmd>();
            _hud.ShowCommandBar(pending, actorName, AllyTargetName(),
                onSkill: s => _cmdTcs?.TrySetResult(new PlayerCmd
                {
                    skillId = s.skillId,
                    // 单体技才需要手选目标：打人发敌方选中，救人发己方选中，群体/自身技一律不发
                    targetId = s.targetType switch
                    {
                        "enemy_single" => _selectedTargetId,
                        "ally_single" => _selectedAllyId,
                        _ => null
                    }
                }),
                onBasic: () => _cmdTcs?.TrySetResult(new PlayerCmd { targetId = _selectedTargetId }),
                onAuto: () => { _auto = true; _cmdTcs?.TrySetResult(new PlayerCmd { auto = true }); },
                onItem: i => _cmdTcs?.TrySetResult(new PlayerCmd { itemId = i.itemId, targetId = _selectedAllyId }),
                onFlee: () => _cmdTcs?.TrySetResult(new PlayerCmd { flee = true }));

            _hud.UpdateEnemyTarget(EnemyTargetName());
            var cmd = await _cmdTcs.Task;
            _cmdTcs = null;
            _awaitingCommand = false;
            _hud.HideCommandBar();
            HideTargetMarker();
            HideAllyMarker();
            HideActorMarker();
            return cmd;
        }

        /// <summary>测试钩子：等待指令时强制切自动并立即提交（截图测试驱动全流程用）。</summary>
        public void ForceAuto()
        {
            _auto = true;
            _cmdTcs?.TrySetResult(new PlayerCmd { auto = true });
        }

        /// <summary>测试钩子：提交一次逃跑指令。返回 false = 当前不在等待指令（可安全每帧调用）。</summary>
        public bool ForceFlee() => _cmdTcs?.TrySetResult(new PlayerCmd { flee = true }) ?? false;

        /// <summary>测试钩子：把己方目标切到"不是当前行动者"的队友（截图验收隔位补人用）。返回选中的 unitId。</summary>
        public string ForceSelectOtherAlly()
        {
            if (!_awaitingCommand) return null;
            foreach (var kv in _views)
            {
                var v = kv.Value;
                if (v.Team != 0 || v.IsDead || !IsInstanceValid(v)) continue;
                if (kv.Key == _lastPending?.actorUnitId) continue;
                _selectedAllyId = kv.Key;
                UpdateAllyMarker();
                _hud.UpdateItemPickerTarget(AllyTargetName());
                return kv.Key;
            }
            return null;
        }

        /// <summary>测试钩子：打开道具选择面板（截图验收用）。返回 false = 当前没有可用道具。</summary>
        public bool ForceOpenItemPicker()
        {
            if (!_awaitingCommand || _lastPending?.items == null || _lastPending.items.Count == 0) return false;
            _hud.OpenItemPicker(_lastPending, i => _cmdTcs?.TrySetResult(new PlayerCmd { itemId = i.itemId }));
            return true;
        }

        /// <summary>测试钩子：战报已播到结束、结算面板已弹出。截图测试据此等真实结束，
        /// 不靠固定秒数赌——战斗长度受三型 roll（精英/变异血量翻倍）影响，本就不定。</summary>
        public bool BattleOver { get; private set; }

        // ── 目标选择：等待指令期间点击敌方单位 ──

        public override void _UnhandledInput(InputEvent @event)
        {
            if (!_awaitingCommand) return;
            if (@event is not InputEventMouseButton mb || !mb.Pressed || mb.ButtonIndex != MouseButton.Left) return;

            var cam = GetViewport().GetCamera3D();
            if (cam == null) return;

            // 敌我都可点：命中敌方=换攻击目标，命中己方=换道具/治疗目标，各记各的互不覆盖
            BattleUnitView best = null;
            string bestId = null;
            float bestDist = 110f; // 命中半径（像素）
            foreach (var kv in _views)
            {
                var v = kv.Value;
                if (v.IsDead || !IsInstanceValid(v)) continue;
                if (cam.IsPositionBehind(v.GlobalPosition)) continue;
                float d = cam.UnprojectPosition(v.GlobalPosition + Vector3.Up * v.CenterY).DistanceTo(mb.Position);
                if (d < bestDist) { bestDist = d; best = v; bestId = kv.Key; }
            }

            if (bestId != null)
            {
                if (best.Team == 0) _selectedAllyId = bestId;
                else _selectedTargetId = bestId;
                UpdateTargetMarker();
                UpdateAllyMarker();
                _hud.UpdateItemPickerTarget(AllyTargetName());
                _hud.UpdateEnemyTarget(EnemyTargetName());
                GetViewport().SetInputAsHandled();
            }
        }

        /// <summary>当前己方目标的显示名（用于道具面板的"对谁使用"）。</summary>
        private string AllyTargetName() =>
            _selectedAllyId != null && _views.TryGetValue(_selectedAllyId, out var v) && IsInstanceValid(v)
                ? v.UnitName : null;

        private string EnemyTargetName() =>
            _selectedTargetId != null && _views.TryGetValue(_selectedTargetId, out var v) && IsInstanceValid(v)
                ? v.UnitName : null;

        private void EnsureTargetValid()
        {
            if (_selectedTargetId != null &&
                _views.TryGetValue(_selectedTargetId, out var cur) &&
                IsInstanceValid(cur) && !cur.IsDead && cur.Team != 0)
                return;

            _selectedTargetId = null;
            foreach (var kv in _views)
                if (kv.Value.Team != 0 && !kv.Value.IsDead && IsInstanceValid(kv.Value))
                {
                    _selectedTargetId = kv.Key;
                    break;
                }
        }

        /// <summary>己方目标失效（没选过/已阵亡）时回落到当前行动单位，与服务端的缺省规则一致。</summary>
        private void EnsureAllyValid(string actorUnitId)
        {
            if (_selectedAllyId != null &&
                _views.TryGetValue(_selectedAllyId, out var cur) &&
                IsInstanceValid(cur) && !cur.IsDead && cur.Team == 0)
                return;

            _selectedAllyId = actorUnitId;
        }

        private void UpdateTargetMarker()
        {
            if (_targetMarker == null)
            {
                _targetMarker = new MeshInstance3D
                {
                    Mesh = new TorusMesh { InnerRadius = 0.62f, OuterRadius = 0.78f },
                    MaterialOverride = new StandardMaterial3D
                    {
                        AlbedoColor = new Color(1f, 0.32f, 0.2f, 0.9f),
                        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    },
                    Scale = new Vector3(1f, 0.12f, 1f), // 压扁成地面环
                };
                AddChild(_targetMarker);
            }

            if (_awaitingCommand && _selectedTargetId != null &&
                _views.TryGetValue(_selectedTargetId, out var v) && IsInstanceValid(v))
            {
                _targetMarker.Visible = true;
                _targetMarker.GlobalPosition = v.GlobalPosition + Vector3.Up * 0.08f;
                _targetMarker.Scale = RingScale(v, 1f); // 环随体型缩放，否则小体型宠物被环套住
            }
            else
            {
                _targetMarker.Visible = false;
            }
        }

        /// <summary>地面环的缩放：以 2.6m 体高为基准等比缩放，压扁成椭圆贴地。</summary>
        private static Vector3 RingScale(BattleUnitView v, float k)
        {
            float s = k * Mathf.Max(0.55f, v.BodyHeight / 2.6f);
            return new Vector3(s, 0.12f, s);
        }

        private void HideTargetMarker()
        {
            if (_targetMarker != null && IsInstanceValid(_targetMarker))
                _targetMarker.Visible = false;
        }

        /// <summary>
        /// 己方目标的绿色光环。**挂在头顶而不是脚下**：本体与出战宠的站位只差 2.2m 深度，
        /// 脚底投影到屏幕上几乎重合（人物看着靠上只是立绘更高），脚下环怎么调尺寸都分不清指的是谁；
        /// 头顶高度上两者的名字条本就明显分离，光环挂这里才读得出目标（见 bug-212）。
        /// </summary>
        private void UpdateAllyMarker()
        {
            if (_allyMarker == null)
            {
                _allyMarker = new MeshInstance3D
                {
                    Mesh = new TorusMesh { InnerRadius = 0.34f, OuterRadius = 0.46f },
                    MaterialOverride = new StandardMaterial3D
                    {
                        AlbedoColor = new Color(0.35f, 1f, 0.45f, 0.85f),
                        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    },
                    Scale = new Vector3(1f, 0.12f, 1f),
                };
                AddChild(_allyMarker);
            }

            if (_awaitingCommand && _selectedAllyId != null &&
                _views.TryGetValue(_selectedAllyId, out var v) && IsInstanceValid(v))
            {
                _allyMarker.Visible = true;
                _allyMarker.GlobalPosition = v.GlobalPosition + Vector3.Up * (v.HeadY - 0.6f); // 名字条下方
            }
            else
            {
                _allyMarker.Visible = false;
            }
        }

        private void HideAllyMarker()
        {
            if (_allyMarker != null && IsInstanceValid(_allyMarker))
                _allyMarker.Visible = false;
        }

        /// <summary>本方可操控单位不止一个（本体+出战宠），行动者脚下打青色环区分于红色选中环。</summary>
        private void UpdateActorMarker(string actorUnitId)
        {
            if (_actorMarker == null)
            {
                _actorMarker = new MeshInstance3D
                {
                    Mesh = new TorusMesh { InnerRadius = 0.68f, OuterRadius = 0.84f },
                    MaterialOverride = new StandardMaterial3D
                    {
                        AlbedoColor = new Color(0.35f, 0.9f, 1f, 0.85f),
                        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    },
                    Scale = new Vector3(1f, 0.12f, 1f),
                };
                AddChild(_actorMarker);
            }

            if (actorUnitId != null && _views.TryGetValue(actorUnitId, out var v) && IsInstanceValid(v))
            {
                _actorMarker.Visible = true;
                _actorMarker.GlobalPosition = v.GlobalPosition + Vector3.Up * 0.06f;
                _actorMarker.Scale = RingScale(v, 1f);
            }
            else
            {
                _actorMarker.Visible = false;
            }
        }

        private void HideActorMarker()
        {
            if (_actorMarker != null && IsInstanceValid(_actorMarker))
                _actorMarker.Visible = false;
        }

        private async System.Threading.Tasks.Task PlayAction(ReportAction action)
        {
            if (!_views.TryGetValue(action.actorId, out var actor)) return;

            SkillConfig skill = null;
            if (action.skillId != null) ConfigLoader.Skills.TryGetValue(action.skillId, out skill);
            if (skill != null) _hud.ShowSkillBanner(actor.UnitName, skill.name);

            if (action.events == null) return;
            bool utility = action.events.Exists(e => e.type is BattleEventTypes.ItemUse or BattleEventTypes.Flee);
            bool performed = false;
            int combo = 0;

            foreach (var ev in action.events)
            {
                _views.TryGetValue(ev.targetId ?? "", out var target);

                // The server can prefix an ordinary turn with poison/expiry events.
                // Start only at the first actionable event, once per combo wave.
                bool nextWave = ev.type == BattleEventTypes.Combo && ev.value > combo;
                bool impact = ev.type is BattleEventTypes.Damage or BattleEventTypes.Heal
                    or BattleEventTypes.Combo or BattleEventTypes.Summon ||
                    (skill != null && ev.type is (BattleEventTypes.BuffApply or BattleEventTypes.Cleanse));
                if (!utility && !actor.IsDead && impact && (!performed || nextWave))
                {
                    bool close = target != null && target.Team != actor.Team &&
                        (ev.type is BattleEventTypes.Damage or BattleEventTypes.Combo) &&
                        (string.IsNullOrEmpty(action.skillId) || IsContactSkill(skill));
                    await actor.Strike(target, close, performed);
                    performed = true;
                    if (nextWave) combo = ev.value;
                }

                switch (ev.type)
                {
                    case BattleEventTypes.Combo:
                        _hud.ShowCombo(ev.value);
                        break;

                    case BattleEventTypes.Damage:
                        if (target != null)
                        {
                            bool isCrit = HasFollowingCrit(action.events, ev);
                            target.ApplyDamage(ev.value, isCrit);
                            VfxPlayer.SpawnForSkill(this, actor.ContactPoint(target), skill);
                            if (isCrit) _hud.FlashCrit();
                            // 五行克制标记（服务端写在 Damage 事件 Param）
                            if (ev.param == "elem:strong") target.ShowStatusText("克制!");
                            else if (ev.param == "elem:weak") target.ShowStatusText("抵抗…");
                        }
                        if (actor.WeaponStrike) await actor.FollowThrough(HitInterval);
                        else await Wait(HitInterval);
                        break;

                    case BattleEventTypes.Heal:
                        if (target != null)
                        {
                            target.ApplyHeal(ev.value);
                            // skill==null 的治疗只可能来自道具，别落到默认的刀光特效上
                            if (skill == null)
                                VfxPlayer.Spawn(this, target.GlobalPosition + Vector3.Up * target.CenterY, "vfx_holylight");
                            else
                                VfxPlayer.SpawnForSkill(this, target.GlobalPosition + Vector3.Up * target.CenterY, skill);
                        }
                        await Wait(HitInterval);
                        break;

                    case BattleEventTypes.ItemUse:
                        if (target != null)
                        {
                            string itemName = ConfigLoader.Items.TryGetValue(ev.param ?? "", out var idef)
                                ? idef.name : ev.param;
                            _hud.ShowSkillBanner(target.UnitName, itemName);
                        }
                        await Wait(HitInterval);
                        break;

                    case BattleEventTypes.Flee:
                        if (target != null)
                            target.ShowStatusText(ev.value == 1 ? "逃跑成功!" : "逃跑失败…");
                        _hud.ShowNotice(ev.value == 1 ? "成功脱离战斗" : "没能逃掉…");
                        await Wait(0.5);
                        break;

                    case BattleEventTypes.BuffTick:
                        target?.ApplyDamage(ev.value, false, isDot: true);
                        await Wait(HitInterval);
                        break;

                    case BattleEventTypes.BuffApply:
                        target?.ShowBuffIcon(ev.param, true);
                        break;

                    case BattleEventTypes.BuffExpire:
                    case BattleEventTypes.Cleanse:
                        target?.ShowBuffIcon(ev.param, false);
                        break;

                    case BattleEventTypes.Summon:
                        SpawnSummon(ev);
                        await Wait(0.3);
                        break;

                    case BattleEventTypes.MorphTrigger:
                        if (target != null)
                        {
                            target.ShowStatusText("变身!");
                            VfxPlayer.Spawn(this, target.GlobalPosition + Vector3.Up * target.CenterY, "vfx_morph_burst");
                        }
                        break;

                    case BattleEventTypes.Stunned: target?.ShowStatusText("眩晕"); break;
                    case BattleEventTypes.Idle: target?.ShowStatusText("发呆…"); break;
                    case BattleEventTypes.MorphExpire: target?.ShowStatusText("变身解除"); break;

                    case BattleEventTypes.Death:
                        target?.PlayDeath();
                        await Wait(0.45);
                        break;
                }
            }

            if (performed) await actor.Recover();
        }

        internal static bool IsContactSkill(SkillConfig skill) =>
            skill?.targetType == "enemy_single" && skill.vfx is
                ("vfx_slash" or "vfx_triplestab" or "vfx_armorbreak" or
                 "vfx_golemsmash" or "vfx_shadowstrike" or "vfx_spiritclaw" or
                 "vfx_peck" or "vfx_hawkdive" or "vfx_bite");

        /// <summary>Crit 事件总是紧跟在它对应的 Damage 事件之后。</summary>
        private static bool HasFollowingCrit(List<ReportEvent> events, ReportEvent dmg)
        {
            int idx = events.IndexOf(dmg);
            return idx + 1 < events.Count
                && events[idx + 1].type == BattleEventTypes.Crit
                && events[idx + 1].targetId == dmg.targetId;
        }

        private void SpawnSummon(ReportEvent ev)
        {
            var unit = new ReportUnit
            {
                unitId = ev.targetId,
                name = "召唤物",
                appearanceId = "app_sum_rockgolem", // Demo 仅一种召唤物（岩偶）
                team = 0, hp = 1, maxHp = 1, kind = 3,
            };
            int count = 0;
            foreach (var v in _views.Values) if (v.Team == 0) count++;
            var view = BattleUnitView.Create(this, unit, count);
            _views[ev.targetId] = view;
            VfxPlayer.Spawn(this, view.GlobalPosition + Vector3.Up * view.CenterY, "vfx_summon");
        }

        private void Finish()
        {
            // 结算面板关闭后、离开战斗前：有宝宝捕捉资格先弹【捕捉/放弃】
            var offer = BattleContext.PendingCaptureOffer;
            if (offer != null)
            {
                BattleContext.PendingCaptureOffer = null;
                ShowCaptureDialog(offer);
                return;
            }
            FinishInternal();
        }

        private void FinishInternal()
        {
            var cb = BattleContext.OnBattleFinished;
            BattleContext.OnBattleFinished = null;
            BattleContext.PendingReward = null;
            BattleContext.PendingCaptureOffer = null;
            cb?.Invoke();
        }

        private void ShowCaptureDialog(Network.CaptureOffer offer)
        {
            var layer = new CanvasLayer { Layer = 60 };
            AddChild(layer);
            var root = new Control { AnchorRight = 1, AnchorBottom = 1 };
            layer.AddChild(root);

            var box = UI.UiFactory.CreateFramedPanel(root, "CaptureBox", new Vector2(560, 280));
            UI.UiFactory.CreateText(box, $"发现了{offer.monsterName}!", 30, new Vector2(0, 88),
                new Vector2(520, 44), HorizontalAlignment.Center, UI.UiFactory.TitleColor);
            UI.UiFactory.CreateText(box, $"战斗胜利获得捕捉资格——是否将它收服为宠物「{offer.petName}」？",
                18, new Vector2(0, 24), new Vector2(500, 60), HorizontalAlignment.Center, UI.UiFactory.SubTextColor);
            UI.UiFactory.CreateButton(box, "捕捉", new Vector2(-120, -80), new Vector2(180, 56),
                () => ResolveCapture(layer, offer, true), new Color(0.3f, 0.6f, 0.4f));
            UI.UiFactory.CreateButton(box, "放弃", new Vector2(120, -80), new Vector2(180, 56),
                () => ResolveCapture(layer, offer, false), new Color(0.45f, 0.45f, 0.5f));
        }

        private async void ResolveCapture(CanvasLayer layer, Network.CaptureOffer offer, bool accept)
        {
            try
            {
                var session = Core.GameManager.Instance.Session;
                var resp = await Network.GameApi.CaptureBaby(session.CharacterId, offer.captureId, accept);
                if (accept)
                    GD.Print(resp.Ok
                        ? $"[Capture] 已收服 {offer.petName}"
                        : $"[Capture] 捕捉失败: {resp.message}");
            }
            catch (System.Exception ex)
            {
                // 失败不阻塞离场（风险9）
                GD.PrintErr($"[Capture] 异常: {ex.Message}");
            }
            layer.QueueFree();
            FinishInternal();
        }
    }
}
