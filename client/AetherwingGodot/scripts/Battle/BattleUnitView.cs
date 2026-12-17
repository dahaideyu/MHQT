using Godot;
using System.Threading.Tasks;
using Aetherwing.Godot.Data;

namespace Aetherwing.Godot.Battle
{
    /// <summary>
    /// 战斗单位表现（对应 Unity 版 BattleUnitView）：
    /// 职业/蚀影系怪物 → tsm 3D 模型（stand 待机 + att01 攻击 + atted 受击 + dead 死亡），
    /// 其余单位（宠物/普通怪/变身形态）→ 2D 立绘公告板。头顶名字 + 血条 + 脚下软投影三者通用。
    /// 站位：我方左侧、敌方右侧，按 Formation() 的站位表斜线排开（后排外扩对抗透视收敛）。
    /// 尺寸：BodyHeight = 类型基准高度 × 三型倍率，名字条/血条/飘字/特效挂点全部由它推出。
    /// </summary>
    public partial class BattleUnitView : Node3D
    {
        public string UnitId { get; private set; }
        public string UnitName { get; private set; }
        public int Team { get; private set; }

        private int _hp, _maxHp;
        internal int CurrentHp => _hp;
        internal bool WeaponStrike => _sprite?.WeaponStrike == true;
        internal bool ChainStrike => WeaponStrike && _sprite.UsesChain;
        internal Vector3 BladePoint(Camera3D camera, int pose) => _sprite.BladePoint(camera, pose);

        internal Vector3 ContactPoint(BattleUnitView target)
        {
            var camera = GetViewport().GetCamera3D();
            if (!WeaponStrike || camera == null)
                return target.GlobalPosition + Vector3.Up * target.CenterY;
            return BladePoint(camera, 4);
        }
        private int _popupSide = 1;

        private Vector3 PopupAnchor()
        {
            _popupSide = -_popupSide;
            return GlobalPosition + Vector3.Up * (HeadY + 0.77f) + Vector3.Right * (_popupSide * 0.39f);
        }
        private Node3D _body;          // 3D 模型或 2D 立绘的根
        private SpriteAnimator _sprite;      // 2D 立绘时非空（FlipH/死亡渐隐用）
        private AnimationPlayer _anim; // 3D 模型时非空
        private string _idleClip, _attackClip, _hitClip, _deadClip;
        private Sprite3D _hpFill;
        private Sprite3D _shadow;      // 脚下软投影
        // 名字/徽标/血条：单位阵亡时要跟着立绘一起淡出，否则草地上飘着一排死人的名牌
        private readonly System.Collections.Generic.List<Node3D> _overlays = new();
        private float _barWidth = 1.6f;
        private Vector3 _basePos;

        private static Texture2D _white;
        private static Texture2D _blob;

        public static BattleUnitView Create(Node parent, ReportUnit data, int slotIndex)
        {
            var view = new BattleUnitView
            {
                Name = "Unit_" + data.unitId,
                UnitId = data.unitId,
                UnitName = data.name,
                Team = data.team,
                _hp = data.hp,
                _maxHp = Mathf.Max(1, data.maxHp),
            };
            parent.AddChild(view);

            float side = data.team == 0 ? -1f : 1f;
            var slot = Formation(slotIndex);
            view.Position = new Vector3(side * (3.3f + slot.X), 0, slot.Y);
            view._basePos = view.Position;
            view.Build(data);
            return view;
        }

        /// <summary>
        /// 站位表：slot → (外扩距离, 纵深)。
        /// 后排必须往外扩：相机在正前方，透视会把远处单位朝画面中心拉，旧版 x 恒定 ±4 时
        /// 后排几乎完整地躲在前排身后（本体被出战宠挡住、三只怪叠成一坨，连名字条都糊在一起）。
        /// 外扩 + 加深纵深之后同一队的成员在屏幕上呈斜线排开，各自可点可读。
        /// </summary>
        private static Vector2 Formation(int slot) => slot switch
        {
            0 => new Vector2(2.16f, -2.0f),  // Rear: leave the HUD clear of the middle rank.
            1 => new Vector2(-0.76f, -0.45f),
            2 => new Vector2(-2.10f, 1.2f),  // Front: keep feet above the command panel.
            3 => new Vector2(3.4f, -1.2f),   // 召唤物等追加单位：塞进外侧空位
            _ => new Vector2(1.2f, 1.8f),
        };

