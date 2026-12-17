using System;
using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.Network;

namespace Aetherwing.Godot.Map
{
    /// <summary>
    /// 点击寻路控制器（对应 Unity 版 PlayerController）。左键点地面移动，点 NPC/怪/传送门交互。
    /// 地图为平坦无障碍地面，故用直线移动替代 NavMesh（Godot 适配：更稳、无需运行时烘焙）。
    /// 通过 _UnhandledInput 接收点击——HUD 上的点击会被 Control 先吃掉，天然不误触。
    /// </summary>
    public partial class PlayerController : Node3D
    {
        public float BaseSpeed = 4.5f;
        public float MountSpeedMultiplier = 1.5f;
        public float MountHoverHeight = 0.8f;

        private Node3D _body;          // 立绘/模型子节点（Sprite3D 或 3D 角色的父 Node3D）
        private Node3D _mountVisual;
        private float _speed;
        private bool _mounted;

        // 3D 角色动画（2D 立绘时为 null）；动画名由 SetAnimator 按管线传入（tsm=stand/run 库, KayKit=Idle/Walking_A）
        private AnimationPlayer _anim;
        private string _idleAnim = "Idle";
        private string _walkAnim = "Walking_A";

        // 2D 立绘动画（SpriteAnimator：有 sprite sheet 走逐帧，否则程序化起伏）；与 _anim 二选一
        private Data.SpriteAnimator _spriteAnim;

        private bool _moving;
        private Vector3 _dest;
        private float _arriveDist = 0.15f;
        private Action _onArrive;
        private double _syncTimer;

        public bool IsMounted => _mounted;

        public override void _Ready()
        {
            _speed = BaseSpeed;
            _body = GetNodeOrNull<Node3D>("Body");
        }

