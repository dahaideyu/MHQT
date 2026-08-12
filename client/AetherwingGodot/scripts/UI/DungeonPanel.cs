using System.Collections.Generic;
using System.Linq;
using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Network;

namespace Aetherwing.Godot.UI
{
    /// <summary>
    /// 星穹秘境面板：章节页签 + 关卡列表（星级/每日次数/挑战/扫荡）。
    /// 挑战成功后走 GameManager.EnterBattle 复用战斗回放；三星通关解锁扫荡。
    /// 信息接口自包含（名字/敌人/奖励都由服务端下发），无需客户端配置表。
    /// </summary>
    public partial class DungeonPanel : CanvasLayer
    {
        private static DungeonPanel _active;
        private Control _root, _box;
        private readonly List<Node> _rows = new List<Node>();
        private readonly List<Button> _tabs = new List<Button>();
        private DungeonInfo _info;
        private int _chapterIndex;
        private bool _busy;

        public static void Toggle()
        {
            if (_active != null && GodotObject.IsInstanceValid(_active)) { _active.QueueFree(); _active = null; return; }
            _active = new DungeonPanel { Name = "DungeonPanel", Layer = 120 };
            GameManager.Instance.GetTree().CurrentScene.AddChild(_active);
        }

        public override void _Ready()
        {
            _root = new Control { AnchorRight = 1, AnchorBottom = 1 };
            AddChild(_root);
            _box = UiFactory.CreateFramedPanel(_root, "Box", new Vector2(780, 680));
            UiFactory.CreateText(_box, "星穹秘境", 30, new Vector2(0, 300), new Vector2(300, 44),
                HorizontalAlignment.Center, UiFactory.TitleColor);
            UiFactory.CreateButton(_box, "×", new Vector2(355, 300), new Vector2(46, 46), () => Toggle(),
                new Color(0.6f, 0.25f, 0.25f));
            UiFactory.CreateText(_box, "三星通关解锁扫荡 · 每日次数有限 · 逐关推进解锁新关卡", 14,
                new Vector2(0, -312), new Vector2(700, 24), HorizontalAlignment.Center, UiFactory.SubTextColor);

            _ = LoadAndRefresh();
        }

        public override void _ExitTree()
        {
            if (_active == this) _active = null;
        }

        private async System.Threading.Tasks.Task LoadAndRefresh()
        {
            var resp = await GameApi.DungeonInfo(GameManager.Instance.Session.CharacterId);
            if (!GodotObject.IsInstanceValid(this)) return;
            if (!resp.Ok) { ToastPanel.Show(resp.message); return; }
            _info = resp.data;
            BuildTabs();
            RefreshStages();
        }

        private void BuildTabs()
        {
            foreach (var t in _tabs) t.QueueFree();
            _tabs.Clear();

            for (int i = 0; i < _info.chapters.Count; i++)
            {
                int idx = i;
                var ch = _info.chapters[i];
                var btn = UiFactory.CreateButton(_box, ch.name, new Vector2(-190 + i * 240, 248),
                    new Vector2(230, 44), () => { _chapterIndex = idx; RefreshStages(); },
                    idx == _chapterIndex ? new Color(0.3f, 0.45f, 0.8f) : new Color(0.16f, 0.22f, 0.38f));
                _tabs.Add(btn);
            }
        }

        private void RefreshStages()
        {
            foreach (var r in _rows) r.QueueFree();
            _rows.Clear();
            for (int i = 0; i < _tabs.Count; i++)
                StyleTab(_tabs[i], i == _chapterIndex);

            var ch = _info.chapters[_chapterIndex];
            var header = UiFactory.CreateText(_box,
                ch.unlocked ? ch.description : $"{ch.description}（需要等级 {ch.minLevel}）", 15,
                new Vector2(0, 205), new Vector2(700, 30), HorizontalAlignment.Center,
                ch.unlocked ? UiFactory.SubTextColor : new Color(0.75f, 0.2f, 0.12f));
            _rows.Add(header);

            for (int i = 0; i < ch.stages.Count; i++)
            {
                var st = ch.stages[i];
                bool locked = st.state == 0;

                var row = UiFactory.CreatePanel(_box, "Stage_" + st.stageId, new Vector2(720, 108),
                    new Color(0.12f, 0.16f, 0.26f, locked ? 0.45f : 1f));
                UiFactory.Reposition(row, new Vector2(720, 108), new Vector2(0, 122 - i * 120));
                _rows.Add(row);

                // 名称 + BOSS 标记
                UiFactory.CreateText(row, (st.isBoss ? "[BOSS] " : "") + st.name, 22,
                    new Vector2(-190, 32), new Vector2(320, 30), HorizontalAlignment.Left,
                    locked ? new Color(1, 1, 1, 0.5f) : (st.isBoss ? new Color(1f, 0.72f, 0.35f) : Colors.White));

                // 敌人阵容 + 通关奖励预览
                UiFactory.CreateText(row, "敌人: " + string.Join("、", st.enemyNames), 14,
                    new Vector2(-190, 4), new Vector2(320, 24), HorizontalAlignment.Left, new Color(1, 1, 1, 0.55f));
                UiFactory.CreateText(row, $"通关: 经验{st.repeatReward.exp} 金币{st.repeatReward.gold}"
                        + FormatItems(st.repeatReward.items), 13,
                    new Vector2(-190, -24), new Vector2(320, 24), HorizontalAlignment.Left, new Color(1, 1, 1, 0.4f));

                // 星级 + 状态/次数
                UiFactory.CreateText(row, new string('★', st.stars) + new string('☆', 3 - st.stars), 22,
                    new Vector2(70, 24), new Vector2(120, 30), HorizontalAlignment.Center,
                    st.stars > 0 ? new Color(1f, 0.85f, 0.3f) : new Color(1, 1, 1, 0.3f));
                string stateText = st.state switch
                {
                    0 => "未解锁",
                    1 => $"可挑战 · 今日 {st.todayUsed}/{st.dailyLimit}",
                    _ => $"已通关 · 今日 {st.todayUsed}/{st.dailyLimit}",
                };
                UiFactory.CreateText(row, stateText, 14, new Vector2(70, -10), new Vector2(180, 24),
                    HorizontalAlignment.Center, new Color(1, 1, 1, 0.55f));

                // 操作按钮
                if (!locked)
                {
                    bool hasCount = st.todayUsed < st.dailyLimit;
                    var challengeBtn = UiFactory.CreateButton(row, "挑战", new Vector2(255, 22),
                        new Vector2(130, 44), () => Challenge(st),
                        hasCount ? new Color(0.25f, 0.5f, 0.9f) : new Color(0.3f, 0.3f, 0.3f));
                    challengeBtn.Disabled = !hasCount;

                    if (st.stars >= 3)
                    {
                        var sweepBtn = UiFactory.CreateButton(row, "扫荡", new Vector2(255, -28),
                            new Vector2(130, 38), () => Sweep(st),
                            st.canSweep ? new Color(0.3f, 0.6f, 0.35f) : new Color(0.3f, 0.3f, 0.3f));
                        sweepBtn.Disabled = !st.canSweep;
                    }
                }
            }
        }