        /// <summary>本单位立绘的实际世界高度（米）。名字条/血条/飘字/特效挂点全部由它推出。</summary>
        public float BodyHeight { get; private set; } = 2.6f;

        /// <summary>名字条高度：立绘顶部再抬一点。</summary>
        public float HeadY => BodyHeight + 0.35f;

        /// <summary>躯干中心高度：特效/点击判定的挂点。</summary>
        public float CenterY => BodyHeight * 0.5f;

        /// <summary>
        /// 体型基准高度（米）。旧版一律 2.6m，导致出战宠跟主角一样高、史莱姆跟人一般大，
        /// 尺度关系全乱——这是"战斗画面看着假"的重要来源。按单位类型分档后主次立刻分明。
        /// </summary>
        private static float BaseHeight(int kind) => kind switch
        {
            1 => 1.85f, // 宠物
            2 => 2.35f, // 怪物
            3 => 2.05f, // 召唤物
            _ => 2.6f,  // 角色本体
        };

        /// <summary>三型/宝宝体型倍率：精英×1.25 变异×1.15 宝宝×0.6。</summary>
        private static float RankScale(string rank) => rank switch
        {
            "elite" => 1.25f,
            "variant" => 1.15f,
            "baby" => 0.6f,
            _ => 1f,
        };

        /// <summary>
        /// 脚下软投影：立绘/模型全是 Unshaded，平行光投不出影子，人物因此看着像贴在地台上方"浮着"。
        /// 用一张径向渐变的黑色圆片平铺在 y≈0 处伪造接触阴影，成本极低但立刻把单位"钉"在地面上。
        /// RenderPriority 排在地台(-2)之后、目标环(0)之前，避免半透明排序抖动。
        /// </summary>
        private void BuildShadow()
        {
            _shadow = new Sprite3D
            {
                Name = "Shadow",
                Texture = BlobTexture(),
                Billboard = BaseMaterial3D.BillboardModeEnum.Disabled,
                Shaded = false,
                DoubleSided = false,
                TextureFilter = BaseMaterial3D.TextureFilterEnum.Linear,
                RenderPriority = -1,
                PixelSize = BodyHeight * 0.73f / 128f, // 128px 贴图 → 投影直径约体高的 0.73
            };
            AddChild(_shadow);
            _shadow.RotationDegrees = new Vector3(-90, 0, 0); // 立起的四边形放平贴地
            _shadow.Position = new Vector3(0, 0.02f, 0);
        }

        private static Texture2D BlobTexture()
        {
            if (_blob != null) return _blob;
            var g = new Gradient();
            g.SetColor(0, new Color(0, 0, 0, 0.5f));
            g.SetColor(1, new Color(0, 0, 0, 0f));
            g.AddPoint(0.45f, new Color(0, 0, 0, 0.42f)); // 芯部保持实、外圈快速化开
            _blob = new GradientTexture2D
            {
                Gradient = g,
                Fill = GradientTexture2D.FillEnum.Radial,
                FillFrom = new Vector2(0.5f, 0.5f),
                FillTo = new Vector2(1f, 0.5f),
                Width = 128,
                Height = 128,
            };
            return _blob;
        }

        /// <summary>五行色板（变异染色/徽标用）。</summary>
        private static Color ElementColor(string element) => element switch
        {
            "metal" => new Color(0.92f, 0.82f, 0.45f), // 鎏金
            "wood" => new Color(0.45f, 0.85f, 0.45f),  // 青翠
            "water" => new Color(0.45f, 0.65f, 0.95f), // 靛蓝
            "fire" => new Color(0.95f, 0.45f, 0.3f),   // 赤红
            "earth" => new Color(0.8f, 0.65f, 0.4f),   // 赭黄
            _ => Colors.White,
        };

