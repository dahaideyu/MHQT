using System;
using Godot;
using Aetherwing.Godot.Data;

namespace Aetherwing.Godot.Battle
{
    /// <summary>
    /// 战斗HUD（对应 Unity 版 BattleHud）：回合横幅、技能横幅、连击计数、暴击闪屏、
    /// 指令栏（普攻/技能/道具/逃跑/自动）+ 道具二级选择面板、结算面板（胜利/战败/脱离）。
    /// </summary>
    public partial class BattleHud : CanvasLayer
    {
        private Control _root;
        private Label _turnBanner, _skillBanner, _comboCounter;
        private Tween _comboTween, _skillTween;
        private ColorRect _critFlash;

        public static BattleHud Create(Node parent)
        {
            var hud = new BattleHud { Name = "BattleHud", Layer = 100 };
            parent.AddChild(hud);
            return hud;
        }

        public override void _Ready()
        {
            _root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
            _root.AnchorRight = 1; _root.AnchorBottom = 1;
            AddChild(_root);

            _critFlash = new ColorRect { Color = new Color(1, 1, 1, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
            _critFlash.AnchorRight = 1; _critFlash.AnchorBottom = 1;
            _root.AddChild(_critFlash);

            _turnBanner = MakeLabel(0, -330, 42, new Color(1, 1, 1, 0));
            _skillBanner = MakeLabel(0, -248, 36, new Color(0.9f, 0.85f, 0.4f, 0));
            _comboCounter = MakeLabel(0, -155, 44, new Color(1f, 0.55f, 0.1f, 0));
        }

        private Label MakeLabel(float cx, float cy, int size, Color color)
        {
            var lbl = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
                AnchorLeft = 0.5f, AnchorTop = 0.5f, AnchorRight = 0.5f, AnchorBottom = 0.5f,
                OffsetLeft = cx - 300, OffsetRight = cx + 300, OffsetTop = cy - 40, OffsetBottom = cy + 40,
            };
            lbl.AddThemeFontSizeOverride("font_size", size);
            lbl.AddThemeColorOverride("font_color", new Color(color.R, color.G, color.B));
            lbl.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f));
            lbl.AddThemeConstantOverride("outline_size", 6);
            lbl.Modulate = new Color(1, 1, 1, color.A);
            _root.AddChild(lbl);
            return lbl;
        }

        public void ShowTurn(int turn)
        {
            _turnBanner.Text = $"— 第 {turn} 回合 —";
            FadeBanner(_turnBanner, 0.8);
        }

        public void ShowSkillBanner(string unitName, string skillName)
        {
            _skillBanner.Text = $"{unitName} · {skillName}";
            FadeBanner(_skillBanner, 0.7);
        }

        public void ShowCombo(int hit)
        {
            _comboCounter.Text = $"{hit} 连击!";
            _comboCounter.Modulate = Colors.White;
            _comboCounter.Scale = Vector2.One * 1.3f;
            _comboCounter.PivotOffset = _comboCounter.Size / 2;
            _comboTween?.Kill();
            var t = _comboTween = CreateTween();
            t.TweenProperty(_comboCounter, "scale", Vector2.One, 0.25);
            t.TweenInterval(0.32);
            t.TweenProperty(_comboCounter, "modulate:a", 0.0, 0.4);
        }

        public void FlashCrit()
        {
            _critFlash.Color = new Color(1, 1, 1, 0.25f);
            var t = CreateTween();
            t.TweenInterval(0.08);
            t.TweenProperty(_critFlash, "color:a", 0.0, 0.12);
        }

        private void FadeBanner(Label lbl, double hold)
        {
            lbl.Modulate = Colors.White;
            if (lbl == _skillBanner) _skillTween?.Kill();
            var t = CreateTween();
            if (lbl == _skillBanner) _skillTween = t;
            t.TweenInterval(hold);
            t.TweenProperty(lbl, "modulate:a", 0.0, 0.4);
        }

        // ── 交互指令栏（逐回合指令模式） ──

        private Control _cmdBar;
        private Control _itemPicker;
        private Label _itemPickerTarget;   // 道具面板的"对谁使用"行
        private string _allyTargetName;    // 当前己方目标名（由 BattleDirector 同步）