        public override void _UnhandledInput(InputEvent ev)
        {
            if (ev is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
                HandleClick(mb.Position);
        }

        private void HandleClick(Vector2 screenPos)
        {
            var cam = GetViewport().GetCamera3D();
            if (cam == null) return;

            var from = cam.ProjectRayOrigin(screenPos);
            var to = from + cam.ProjectRayNormal(screenPos) * 500f;
            var query = PhysicsRayQueryParameters3D.Create(from, to);
            var hit = GetWorld3D().DirectSpaceState.IntersectRay(query);
            if (hit.Count == 0) return;

            var point = (Vector3)hit["position"];
            var collider = (Node)hit["collider"];

            switch (collider)
            {
                case NpcInteractable npc: MoveTo(point, 1.3f, npc.Interact); break;
                case MonsterSpawnPoint spawn: MoveTo(point, 1.3f, spawn.Engage); break;
                case PortalPoint portal: MoveTo(point, 1.3f, portal.Travel); break;
                default: MoveTo(point, 0.15f, null); break; // 地面
            }
        }

        public void MoveTo(Vector3 dest, float arriveDist = 0.15f, Action onArrive = null)
        {
            _dest = new Vector3(dest.X, 0, dest.Z);
            _arriveDist = arriveDist;
            _onArrive = onArrive;
            _moving = true;
            PlayAnim(_walkAnim);
        }

        /// <summary>中断当前移动并清空到达回调（暗雷触发时防止战后仍执行旧交互，见风险6）。</summary>
        public void CancelMove()
        {
            _moving = false;
            _onArrive = null;
            PlayAnim(_idleAnim);
        }

        /// <summary>3D 角色的动画驱动；传 null 表示当前是 2D 立绘（无动画）。walk/idle 设为循环。</summary>
        public void SetAnimator(AnimationPlayer anim, string idleAnim = "Idle", string walkAnim = "Walking_A")
        {
            _anim = anim;
            _idleAnim = idleAnim;
            _walkAnim = walkAnim;
            if (_anim == null) return;
            foreach (var name in new[] { _idleAnim, _walkAnim })
                if (_anim.HasAnimation(name))
                    _anim.GetAnimation(name).LoopMode = Animation.LoopModeEnum.Linear;
            PlayAnim(_moving ? _walkAnim : _idleAnim);
        }

        /// <summary>2D 立绘的动画驱动（SpriteAnimator）。与 SetAnimator 二选一：3D 走 _anim，2D 走 _spriteAnim。</summary>
        public void SetSpriteAnimator(Data.SpriteAnimator anim)
        {
            if (anim != null && _spriteAnim != null && IsInstanceValid(_spriteAnim))
                anim.Face(_spriteAnim.FacingLeft);
            _spriteAnim = anim;
            _spriteAnim?.Play(_moving && !_mounted ? "walk" : "idle");
        }

        private void PlayAnim(string name)
        {
            if (_anim != null && IsInstanceValid(_anim) && _anim.HasAnimation(name) && _anim.CurrentAnimation != name)
                _anim.Play(name, customBlend: 0.15);
            // 2D 立绘走 SpriteAnimator（walk/idle 语义统一）
            _spriteAnim?.Play(name == _walkAnim && !_mounted ? "walk" : "idle");
        }

        public override void _PhysicsProcess(double delta)
        {
            if (_moving)
            {
                var pos = GlobalPosition;
                var flat = new Vector3(pos.X, 0, pos.Z);
                var to = _dest - flat;
                float dist = to.Length();
                if (dist <= _arriveDist)
                {
                    _moving = false;
                    PlayAnim(_idleAnim);
                    var cb = _onArrive; _onArrive = null;
                    cb?.Invoke();
                }
                else
                {
                    float step = Mathf.Min(_speed * (float)delta, dist);
                    GlobalPosition = pos + to.Normalized() * step;
                    if (_spriteAnim != null)
                    {
                        if (Mathf.Abs(to.X) > dist * 0.12f) _spriteAnim.Face(to.X < 0);
                        _spriteAnim.AdvanceWalk(step);
                    }

                    // 3D 模型朝向移动方向平滑转身（KayKit 模型面朝 +Z；2D 立绘是公告板，无需转）
                    if (_anim != null)
                    {
                        _body ??= GetNodeOrNull<Node3D>("Body");
                        if (_body != null)
                        {
                            float yaw = Mathf.Atan2(to.X, to.Z);
                            var rot = _body.Rotation;
                            rot.Y = Mathf.LerpAngle(rot.Y, yaw, Mathf.Min(1f, 12f * (float)delta));
                            _body.Rotation = rot;
                        }
                    }
                }
            }

            // 每 3 秒把位置同步给服务端
            _syncTimer += delta;
            if (_syncTimer >= 3.0)
            {
                _syncTimer = 0;
                SyncPosition();
            }
        }

        /// <summary>骑乘/取消骑乘飞行宠物（纯表现 + 移速加成，对应 Unity 版 SetMounted）。</summary>
        public void SetMounted(bool mounted)
        {
            _mounted = mounted;
            _spriteAnim?.Play(_moving && !mounted ? "walk" : "idle");
            _speed = mounted ? BaseSpeed * MountSpeedMultiplier : BaseSpeed;

            // Body 在本节点 _Ready 之后才由 MapBootstrap 挂上，_Ready 里查不到，这里惰性补查（bug-070）
            _body ??= GetNodeOrNull<Node3D>("Body");
            if (_body != null)
                _body.Position = new Vector3(0, mounted ? 1f + MountHoverHeight : 1f, 0);

            if (mounted && _mountVisual == null)
            {
                string app = null;
                var pet = GameManager.Instance.Session.Pets.Find(p => p.isActive && p.isFlying);
                if (pet != null && ConfigLoader.Pets.TryGetValue(pet.petDefId, out var pc))
                    app = pc.appearanceId;

                var visual = SpriteLoader.CreateWorldSprite(this, SpriteLoader.LoadAppearance(app), 1.6f);
                visual.Name = "MountVisual";
                visual.Position = new Vector3(0, 0.5f, 0.25f);
                _mountVisual = visual;
            }
            else if (!mounted && _mountVisual != null)
            {
                _mountVisual.QueueFree();
                _mountVisual = null;
            }
        }

        private async void SyncPosition()
        {
            var session = GameManager.Instance.Session;
            if (session.CharacterId == 0) return;
            var p = GlobalPosition;
            await GameApi.Move(session.CharacterId, session.Character.currentMapId, p.X, p.Y, p.Z);
        }
    }
}