        private static string ElementIcon(string element) => element switch
        {
            "metal" => "elem_metal", "wood" => "elem_wood", "water" => "elem_water",
            "fire" => "elem_fire", "earth" => "elem_earth", _ => "elem_none",
        };

        private void Build(ReportUnit data)
        {
            float rankScale = RankScale(data.rank);
            BodyHeight = BaseHeight(data.kind) * rankScale;

            BuildShadow();

            // ① tsm 3D 模型（职业/蚀影怪）：模型没有立绘那圈空白边距，同高度下要按比例收一点
            var model = CharacterModels.AttachBattle(this, data.appearanceId, BodyHeight * 0.885f);
            if (model != null)
            {
                _body = model;
                _anim = CharacterModels.FindAnimPlayer(model);
                _idleClip = FindClip("stand");
                _attackClip = FindClip("att01");
                _hitClip = FindClip("atted");
                _deadClip = FindClip("dead");
                if (_anim != null && _idleClip != null)
                {
                    _anim.GetAnimation(_idleClip).LoopMode = Animation.LoopModeEnum.Linear;
                    _anim.Play(_idleClip);
                }
                // 朝向对方（模型面朝 +Z → 我方转向 +X，敌方转向 -X）
                model.RotateY(Mathf.DegToRad(data.team == 0 ? 90 : -90));
            }
            else
            {
                // ② 2D 立绘回退
                string visualId = data.appearanceId;
                var tex = SpriteLoader.LoadAppearance(visualId);
                if (tex == null && data.unitId != null && data.unitId.StartsWith("c_"))
                {
                    // 玩家单位时装美术缺失 → 回退职业立绘
                    var ch = Core.GameManager.Instance?.Session?.Character;
                    if (ch != null && ConfigLoader.Classes.TryGetValue(ch.classId, out var cls))
                    {
                        visualId = cls.appearanceId;
                        tex = SpriteLoader.LoadAppearance(visualId);
                    }
                }
                _sprite = new SpriteAnimator { Name = "Body", UseBattleStance = true };
                AddChild(_sprite);
                _sprite.Setup(visualId, tex, BodyHeight * 0.87f);
                _sprite.Face(data.team == 1); // 敌方朝向我方
                _body = _sprite;
            }

            // 变异 = 五行染色（tsm Unshaded 材质直接乘色；2D 立绘 Modulate）
            if (data.rank == "variant")
            {
                var tint = ElementColor(data.element);
                if (_sprite != null) _sprite.Modulate = tint;
                else if (model != null) TintMeshes(model, tint);
            }

            // 头顶名字：五行/三型使用正式图标，名字只保留文本。
            MakeBadge(SpriteLoader.Load("ui_skin", ElementIcon(data.element)), new Vector3(-1.05f, HeadY, 0), 0.42f);
            string rankBadge = data.rank switch { "elite" => "badge_elite", "variant" => "badge_variant", _ => null };
            if (rankBadge != null)
                MakeBadge(SpriteLoader.Load("ui_skin", rankBadge), new Vector3(1.05f, HeadY, 0), 0.46f);
            var label = new Label3D
            {
                Text = UnitName,
                // 46 而不是 56：名字条宽度按世界尺寸算，56 时"风羽雏鸟"这种四字名会横着盖住旁边的队友
                FontSize = 46,
                PixelSize = 0.006f,
                Position = new Vector3(0, HeadY, 0),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                Shaded = false,
                OutlineSize = 8,
                OutlineModulate = new Color(0, 0, 0, 0.85f),
                Modulate = data.rank switch
                {
                    "elite" => new Color(1f, 0.85f, 0.3f),   // 精英金
                    "variant" => new Color(0.85f, 0.5f, 1f), // 变异紫
                    "baby" => new Color(1f, 0.75f, 0.85f),   // 宝宝粉
                    _ => Colors.White,
                },
            };
            AddChild(label);
            _overlays.Add(label);

            // 血条：底 + 填充（Sprite3D + 1x1 白纹，Centered=false 左对齐，靠 Scale.X 控制比例）
            // 宽度跟体型走，否则小体型宠物顶着一条跟主角一样长的血条
            _barWidth = 1.6f * Mathf.Clamp(BodyHeight / 2.6f, 0.72f, 1.25f);
            float barY = HeadY - 0.4f;
            MakeBar(new Color(0, 0, 0, 0.6f), 1f, barY, 0);
            _hpFill = MakeBar(Team == 0 ? new Color(0.3f, 0.9f, 0.4f) : new Color(0.95f, 0.5f, 0.2f),
                (float)_hp / _maxHp, barY, 1);
        }