        /// <summary>
        /// 轮到玩家行动：底部弹出 普攻 + 技能 + 道具 + 逃跑 + 自动 按钮栏。
        /// actorName=当前行动单位名（本体或出战宠）；道具/逃跑均消耗本次行动。
        /// </summary>
        public void ShowCommandBar(Network.BattlePending pending, string actorName, string allyTargetName,
            Action<Network.SkillOption> onSkill, Action onBasic, Action onAuto,
            Action<Network.ItemOption> onItem, Action onFlee)
        {
            HideCommandBar();
            _allyTargetName = allyTargetName;

            var box = UI.HudStyle.Plate(_root, "CmdBar", .5f, 1, -626, -187, 1252, 166, 22);
            box.MouseFilter = Control.MouseFilterEnum.Stop;
            _cmdBar = box;
            string actor = string.IsNullOrEmpty(actorName) ? "当前角色" : actorName;
            UI.HudStyle.Caption(box, actor + "  ·  行动", 25, 6, 288, 44, 24, UI.HudStyle.Gold);
            _attackName = UI.HudStyle.Caption(box, "", 337, 6, 335, 44, 21, UI.HudStyle.Text);
            _assistName = UI.HudStyle.Caption(box, "", 682, 6, 320, 44, 21, UI.HudStyle.Mint);
            UpdateEnemyTarget(null);
            RefreshItemPickerTarget();
            UI.HudStyle.Caption(box, "点击角色切换目标", 995, 6, 232, 44, 19, UI.HudStyle.Muted,
                HorizontalAlignment.Right);
            UI.HudStyle.Line(box, 20, 51, 1212, 1);

            var basic = ActionButton(box, "Basic", "普攻", 18, 142, true, null, onBasic);
            UI.HudStyle.Dress(basic, primary: true);
            basic.Icon = UI.HudStyle.Icon(1);
            basic.AddThemeConstantOverride("icon_max_width", 43);
            var pages = Mathf.Max(1, ((pending?.skills?.Count ?? 0) + 3) / 4);
            int page = 0;
            var skillRows = new Control[pages];
            for (int i = 0; i < pages; i++)
            {
                var row = new Control
                {
                    Name = "Skills" + i, Position = new Vector2(215, 0), Size = new Vector2(656, 150),
                    Visible = i == 0, MouseFilter = Control.MouseFilterEnum.Ignore
                };
                box.AddChild(row);
                skillRows[i] = row;
            }
            if (pending?.skills != null)
            {
                int index = 0;
                foreach (var skill in pending.skills)
                {
                    var opt = skill;
                    var button = ActionButton(skillRows[index / 4], "Skill" + index, "", 164 * (index % 4),
                        156, opt.usable, opt.reason, () => onSkill(opt));
                    UI.HudStyle.Caption(button, opt.name, 4, 7, 148, 37, 22,
                        opt.usable ? UI.HudStyle.Text : UI.HudStyle.Muted, HorizontalAlignment.Center);
                    string cost = opt.cooldownLeft > 0 ? $"冷却 {opt.cooldownLeft} 回合" : $"法力 {opt.mpCost}";
                    UI.HudStyle.Caption(button, cost, 4, 44, 148, 30, 18,
                        opt.usable ? UI.HudStyle.Mint : new Color("efad88"), HorizontalAlignment.Center);
                    button.TooltipText = string.IsNullOrEmpty(opt.reason) ? $"{opt.name}  ·  法力 {opt.mpCost}" : opt.reason;
                    index++;
                }
            }
            if (pages > 1)
            {
                void MovePage(int step)
                {
                    skillRows[page].Visible = false;
                    page = (page + step + pages) % pages;
                    skillRows[page].Visible = true;
                }
                ActionButton(box, "Previous", "‹", 168, 39, true, "上一组技能", () => MovePage(-1));
                ActionButton(box, "Next", "›", 871, 39, true, "下一组技能", () => MovePage(1));
            }
            else if (pending?.skills == null || pending.skills.Count == 0)
                UI.HudStyle.Caption(box, "暂无可用技能", 215, 70, 650, 64, 22, UI.HudStyle.Muted,
                    HorizontalAlignment.Center);

            int itemCount = pending?.items?.Count ?? 0;
            ActionButton(box, "Items", $"道具 {itemCount}", 922, 116, itemCount > 0,
                itemCount > 0 ? null : "没有可用道具", () => OpenItemPicker(pending, onItem));
            bool canFlee = pending == null || pending.canFlee;
            ActionButton(box, "Flee", "逃跑", 1046, 90, canFlee, canFlee ? null : "此战无法逃跑", onFlee);
            ActionButton(box, "Auto", "自动", 1144, 90, true, "切换自动战斗", onAuto);
        }