        private async void Challenge(DungeonStageInfo st)
        {
            if (_busy) return;
            _busy = true;

            var session = GameManager.Instance.Session;
            var resp = await GameApi.DungeonChallenge(session.CharacterId, st.stageId);
            if (!resp.Ok) { _busy = false; ToastPanel.Show(resp.message); return; }

            var d = resp.data;
            if (d.battle.questUpdates != null)
                foreach (var q in d.battle.questUpdates)
                    ToastPanel.Show($"任务「{q.questName}」 {q.progress}/{q.required}"
                        + (q.status == 2 ? " (可提交)" : ""));

            Toggle(); // 关面板进战斗
            GameManager.Instance.EnterBattle(d.battle, async () =>
            {
                await session.RefreshAll();
                if (d.battle.result == 1)
                    ToastPanel.Show($"「{st.name}」评价 {new string('★', d.stars)}{new string('☆', 3 - d.stars)}"
                        + (d.firstClear ? " 首通奖励已发放！" : "")
                        + (d.stars >= 3 ? " 已解锁扫荡" : ""));
            });
        }

        private async void Sweep(DungeonStageInfo st)
        {
            if (_busy) return;
            _busy = true;

            var session = GameManager.Instance.Session;
            var resp = await GameApi.DungeonSweep(session.CharacterId, st.stageId);
            _busy = false;
            if (!GodotObject.IsInstanceValid(this)) return;
            if (!resp.Ok) { ToastPanel.Show(resp.message); return; }

            var r = resp.data.reward;
            ToastPanel.Show($"扫荡「{st.name}」完成：经验+{r.exp} 金币+{r.gold}{FormatItems(r.items)}"
                + (r.leveledUp ? $" 升级到 Lv.{r.newLevel}！" : ""));
            if (resp.data.questUpdates != null)
                foreach (var q in resp.data.questUpdates)
                    ToastPanel.Show($"任务「{q.questName}」 {q.progress}/{q.required}"
                        + (q.status == 2 ? " (可提交)" : ""));

            await session.RefreshAll();
            if (GodotObject.IsInstanceValid(this))
                await LoadAndRefresh();
        }

        private static string FormatItems(List<RewardItem> items)
        {
            if (items == null || items.Count == 0) return "";
            return " " + string.Join(" ", items.Select(i =>
                (ConfigLoader.Items.TryGetValue(i.itemId, out var def) ? def.name : i.itemId) + "×" + i.quantity));
        }

        /// <summary>页签态：占位皮肤用 标签1(金,选中)/标签2(浅,未选中)，无皮肤回退纯色。</summary>
        private static void StyleTab(Button tab, bool selected)
        {
            var texOn = UiFactory.LoadSkinTex("ButtonAtlas/__u6807_u7B7E1_");
            var texOff = UiFactory.LoadSkinTex("ButtonAtlas/__u6807_u7B7E2_");
            if (texOn != null && texOff != null)
            {
                var sb = new StyleBoxTexture { Texture = selected ? texOn : texOff };
                sb.TextureMarginLeft = sb.TextureMarginRight = 30;
                sb.TextureMarginTop = sb.TextureMarginBottom = 10;
                foreach (var state in new[] { "normal", "hover", "pressed" })
                    tab.AddThemeStyleboxOverride(state, sb);
                // 未选中是浅色底，字换深棕；选中金底用白字
                tab.AddThemeColorOverride("font_color", selected ? Colors.White : new Color(0.4f, 0.28f, 0.12f));
                tab.AddThemeColorOverride("font_hover_color", selected ? Colors.White : new Color(0.4f, 0.28f, 0.12f));
                return;
            }

            var flat = new StyleBoxFlat { BgColor = selected ? new Color(0.3f, 0.45f, 0.8f) : new Color(0.16f, 0.22f, 0.38f) };
            flat.CornerRadiusTopLeft = flat.CornerRadiusTopRight =
                flat.CornerRadiusBottomLeft = flat.CornerRadiusBottomRight = 6;
            flat.ContentMarginLeft = flat.ContentMarginRight = 8;
            flat.ContentMarginTop = flat.ContentMarginBottom = 4;
            tab.AddThemeStyleboxOverride("normal", flat);
        }
    }
}