        private void MakeBadge(Texture2D texture, Vector3 position, float height)
        {
            if (texture == null) return;
            var badge = SpriteLoader.CreateWorldSprite(this, texture, height);
            badge.Position = position;
            badge.NoDepthTest = true;
            badge.RenderPriority = 3;
            _overlays.Add(badge);
        }

        private Sprite3D MakeBar(Color color, float ratio, float y, int order)
        {
            var bar = new Sprite3D
            {
                Texture = White(),
                Modulate = color,
                PixelSize = 1f,                 // 1px 白纹 → 1 单位/Scale
                Centered = false,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                Shaded = false,
                RenderPriority = order,
                Position = new Vector3(-_barWidth / 2f, y, 0),
                Scale = new Vector3(_barWidth * ratio, 0.16f, 1),
            };
            AddChild(bar);
            _overlays.Add(bar);
            return bar;
        }

        // ── 表现接口（供 BattleDirector 调用） ──

        private string FindClip(string prefix)
        {
            if (_anim == null) return null;
            foreach (string a in _anim.GetAnimationList())
                if (a.StartsWith(prefix + "/")) return a;
            return null;
        }

        /// <summary>播放一次性动作后接回待机循环。</summary>
        private void PlayClip(string clip)
        {
            if (_anim == null || clip == null || !IsInstanceValid(_anim)) return;
            _anim.Play(clip, customBlend: 0.1);
            if (_idleClip != null && clip != _deadClip) _anim.Queue(_idleClip);
        }

        // The ground root follows the approach. Only the visual recoils, so a hit
        // cannot drag the shadow, HUD or an in-progress action back to formation.
        private async Task Travel(Vector3 destination, double seconds)
        {
            var start = Position;
            float length = start.DistanceTo(destination);
            if (length < 0.01f) return;
            _sprite?.Face(destination.X < start.X);
            _sprite?.Play("walk");
            var tween = CreateTween();
            tween.TweenMethod(Callable.From<float>(t =>
            {
                var next = start.Lerp(destination, t);
                _sprite?.AdvanceWalk(Position.DistanceTo(next));
                Position = next;
            }), 0f, 1f, seconds).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            await ToSignal(tween, Tween.SignalName.Finished);
        }

