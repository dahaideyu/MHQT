using System.Collections.Generic;
using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Network;

namespace Aetherwing.Godot.UI
{
    /// <summary>
    /// 技能面板（阶段3 技能线深化配套）：展示本角色 7 技能线
    /// （门派共通 1/5/15 + 命途专属 10/25/40 + 50 级觉醒技），可学习/升级。
    /// 数据以服务端 /api/skill/mine 为准（learned/canLearn），名字/等级/消耗读配置表。
    /// </summary>
    public partial class SkillPanel : CanvasLayer
    {
        private static SkillPanel _active;
        private Control _root, _box;
        private readonly List<Node> _rows = new List<Node>();

        public static void Toggle()
        {
            if (_active != null && GodotObject.IsInstanceValid(_active)) { _active.QueueFree(); _active = null; return; }
            _active = new SkillPanel { Name = "SkillPanel", Layer = 120 };
            GameManager.Instance.GetTree().CurrentScene.AddChild(_active);
        }

        public override void _Ready()
        {
            _root = new Control { AnchorRight = 1, AnchorBottom = 1 };
            AddChild(_root);
            _box = UiFactory.CreateFramedPanel(_root, "Box", new Vector2(760, 660));
            UiFactory.CreateText(_box, "命途技能", 30, new Vector2(0, 292), new Vector2(300, 44),
                HorizontalAlignment.Center, UiFactory.TitleColor);
            UiFactory.CreateButton(_box, "×", new Vector2(348, 296), new Vector2(46, 46), () => Toggle(),
                new Color(0.6f, 0.25f, 0.25f));

            Refresh();
        }

        public override void _ExitTree()
        {
            if (_active == this) _active = null;
        }

        private async void Refresh()
        {
            try
            {
                var session = GameManager.Instance.Session;
                var resp = await GameApi.MySkills(session.CharacterId);
                if (!resp.Ok || !IsInstanceValid(this)) return;

                foreach (var r in _rows) r.QueueFree();
                _rows.Clear();

                int i = 0;
                foreach (var s in resp.data)
                {
                    if (!ConfigLoader.Skills.TryGetValue(s.skillId, out var def)) continue;

                    // 技能线分段：1/5/15=门派共通，10/25/40=命途专属，50=觉醒
                    string tier = def.learnLevel switch
                    {
                        <= 5 or 15 => "门派",
                        50 => "觉醒",
                        _ => "命途",
                    };
                    Color tierColor = tier switch
                    {
                        "觉醒" => new Color(1f, 0.75f, 0.3f),
                        "命途" => new Color(0.7f, 0.85f, 1f),
                        _ => new Color(1, 1, 1, 0.6f),
                    };

                    var row = UiFactory.CreatePanel(_box, "Skill_" + s.skillId, new Vector2(700, 72),
                        new Color(0.12f, 0.16f, 0.26f, s.learned ? 1f : 0.6f));
                    UiFactory.Reposition(row, new Vector2(700, 72), new Vector2(0, 218 - i * 80));
                    _rows.Add(row);

                    UiFactory.CreateText(row, $"[{tier}] {def.name}", 21, new Vector2(-150, 16),
                        new Vector2(400, 30), HorizontalAlignment.Left, tierColor);
                    string detail = def.skillType switch
                    {
                        "heal" => $"治疗 威力{def.power:0.0}",
                        "buff" => "增益",
                        "debuff" => "减益",
                        "summon" => "召唤",
                        _ => $"威力{def.power:0.0}" + (def.comboHits > 1 ? $"×{def.comboHits}" : ""),
                    };
                    UiFactory.CreateText(row, $"Lv.{def.learnLevel} 习得 · {detail} · MP{def.mpCost}" +
                        (def.cooldown > 0 ? $" · 冷却{def.cooldown}" : ""), 14, new Vector2(-150, -14),
                        new Vector2(430, 26), HorizontalAlignment.Left, new Color(1, 1, 1, 0.55f));

                    if (s.learned)
                    {
                        UiFactory.CreateText(row, $"已学 Lv.{s.skillLevel}", 17, new Vector2(275, 0),
                            new Vector2(140, 30), HorizontalAlignment.Right, new Color(0.5f, 1f, 0.5f));
                    }
                    else if (s.canLearn)
                    {
                        string skillId = s.skillId;
                        UiFactory.CreateButton(row, "学习", new Vector2(295, 0), new Vector2(90, 44),
                            () => Learn(skillId), new Color(0.85f, 0.6f, 0.2f));
                    }
                    else
                    {
                        UiFactory.CreateText(row, "未解锁", 17, new Vector2(275, 0),
                            new Vector2(140, 30), HorizontalAlignment.Right, new Color(1, 1, 1, 0.35f));
                    }
                    i++;
                }
            }
            catch (System.Exception ex)
            {
                GD.PrintErr($"[SkillPanel] 刷新失败: {ex.Message}");
            }
        }

        private async void Learn(string skillId)
        {
            try
            {
                var session = GameManager.Instance.Session;
                var resp = await GameApi.LearnSkill(session.CharacterId, skillId);
                ToastPanel.Show(resp.Ok ? "习得新技能！" : resp.message);
                if (resp.Ok)
                {
                    await session.RefreshCharacter();
                    Refresh();
                }
            }
            catch (System.Exception ex)
            {
                GD.PrintErr($"[SkillPanel] 学习失败: {ex.Message}");
            }
        }
    }
}