        private Label _attackName, _assistName;

        private Button ActionButton(Control parent, string name, string text, int x, int width,
            bool enabled, string hint, Action onPress)
        {
            var b = MakeCmdButton(text, enabled, hint, onPress);
            b.Name = name;
            b.CustomMinimumSize = new Vector2(width, 84);
            b.Position = new Vector2(x, 65);
            b.Size = b.CustomMinimumSize;
            parent.AddChild(b);
            return b;
        }

        public void UpdateEnemyTarget(string enemy)
        {
            if (_attackName != null)
                _attackName.Text = "攻击  ·  " + (string.IsNullOrEmpty(enemy) ? "自动选敌" : enemy);
        }

        /// <summary>道具二级选择面板：列出可用道具（名称/效果/持有数），选中即出手。</summary>
        public void OpenItemPicker(Network.BattlePending pending, Action<Network.ItemOption> onItem)
        {
            if (_itemPicker != null && IsInstanceValid(_itemPicker)) return; // 已打开

            var dim = new ColorRect { Color = new Color(0, 0, 0, 0.35f), MouseFilter = Control.MouseFilterEnum.Stop };
            dim.AnchorRight = 1; dim.AnchorBottom = 1;
            _root.AddChild(dim);
            _itemPicker = dim;

            var panel = UI.HudStyle.Plate(dim, "ItemPicker", .5f, .5f, -280, -220, 560, 440);
            UI.HudStyle.Caption(panel, "使用道具", 30, 14, 300, 48, 30, UI.HudStyle.Gold);
            UI.HudStyle.Caption(panel, "消耗本次行动", 280, 17, 248, 40, 19, UI.HudStyle.Muted, HorizontalAlignment.Right);
            _itemPickerTarget = UI.HudStyle.Caption(panel, "", 30, 68, 502, 40, 22, UI.HudStyle.Mint);
            RefreshItemPickerTarget();
            var scroll = new ScrollContainer
            {
                Position = new Vector2(26, 120), Size = new Vector2(508, 225),
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
            };
            panel.AddChild(scroll);
            var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            list.AddThemeConstantOverride("separation", 8);
            scroll.AddChild(list);
            if (pending?.items != null)
                foreach (var item in pending.items)
                {
                    var opt = item;
                    string effect = opt.heal > 0 ? $"生命 +{opt.heal}" : $"法力 +{opt.mana}";
                    var choice = MakeCmdButton($"{opt.name}   ×{opt.quantity}       {effect}", true, null, () =>
                    {
                        CloseItemPicker();
                        onItem?.Invoke(opt);
                    });
                    choice.Name = "UseItem" + list.GetChildCount();
                    choice.Icon = SpriteLoader.LoadItemIcon(opt.itemId);
                    choice.AddThemeConstantOverride("icon_max_width", 41);
                    list.AddChild(choice);
                }
            var back = MakeCmdButton("返回", true, "重新选择目标或指令", CloseItemPicker);
            back.Name = "Back";
            back.Position = new Vector2(195, 361);
            back.Size = new Vector2(170, 54);
            panel.AddChild(back);
        }

        private void CloseItemPicker()
        {
            if (_itemPicker != null && IsInstanceValid(_itemPicker)) _itemPicker.QueueFree();
            _itemPicker = null;
            _itemPickerTarget = null;
        }

        /// <summary>己方目标变了（玩家点了另一个队友）：面板开着就即时刷新那一行，没开则只记下来。</summary>
        public void UpdateItemPickerTarget(string allyTargetName)
        {
            _allyTargetName = allyTargetName;
            RefreshItemPickerTarget();
        }

        private void RefreshItemPickerTarget()
        {
            var target = string.IsNullOrEmpty(_allyTargetName) ? "当前角色" : _allyTargetName;
            if (_assistName != null) _assistName.Text = $"治疗与道具  ·  {target}";
            if (_itemPickerTarget != null && IsInstanceValid(_itemPickerTarget))
                _itemPickerTarget.Text = $"使用对象  ·  {target}";
        }