        // The fifth cell (index 4 of 8) is contact. Never let a long frame
        // skip it: the director awaits this method before consuming Damage.
        public async Task Strike(BattleUnitView target, bool close, bool repeat)
        {
            if (IsDead) return;
            float facing = Team == 0 ? 1f : -1f;
            Vector3 direction = Vector3.Right * facing;
            if (close)
            {
                var delta = target._basePos - _basePos;
                direction = delta.Normalized();
                foreach (var overlay in _overlays) overlay.Visible = false;
                float extension = _sprite?.UsesChain == true ? 0.47f : 0.435f;
                float reach = Mathf.Min(delta.Length(), (BodyHeight + target.BodyHeight) * extension);
                var contact = target._basePos - direction * reach;
                var ready = contact - direction * 0.38f;
                if (!repeat)
                    await Travel(ready, Mathf.Clamp(_basePos.DistanceTo(ready) / 31f, 0.16f, 0.32f));
            }
            var from = Position;
            var windup = from - direction * (close ? 0.17f : 0.10f);
            var end = close && !repeat ? from + direction * 0.38f : from;
            // If the custom clip is missing, keep the carried pose through
            // anticipation and set the planted pose at impact, not before.
            bool plantOnContact = close && _sprite != null && _sprite.PrepareStrike();
            if (!close) _sprite?.Play("cast");
            PlayClip(_attackClip);
            double prepareTime = ChainStrike ? (repeat ? 0.10 : 0.13) : WeaponStrike ? (repeat ? 0.105 : 0.16) : (repeat ? 0.045 : 0.12);
            double swingTime = ChainStrike ? 0.10 : WeaponStrike ? (repeat ? 0.10 : 0.125) : (repeat ? 0.065 : 0.11);
            var tween = CreateTween();
            tween.TweenMethod(Callable.From<float>(t =>
            {
                Position = from.Lerp(windup, t);
                _sprite?.SeekPose(t * 0.25f);
            }), 0f, 1f, prepareTime).SetTrans(Tween.TransitionType.Sine);
            System.Action<float> sweep = null;
            tween.TweenCallback(Callable.From(() => { sweep = VfxPlayer.MakeTrail(this, target, close); }));
            tween.TweenMethod(Callable.From<float>(t =>
            {
                Position = windup.Lerp(end, t);
                if (plantOnContact && t >= 0.72f) _sprite.Play("attack");
                _sprite?.SeekPose(0.25f + t * 0.25f);
                sweep?.Invoke(t);
            }), 0f, 1f, swingTime).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
            await ToSignal(tween, Tween.SignalName.Finished);
        }

        public async Task FollowThrough(double seconds)
        {
            // Cell five holds for contact, then the blade carries through the
            // target. Finish before the next combo windup can seek cell one.
            var follow = CreateTween();
            follow.TweenInterval(0.055);
            follow.TweenMethod(Callable.From<float>(_sprite.SeekPose), 0.625f, 1f,
                System.Math.Max(0.13, seconds - 0.055));
            await ToSignal(follow, Tween.SignalName.Finished);
        }

        public async Task Recover()
        {
            if (IsDead) return;
            if (_sprite != null && !WeaponStrike)
            {
                var finish = CreateTween();
                finish.TweenMethod(Callable.From<float>(_sprite.SeekPose), 0.5f, 1f, 0.10);
                await ToSignal(finish, Tween.SignalName.Finished);
            }
            await Travel(_basePos, 0.21);
            foreach (var overlay in _overlays) overlay.Visible = true;
            _sprite?.Face(Team == 1);
            _sprite?.Play("idle");
        }

        public void ApplyDamage(int amount, bool isCrit, bool isDot = false)
        {
            _hp = Mathf.Max(0, _hp - amount);
            UpdateBar();
            DamagePopup.Spawn(GetParent(), PopupAnchor(), amount.ToString(),
                isCrit ? DamagePopup.Style.Crit : isDot ? DamagePopup.Style.Dot : DamagePopup.Style.Normal);
            HitReact(isDot);
        }

        public void ApplyHeal(int amount)
        {
            _hp = Mathf.Min(_maxHp, _hp + amount);
            UpdateBar();
            DamagePopup.Spawn(GetParent(), PopupAnchor(), "+" + amount, DamagePopup.Style.Heal);
        }

        public void ShowBuffIcon(string buffId, bool applied) =>
            ShowStatusText((applied ? "+" : "-") + ShortBuffName(buffId));

        public void ShowStatusText(string text) =>
            DamagePopup.Spawn(GetParent(), GlobalPosition + Vector3.Up * BodyHeight, text, DamagePopup.Style.Status);

        /// <summary>已死亡（收到 Death 事件后置位），交互模式目标选择用。</summary>
        public bool IsDead { get; private set; }

