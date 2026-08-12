using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace Aetherwing.Client.Battle
{
    /// <summary>
    /// 战报回放器：把服务端 BattleReport 逐 Action / 逐 Event 播放成画面。
    /// 场景里只需要一个空物体挂本组件，单位与UI全部程序化生成。
    /// </summary>
    public class BattleDirector : MonoBehaviour
    {
        [Header("节奏")]
        public float actionInterval = 0.55f;   // 动作之间的间隔
        public float hitInterval = 0.18f;      // 连击各段间隔

        private readonly Dictionary<string, BattleUnitView> _views = new Dictionary<string, BattleUnitView>();
        private BattleHud _hud;
        private Report _report;

        private void Start()
        {
            _hud = BattleHud.Create();

            if (string.IsNullOrEmpty(BattleContext.PendingReportJson))
            {
                Debug.LogError("[Battle] 没有待播放的战报");
                Finish();
                return;
            }

            _report = JsonConvert.DeserializeObject<Report>(BattleContext.PendingReportJson);
            BattleContext.PendingReportJson = null;

            SpawnUnits();
            StartCoroutine(PlayReport());
        }

        private void SpawnUnits()
        {
            int[] teamCount = { 0, 0 };
            foreach (var u in _report.initialUnits)
            {
                var view = BattleUnitView.Create(u, teamCount[u.team]);
                teamCount[u.team]++;
                _views[u.unitId] = view;
            }
        }

        private IEnumerator PlayReport()
        {
            yield return new WaitForSeconds(0.6f); // 开场镜头停顿

            int currentTurn = 0;
            foreach (var action in _report.actions)
            {
                if (action.turn != currentTurn)
                {
                    currentTurn = action.turn;
                    _hud.ShowTurn(currentTurn);
                    yield return new WaitForSeconds(0.35f);
                }
                yield return PlayAction(action);
                yield return new WaitForSeconds(actionInterval);
            }

            _hud.ShowResult(_report.result == 1, BattleContext.PendingReward, Finish);
        }

        private IEnumerator PlayAction(ReportAction action)
        {
            if (!_views.TryGetValue(action.actorId, out var actor)) yield break;

            // 施法者亮相：技能名横幅 + 前移姿态
            Data.SkillConfig skill = null;
            if (action.skillId != null) Data.ConfigLoader.Skills.TryGetValue(action.skillId, out skill);
            if (skill != null) _hud.ShowSkillBanner(actor.UnitName, skill.name);
            actor.PlayAttackPose();

            int comboCount = 0;
            foreach (var ev in action.events)
            {
                _views.TryGetValue(ev.targetId ?? "", out var target);

                switch (ev.type)
                {
                    case BattleEventTypes.Combo:
                        comboCount = ev.value;
                        _hud.ShowCombo(comboCount);
                        break;

                    case BattleEventTypes.Damage:
                        if (target != null)
                        {
                            bool isCrit = HasFollowingCrit(action.events, ev);
                            target.ApplyDamage(ev.value, isCrit);
                            VfxPlayer.SpawnForSkill(target.transform.position + Vector3.up * 1.3f, skill);
                            if (isCrit) _hud.FlashCrit();
                        }
                        yield return new WaitForSeconds(hitInterval);
                        break;

                    case BattleEventTypes.Heal:
                        if (target != null)
                        {
                            target.ApplyHeal(ev.value);
                            VfxPlayer.SpawnForSkill(target.transform.position + Vector3.up * 1.3f, skill);
                        }
                        yield return new WaitForSeconds(hitInterval);
                        break;

                    case BattleEventTypes.BuffTick:
                        target?.ApplyDamage(ev.value, false, isDot: true);
                        yield return new WaitForSeconds(hitInterval);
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
                        yield return new WaitForSeconds(0.3f);
                        break;

                    case BattleEventTypes.MorphTrigger:
                        if (target != null)
                        {
                            target.ShowStatusText("变身!");
                            VfxPlayer.Spawn(target.transform.position + Vector3.up * 1.3f, "vfx_morph_burst");
                        }
                        break;

                    case BattleEventTypes.Stunned:
                        target?.ShowStatusText("眩晕");
                        break;

                    case BattleEventTypes.Idle:
                        target?.ShowStatusText("发呆…");
                        break;

                    case BattleEventTypes.MorphExpire:
                        target?.ShowStatusText("变身解除");
                        break;

                    case BattleEventTypes.Death:
                        if (target != null) yield return target.PlayDeath();
                        break;
                }
            }

            actor.ResetPose();
        }

        /// <summary>Crit 事件总是紧跟在它对应的 Damage 事件之后。</summary>
        private static bool HasFollowingCrit(List<ReportEvent> events, ReportEvent damageEvent)
        {
            int idx = events.IndexOf(damageEvent);
            return idx + 1 < events.Count
                && events[idx + 1].type == BattleEventTypes.Crit
                && events[idx + 1].targetId == damageEvent.targetId;
        }

        private void SpawnSummon(ReportEvent ev)
        {
            var unit = new ReportUnit
            {
                unitId = ev.targetId,
                name = "召唤物",
                appearanceId = "app_sum_rockgolem", // Demo 仅一种召唤物（岩偶）
                team = 0,
                hp = 1, maxHp = 1,
                kind = 3
            };
            // 召唤物的初始血量在战报快照外，回放时用占位exterior；伤害事件会更新血条
            int count = 0;
            foreach (var v in _views.Values) if (v.Team == 0) count++;
            var view = BattleUnitView.Create(unit, count);
            _views[ev.targetId] = view;
            VfxPlayer.Spawn(view.transform.position + Vector3.up * 1.3f, "vfx_summon");
        }

        private void Finish()
        {
            var cb = BattleContext.OnBattleFinished;
            BattleContext.OnBattleFinished = null;
            BattleContext.PendingReward = null;
            cb?.Invoke();
        }
    }
}