        /// <summary>自动战斗中：底部只显示状态与「手动」按钮。</summary>
        public void ShowAutoIndicator(Action onManual)
        {
            HideCommandBar();

            var box = UI.HudStyle.Plate(_root, "AutoBar", .5f, 1, -190, -108, 380, 86);
            _cmdBar = box;
            UI.HudStyle.Caption(box, "自动战斗中", 26, 16, 165, 52, 24, UI.HudStyle.Mint);
            var manual = MakeCmdButton("切回手动", true, null, onManual);
            manual.Name = "Manual";
            manual.Position = new Vector2(207, 15);
            box.AddChild(manual);
        }

        public void HideCommandBar()
        {
            CloseItemPicker();
            if (_cmdBar != null && IsInstanceValid(_cmdBar)) _cmdBar.QueueFree();
            _cmdBar = null;
            _attackName = null;
            _assistName = null;
        }

        /// <summary>短提示（指令无效/过期等），复用技能横幅位置。</summary>
        public void ShowNotice(string text)
        {
            _skillBanner.Text = text;
            FadeBanner(_skillBanner, 1.0);
        }

        private Button MakeCmdButton(string text, bool enabled, string reason, Action onPress)
        {
            var btn = new Button
            {
                Text = text, CustomMinimumSize = new Vector2(150, 56), Disabled = !enabled,
                TooltipText = reason ?? ""
            };
            UI.HudStyle.Dress(btn);
            btn.Pressed += () => onPress?.Invoke();
            return btn;
        }

        /// <summary>结算面板。fled=true 表示主动脱离战斗（既非胜也非败，无奖励无惩罚）。</summary>
        public void ShowResult(bool victory, Network.BattleReward reward, Action onClose, bool fled = false)
        {
            // 半透明压暗层，把回放场景衬到后面
            var dim = new ColorRect { Color = new Color(0, 0, 0, 0.45f), MouseFilter = Control.MouseFilterEnum.Stop };
            dim.AnchorRight = 1; dim.AnchorBottom = 1;
            _root.AddChild(dim);

            var panel = UI.HudStyle.Plate(_root, "ResultPanel", .5f, .5f, -294, -230, 588, 460, 26);
            string title = fled ? "脱离战斗" : victory ? "战斗胜利" : "战斗失败";
            UI.HudStyle.Caption(panel, title, 18, 29, 552, 65, 42, UI.HudStyle.Gold, HorizontalAlignment.Center);
            UI.HudStyle.Line(panel, 42, 110, 504, 2);
            var scroll = new ScrollContainer
            {
                Position = new Vector2(26, 132), Size = new Vector2(536, 205),
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
            };
            panel.AddChild(scroll);
            var text = fled ? "已脱离战斗，未获得战利品。" : BuildRewardText(victory, reward);
            if (string.IsNullOrWhiteSpace(text)) text = victory ? "战斗结束" : "休整后再试一次吧";
            var body = new Label
            {
                Text = text, HorizontalAlignment = HorizontalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
            };
            body.AddThemeFontSizeOverride("font_size", 24);
            body.AddThemeColorOverride("font_color", UI.HudStyle.Text);
            scroll.AddChild(body);
            var confirm = MakeCmdButton("确认", true, null, onClose);
            UI.HudStyle.Dress(confirm, primary: true);
            confirm.Position = new Vector2(186, 366);
            confirm.Size = new Vector2(216, 60);
            panel.AddChild(confirm);
        }

        private static string BuildRewardText(bool victory, Network.BattleReward r)
        {
            if (!victory || r == null) return "";
            string s = $"经验 +{r.exp}    金币 +{r.gold}";
            if (r.petExp > 0) s += $"\n宠物经验 +{r.petExp}";
            if (r.leveledUp) s += $"\n等级提升 → Lv.{r.newLevel}!";
            if (r.petLeveledUp) s += "\n宠物升级了!";
            if (r.items != null)
                foreach (var item in r.items)
                {
                    string n = ConfigLoader.Items.TryGetValue(item.itemId, out var def) ? def.name : item.itemId;
                    s += $"\n获得 {n} ×{item.quantity}";
                }
            return s;
        }
    }
}