        public void PlayDeath()
        {
            IsDead = true;
            // 投影 + 名字条/徽标/血条一起淡出（立绘的淡出在下面按 3D/2D 分支各自处理）
            var faders = new System.Collections.Generic.List<Node3D>(_overlays);
            if (_shadow != null) faders.Add(_shadow);
            foreach (var n in faders)
            {
                if (n == null || !IsInstanceValid(n)) continue;
                var c = n.Get("modulate").AsColor(); // 血条本身靠 modulate 上色，只能改 alpha
                c.A = 0;
                CreateTween().TweenProperty(n, "modulate", c, 0.5);
                // Label3D 的描边是独立通道，不一起淡就会在草地上留一圈黑色鬼影文字
                if (n is Label3D lb)
                {
                    var o = lb.OutlineModulate; o.A = 0;
                    CreateTween().TweenProperty(lb, "outline_modulate", o, 0.5);
                }
            }
            if (_anim != null && _deadClip != null && IsInstanceValid(_anim))
            {
                _anim.Play(_deadClip, customBlend: 0.1); // 死亡动画停在末帧（不接待机）
                return;
            }
            if (_sprite == null) { _body.Visible = false; return; }
            var t = CreateTween();
            t.SetParallel(true);
            t.TweenProperty(_sprite, "scale", _sprite.Scale * 0.35f, 0.4);
            var faded = _sprite.Modulate; faded.A = 0;
            t.TweenProperty(_sprite, "modulate", faded, 0.4);
        }

        private void UpdateBar() =>
            _hpFill.Scale = new Vector3(_barWidth * ((float)_hp / _maxHp), 0.16f, 1);

        private void HitReact(bool dot)
        {
            if (IsDead) return;
            var origin = _body.Position;
            if (!dot)
            {
                var t = CreateTween();
                var push = Vector3.Right * (Team == 0 ? -0.19f : 0.19f);
                t.TweenProperty(_body, "position", origin + push, 0.045).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
                t.TweenProperty(_body, "position", origin, 0.105).SetTrans(Tween.TransitionType.Sine);
                PlayClip(_hitClip);
            }
            if (_sprite == null) return;
            if (!dot)
            {
                _sprite.Play("hit");
                var reaction = CreateTween();
                reaction.TweenMethod(Callable.From<float>(_sprite.SeekPose), 0f, 1f, _sprite.SlimeRecoil ? 0.24 : 0.14);
                reaction.TweenCallback(Callable.From(() => { if (!IsDead) _sprite.EndReaction(); }));
            }
            var tint = _sprite.Modulate;
            _sprite.Modulate = tint * (dot ? new Color(0.8f, 1.15f, 0.7f) : new Color(1.5f, 0.8f, 0.65f));
            CreateTween().TweenProperty(_sprite, "modulate", tint, 0.13);
        }

        /// <summary>变异染色：把模型全部表面材质乘上五行色（tsm 材质是 Unshaded + 贴图，乘色即变调）。</summary>
        private static void TintMeshes(Node root, Color tint)
        {
            if (root is MeshInstance3D mi && mi.Mesh != null)
                for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++)
                    if (mi.GetActiveMaterial(i) is StandardMaterial3D mat)
                        mat.AlbedoColor = tint;
            foreach (var child in root.GetChildren())
                TintMeshes(child, tint);
        }

        private static string ShortBuffName(string buffId)
        {
            if (string.IsNullOrEmpty(buffId)) return "";
            if (buffId.Contains("atk")) return "攻击";
            if (buffId.Contains("def")) return "防御";
            if (buffId.Contains("speed")) return "速度";
            if (buffId.Contains("crit")) return "暴击";
            if (buffId.Contains("poison")) return "中毒";
            if (buffId.Contains("stun")) return "眩晕";
            return "状态";
        }

        private static Texture2D White()
        {
            if (_white != null) return _white;
            var img = Image.CreateEmpty(1, 1, false, Image.Format.Rgba8);
            img.Fill(Colors.White);
            _white = ImageTexture.CreateFromImage(img);
            return _white;
        }
    }
}
