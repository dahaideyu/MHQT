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

            var box = new VBoxContainer { Name = "CmdBar" };
            box.AnchorLeft = 0.5f; box.AnchorRight = 0.5f; box.AnchorTop = 1f; box.AnchorBottom = 1f;
            box.GrowHorizontal = Control.GrowDirection.Both;
            box.GrowVertical = Control.GrowDirection.Begin;
            box.OffsetBottom = -18;
            box.AddThemeConstantOverride("separation", 8);
            _root.AddChild(box);
            _cmdBar = box;

            var hint = new Label
            {
                Text = string.IsNullOrEmpty(actorName)
                    ? "轮到你行动 — 点敌方选攻击目标，点己方选道具/治疗目标"
                    : $"轮到「{actorName}」行动 — 点敌方选攻击目标，点己方选道具/治疗目标",
                HorizontalAlignment = HorizontalAlignment.Center
            };
            hint.AddThemeFontSizeOverride("font_size", 18);
            hint.AddThemeColorOverride("font_color", new Color(1f, 0.95f, 0.7f));
            hint.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f));
            hint.AddThemeConstantOverride("outline_size", 5);
            box.AddChild(hint);

            var grid = new GridContainer { Columns = 5 };
            grid.AddThemeConstantOverride("h_separation", 8);
            grid.AddThemeConstantOverride("v_separation", 8);
            box.AddChild(grid);

            grid.AddChild(MakeCmdButton("普 攻", true, null, onBasic));
            if (pending?.skills != null)
                foreach (var s in pending.skills)
                {
                    var opt = s; // 闭包快照
                    string label = $"{s.name}  MP{s.mpCost}" + (s.cooldownLeft > 0 ? $"  CD{s.cooldownLeft}" : "");
                    grid.AddChild(MakeCmdButton(label, s.usable, s.reason, () => onSkill(opt)));
                }

            int itemCount = pending?.items?.Count ?? 0;
            grid.AddChild(MakeCmdButton($"道 具({itemCount})", itemCount > 0,
                itemCount > 0 ? null : "没有可用道具", () => OpenItemPicker(pending, onItem)));
            bool canFlee = pending == null || pending.canFlee;
            grid.AddChild(MakeCmdButton("逃 跑", canFlee, canFlee ? null : "此战无法逃跑", onFlee));
            grid.AddChild(MakeCmdButton("自 动", true, null, onAuto));
        }

        /// <summary>道具二级选择面板：列出可用道具（名称/效果/持有数），选中即出手。</summary>
        public void OpenItemPicker(Network.BattlePending pending, Action<Network.ItemOption> onItem)
        {
            if (_itemPicker != null && IsInstanceValid(_itemPicker)) return; // 已打开

            var dim = new ColorRect { Color = new Color(0, 0, 0, 0.35f), MouseFilter = Control.MouseFilterEnum.Stop };
            dim.AnchorRight = 1; dim.AnchorBottom = 1;
            _root.AddChild(dim);
            _itemPicker = dim;

            var panel = UI.UiFactory.CreateFramedPanel(dim, "ItemPicker", new Vector2(520, 380));

            var vb = new VBoxContainer();
            vb.AddThemeConstantOverride("separation", 10);
            vb.AnchorRight = 1; vb.AnchorBottom = 1;
            vb.OffsetLeft = 34; vb.OffsetRight = -34; vb.OffsetTop = 26; vb.OffsetBottom = -26;
            panel.AddChild(vb);

            var title = new Label { Text = "使用道具（消耗本次行动）", HorizontalAlignment = HorizontalAlignment.Center };
            title.AddThemeFontSizeOverride("font_size", 22);
            title.AddThemeColorOverride("font_color", UI.UiFactory.TitleColor);
            vb.AddChild(title);

            _itemPickerTarget = new Label { HorizontalAlignment = HorizontalAlignment.Center };
            _itemPickerTarget.AddThemeFontSizeOverride("font_size", 17);
            _itemPickerTarget.AddThemeColorOverride("font_color", UI.UiFactory.SubTextColor);
            vb.AddChild(_itemPickerTarget);
            RefreshItemPickerTarget();

            var list = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
            list.AddThemeConstantOverride("separation", 6);
            vb.AddChild(list);

            if (pending?.items != null)
                foreach (var it in pending.items)
                {
                    var opt = it; // 闭包快照
                    string eff = opt.heal > 0 ? $"回复生命 {opt.heal}" : $"回复法力 {opt.mana}";
                    list.AddChild(MakeCmdButton($"{opt.name}  ×{opt.quantity}   {eff}", true, null, () =>
                    {
                        CloseItemPicker();
                        onItem?.Invoke(opt);
                    }));
                }

            var back = MakeCmdButton("返 回", true, null, CloseItemPicker);
            var hb = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            hb.AddChild(back);
            vb.AddChild(hb);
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
            if (_itemPickerTarget == null || !IsInstanceValid(_itemPickerTarget)) return;
            _itemPickerTarget.Text = string.IsNullOrEmpty(_allyTargetName)
                ? "对 当前行动单位 使用（点己方单位可改目标）"
                : $"对「{_allyTargetName}」使用（点己方单位可改目标）";
        }

        /// <summary>自动战斗中：底部只显示状态与「手动」按钮。</summary>
        public void ShowAutoIndicator(Action onManual)
        {
            HideCommandBar();

            var box = new HBoxContainer { Name = "AutoBar" };
            box.AnchorLeft = 0.5f; box.AnchorRight = 0.5f; box.AnchorTop = 1f; box.AnchorBottom = 1f;
            box.GrowHorizontal = Control.GrowDirection.Both;
            box.GrowVertical = Control.GrowDirection.Begin;
            box.OffsetBottom = -18;
            box.AddThemeConstantOverride("separation", 12);
            _root.AddChild(box);
            _cmdBar = box;

            var lbl = new Label { Text = "自动战斗中…", VerticalAlignment = VerticalAlignment.Center };
            lbl.AddThemeFontSizeOverride("font_size", 20);
            lbl.AddThemeColorOverride("font_color", new Color(0.75f, 0.9f, 1f));
            lbl.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, 0.85f));
            lbl.AddThemeConstantOverride("outline_size", 5);
            box.AddChild(lbl);

            box.AddChild(MakeCmdButton("手 动", true, null, onManual));
        }

        public void HideCommandBar()
        {
            CloseItemPicker();
            if (_cmdBar != null && IsInstanceValid(_cmdBar)) _cmdBar.QueueFree();
            _cmdBar = null;
        }

        /// <summary>短提示（指令无效/过期等），复用技能横幅位置。</summary>
        public void ShowNotice(string text)
        {
            _skillBanner.Text = text;
            FadeBanner(_skillBanner, 1.0);
        }

        private Button MakeCmdButton(string text, bool enabled, string reason, Action onPress)
        {
            var btn = new Button { Text = text, CustomMinimumSize = new Vector2(150, 56), Disabled = !enabled };
            btn.AddThemeFontSizeOverride("font_size", 17);
            if (!UI.UiFactory.ApplySkin(btn))
            {
                var sb = new StyleBoxFlat
                {
                    BgColor = enabled ? new Color(0.2f, 0.32f, 0.55f) : new Color(0.25f, 0.25f, 0.28f)
                };
                sb.CornerRadiusTopLeft = sb.CornerRadiusTopRight = sb.CornerRadiusBottomLeft = sb.CornerRadiusBottomRight = 6;
                btn.AddThemeStyleboxOverride("normal", sb);
            }
            if (!enabled && !string.IsNullOrEmpty(reason)) btn.TooltipText = reason;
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

            var panel = UI.UiFactory.CreateFramedPanel(_root, "ResultPanel", new Vector2(540, 420));
            bool skinned = panel is NinePatchRect;

            var vb = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            vb.AddThemeConstantOverride("separation", 18);
            vb.AnchorRight = 1; vb.AnchorBottom = 1;
            vb.OffsetLeft = 34; vb.OffsetRight = -34; vb.OffsetTop = 30; vb.OffsetBottom = -30;
            panel.AddChild(vb);

            var title = new Label
            {
                Text = fled ? "脱  离" : (victory ? "胜  利" : "战  败"),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            title.AddThemeFontSizeOverride("font_size", 48);
            title.AddThemeColorOverride("font_color", skinned
                ? (victory ? new Color(0.66f, 0.42f, 0.04f) : new Color(0.42f, 0.36f, 0.3f))
                : (victory ? new Color(1f, 0.9f, 0.5f) : new Color(0.8f, 0.8f, 0.8f)));
            vb.AddChild(title);

            var body = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                Text = fled ? "已脱离战斗，未获得任何战利品。" : BuildRewardText(victory, reward)
            };
            body.AddThemeFontSizeOverride("font_size", 24);
            body.AddThemeColorOverride("font_color", UI.UiFactory.SubTextColor);
            vb.AddChild(body);

            var btn = new Button { Text = "确 定", CustomMinimumSize = new Vector2(180, 52) };
            btn.AddThemeFontSizeOverride("font_size", 24);
            if (!UI.UiFactory.ApplySkin(btn))
            {
                var sb = new StyleBoxFlat { BgColor = new Color(0.25f, 0.5f, 0.9f) };
                sb.CornerRadiusTopLeft = sb.CornerRadiusTopRight = sb.CornerRadiusBottomLeft = sb.CornerRadiusBottomRight = 6;
                btn.AddThemeStyleboxOverride("normal", sb);
            }
            btn.Pressed += () => onClose?.Invoke();
            var hb = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            hb.AddChild(btn);
            vb.AddChild(hb);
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
