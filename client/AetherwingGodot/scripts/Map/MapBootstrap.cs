using Godot;
using Aetherwing.Godot.Core;
using Aetherwing.Godot.Data;
using Aetherwing.Godot.UI;

namespace Aetherwing.Godot.Map
{
    /// <summary>
    /// 地图场景唯一入口（对应 Unity 版 MapBootstrap）：按配置表程序化搭建整张地图——
    /// 地面、NPC、怪点、传送门、玩家、相机、HUD。挂在 GameManager.EnterMap 创建的 Map 根节点上。
    /// 平坦无障碍地面，用直线移动替代 NavMesh（见 PlayerController）。
    /// </summary>
    public partial class MapBootstrap : Node3D
    {
        public string MapId;

        private PlayerController _player;
        private string _playerAppearance;
        private CameraRig _camera;
        private readonly System.Collections.Generic.List<(Label3D Label, float Height)> _labels = new();
        private readonly System.Collections.Generic.List<(Sprite3D Sprite, float Width, float Height)> _foreground = new();

        internal void TrackForeground(Sprite3D sprite, float width, float height) =>
            _foreground.Add((sprite, width, height));

        public override void _Process(double delta)
        {
            if (_camera == null || _player == null) return;
            foreach (var (label, height) in _labels)
            {
                float lift = label.GetParent() == _player && _player.IsMounted ? _player.MountHoverHeight : 0;
                label.Position = _camera.GlobalBasis.Y * height + Vector3.Up * lift;
            }
            var feet = _player.GlobalPosition;
            var focus = feet + _camera.GlobalBasis.Y * (_player.IsMounted ? 1.65f : 0.95f);
            var screen = _camera.UnprojectPosition(focus);
            float playerDepth = _camera.ToLocal(feet).Z;
            foreach (var (sprite, width, height) in _foreground)
            {
                var pos = sprite.GlobalPosition;
                bool blocked = false;
                if (!_camera.IsPositionBehind(pos) && _camera.ToLocal(pos).Z > playerDepth)
                {
                    var bottom = _camera.UnprojectPosition(pos);
                    var top = _camera.UnprojectPosition(pos + _camera.GlobalBasis.Y * height);
                    float halfWidth = (bottom.Y - top.Y) * 0.5f * width / height;
                    blocked = screen.Y >= top.Y && screen.Y <= bottom.Y &&
                              Mathf.Abs(screen.X - bottom.X) < halfWidth;
                }
                var color = sprite.Modulate;
                float alpha = Mathf.MoveToward(color.A, blocked ? 0.28f : 1f, (float)delta * 5f);
                if (alpha == color.A) continue;
                // Alpha scissor would discard the entire silhouette below the threshold.
                sprite.AlphaCut = alpha < 1f ? SpriteBase3D.AlphaCutMode.Disabled : SpriteBase3D.AlphaCutMode.Discard;
                color.A = alpha;
                sprite.Modulate = color;
            }
        }

        public override void _Ready()
        {
            ConfigLoader.LoadAll();
            var map = ConfigLoader.Maps[MapId];

            BuildEnvironment(BiomeLibrary.Of(map));
            BuildGround(map);
            MapDecorator.Decorate(this, MapId);
            BuildNpcs(map);
            BuildMonsterSpawns(map);
            BuildPortals(map);

            var player = BuildPlayer(map);
            _camera = BuildCamera(player);
            ProcessPriority = _camera.ProcessPriority + 1;

            // 暗雷追踪器：仅野外且启用暗雷的地图挂载
            if (map.mapType == "field" && map.encounter is { enabled: true })
                AddChild(new EncounterTracker { Player = player });

            // 常驻 UI（CanvasLayer，渲染独立于 3D）
            AddChild(new ToastPanel());
            AddChild(new DialoguePanel());
            WorldHud.Create(this, player);

            GD.Print($"[Map] 已搭建 {MapId} ({map.name}): NPC{map.npcs?.Count} 怪点{map.monsterSpawns?.Count} 传送门{map.portals?.Count}");

            // 时装/变身导致外观变化时（RefreshCharacter 触发），即时重建玩家立绘
            EventBus.CharacterChanged += OnCharacterChanged;
        }

        public override void _ExitTree()
        {
            EventBus.CharacterChanged -= OnCharacterChanged;
        }

        private void OnCharacterChanged()
        {
            var ch = GameManager.Instance.Session.Character;
            if (ch == null || _player == null || !IsInstanceValid(_player)) return;
            if (ch.appearanceId == _playerAppearance) return;
            ApplyPlayerAppearance(_player);
        }

        private void BuildEnvironment(string biome)
        {
            Color sky = biome switch
            {
                "snow" => new Color(0.62f, 0.72f, 0.85f),   // 冷冽晴空
                "cave" => new Color(0.12f, 0.1f, 0.17f),    // 洞窟幽暗
                "desert" => new Color(0.72f, 0.6f, 0.42f),  // 沙尘暖黄
                _ => new Color(0.35f, 0.5f, 0.7f),
            };
            var env = new global::Godot.Environment
            {
                BackgroundMode = global::Godot.Environment.BGMode.Color,
                BackgroundColor = sky,
                // 有受光材质的场景必须显式取色，否则环境光取背景色（bug-071）
                AmbientLightSource = global::Godot.Environment.AmbientSource.Color,
                AmbientLightColor = Colors.White,
                AmbientLightEnergy = 1f,
            };
            ToonStyle.ApplyAdjustments(env, biome);
            if (MapId == "map_maincity")
            {
                env.AdjustmentSaturation = 1.05f;
                env.AdjustmentContrast = 1.03f;
            }
            AddChild(new WorldEnvironment { Environment = env });

            // 平行光：给 3D 角色（受光材质）打亮；装饰/地面是 Unshaded 不受影响
            Color sunColor = biome == "city" ? new Color(1f, 0.95f, 0.85f) : Colors.White;
            var sun = new DirectionalLight3D { LightEnergy = 1.1f, LightColor = sunColor };
            AddChild(sun);
            sun.RotationDegrees = new Vector3(-50, -30, 0);
        }

        private void BuildGround(MapConfig map)
        {
            // 生态驱动（BiomeLibrary），不再按 mapId 硬编码
            string biome = BiomeLibrary.Of(map);

            var body = new StaticBody3D { Name = "Ground" };
            AddChild(body);

            var mat = new StandardMaterial3D
            {
                AlbedoColor = BiomeLibrary.GroundColor(biome),
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            };

            if (MapDecorator.LoadTexture(BiomeLibrary.GroundTexture(biome)) is { } groundTex)
            {
                mat.AlbedoTexture = groundTex;
                mat.AlbedoColor = Colors.White;
                mat.Uv1Scale = new Vector3(10, 10, 1);
            }

            var mesh = new MeshInstance3D
            {
                Mesh = new PlaneMesh { Size = new Vector2(100, 100) },
                MaterialOverride = mat,
            };
            if (MapId == "map_maincity" && mat.AlbedoTexture != null &&
                MapDecorator.LoadTexture("ground_grass") is { } lawn &&
                GD.Load<Shader>("res://shaders/chengtian_court.gdshader") is { } shader)
            {
                var court = new ShaderMaterial { Shader = shader };
                court.SetShaderParameter("stone", mat.AlbedoTexture);
                court.SetShaderParameter("garden", lawn);
                mesh.MaterialOverride = court;
            }
            body.AddChild(mesh);

            var col = new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(100, 0.2f, 100) } };
            col.Position = new Vector3(0, -0.1f, 0); // 顶面在 y=0
            body.AddChild(col);
        }

        private void BuildNpcs(MapConfig map)
        {
            if (map.npcs == null) return;
            foreach (var npcId in map.npcs)
            {
                if (!ConfigLoader.Npcs.TryGetValue(npcId, out var npc)) continue;
                var node = new NpcInteractable { Name = "NPC_" + npcId, NpcId = npcId };
                node.Position = new Vector3(npc.position.x, 0, npc.position.z);
                AddChild(node);
                AddBox(node, new Vector3(1.2f, 2.2f, 0.6f), 1.1f);

                var body = new Node3D { Position = new Vector3(0, 1f, 0) };
                node.AddChild(body);
                var model = Data.CharacterModels.Attach(body, npc.appearanceId, 2.1f);
                if (model != null)
                {
                    model.Position += new Vector3(0, -1f, 0); // Body 基线 y=1 是 2D 立绘用，3D 脚底补偿回地面
                    var ap = Data.CharacterModels.FindAnimPlayer(model);
                    if (ap != null && ap.HasAnimation(Data.CharacterModels.LastIdleAnim))
                    {
                        ap.GetAnimation(Data.CharacterModels.LastIdleAnim).LoopMode = Animation.LoopModeEnum.Linear;
                        ap.Play(Data.CharacterModels.LastIdleAnim);
                    }
                }
                else
                {
                    var anim = new Data.SpriteAnimator();
                    body.AddChild(anim);
                    anim.Setup(npc.appearanceId, Data.SpriteLoader.LoadAppearance(npc.appearanceId), 1.82f);
                    anim.Position = Vector3.Down;
                    SpriteFootprint.AddContact(node, Vector3.Zero, 1.35f, 0.42f);
                    anim.Play("idle");
                }
                CreateLabel(node, npc.name, new Color(1f, 0.95f, 0.6f), 2.6f);
            }
        }

        private void BuildMonsterSpawns(MapConfig map)
        {
            if (map.monsterSpawns == null) return;
            foreach (var spawn in map.monsterSpawns)
            {
                if (!ConfigLoader.MonsterGroups.TryGetValue(spawn.groupId, out var group)) continue;
                var node = new MonsterSpawnPoint { Name = "Spawn_" + spawn.groupId, GroupId = spawn.groupId };
                node.Position = new Vector3(spawn.x, 0, spawn.z);
                AddChild(node);
                AddBox(node, new Vector3(1.6f, 2.2f, 0.8f), 1.0f);

                var vis = Data.SpriteLoader.CreateWorldSprite(node, Data.SpriteLoader.LoadAppearance(LeadMonsterAppearance(group)), 2.4f);
                SpriteFootprint.Anchor(vis, 1.94f);
                SpriteFootprint.AddContact(node, Vector3.Zero, 1.5f, 0.42f);
                CreateLabel(node, group.name, new Color(1f, 0.6f, 0.6f), 2.8f);
            }
        }

        private static string LeadMonsterAppearance(MonsterGroupConfig group)
        {
            if (group.members != null)
                foreach (var memberId in group.members)
                    if (ConfigLoader.Monsters.TryGetValue(memberId, out var m))
                        return m.appearanceId;
            return null;
        }

        private void BuildPortals(MapConfig map)
        {
            if (map.portals == null) return;
            foreach (var portal in map.portals)
            {
                var node = new PortalPoint { Name = "Portal_" + portal.toMapId, ToMapId = portal.toMapId };
                node.Position = new Vector3(portal.x, 0, portal.z);
                AddChild(node);
                AddBox(node, new Vector3(2f, 3f, 2f), 1.5f);

                if (MapId == "map_maincity")
                {
                    // Keep the original interaction volume, but mark it on the paving.
                    foreach (float radius in new[] { 0.72f, 0.94f })
                        node.AddChild(new MeshInstance3D
                        {
                            Mesh = new TorusMesh { InnerRadius = radius - 0.038f, OuterRadius = radius + 0.038f },
                            Position = Vector3.Up * 0.055f,
                            MaterialOverride = new StandardMaterial3D
                            {
                                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                                AlbedoColor = new Color(1f, 0.89f, 0.55f)
                            }
                        });
                    CreateLabel(node, "◇ " + portal.name, new Color(1f, 0.92f, 0.70f), 1.0f);
                    continue;
                }
                // 发光柱：青蓝色半透明圆柱
                var mesh = new MeshInstance3D
                {
                    Mesh = new CylinderMesh { TopRadius = 0.7f, BottomRadius = 0.7f, Height = 3f },
                    MaterialOverride = new StandardMaterial3D
                    {
                        AlbedoColor = new Color(0.5f, 0.7f, 1f, 0.55f),
                        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    },
                };
                mesh.Position = new Vector3(0, 1.5f, 0);
                node.AddChild(mesh);
                CreateLabel(node, "▶ " + portal.name, new Color(0.7f, 0.85f, 1f), 3.4f);
            }
        }

        private PlayerController BuildPlayer(MapConfig map)
        {
            var session = GameManager.Instance.Session;
            var ch = session.Character;

            // 出生位置：同图沿用上次坐标，跨图用出生点
            Vector3 pos = ch.currentMapId == MapId &&
                          (Mathf.Abs((float)ch.posX) > 0.01f || Mathf.Abs((float)ch.posZ) > 0.01f)
                ? new Vector3((float)ch.posX, 0, (float)ch.posZ)
                : new Vector3(map.spawnPoint.x, 0, map.spawnPoint.z);

            var player = new PlayerController { Name = "Player" };
            player.Position = pos;
            AddChild(player);

            var body = new Node3D { Name = "Body", Position = new Vector3(0, 1f, 0) };
            player.AddChild(body);
            SpriteFootprint.AddContact(player, Vector3.Zero, 1.4f, 0.46f);
            _player = player;
            ApplyPlayerAppearance(player);

            CreateLabel(player, ch.name, Colors.White, 2.4f);
            return player;
        }

        /// <summary>
        /// 按会话角色重建玩家形象。优先级：
        /// ① 当前外观的 3D 模型（职业 → KayKit CC0 角色，带走/待机动画）
        /// ② 当前外观的 2D 立绘（变身/时装美术）
        /// ③ 变身 2D 立绘 → ④ 职业 3D 模型（时装缺美术时）→ ⑤ 职业 2D 立绘
        /// </summary>
        private void ApplyPlayerAppearance(PlayerController player)
        {
            var ch = GameManager.Instance.Session.Character;
            var body = player.GetNodeOrNull<Node3D>("Body");
            if (ch == null || body == null) return;

            foreach (var child in body.GetChildren()) child.QueueFree();

            string clsAppearance = ConfigLoader.Classes.TryGetValue(ch.classId, out var cls) ? cls.appearanceId : null;

            Data.SpriteAnimator animSprite = null;
            var model = CharacterModels.Attach(body, ch.appearanceId, 2.1f);
            if (model == null)
            {
                string visualId = ch.appearanceId;
                var tex = Data.SpriteLoader.LoadAppearance(visualId);
                if (tex == null && !string.IsNullOrEmpty(ch.activeMorphId) && ConfigLoader.Morphs.TryGetValue(ch.activeMorphId, out var morph))
                {
                    visualId = morph.appearanceId;
                    tex = Data.SpriteLoader.LoadAppearance(visualId);
                }
                if (tex == null)
                    model = CharacterModels.Attach(body, clsAppearance, 2.1f);
                if (model == null)
                {
                    if (tex == null) visualId = clsAppearance;
                    animSprite = new Data.SpriteAnimator { Position = Vector3.Down };
                    body.AddChild(animSprite);
                    animSprite.Setup(visualId, tex ?? SpriteLoader.LoadAppearance(visualId), 1.82f);
                }
            }

            // Body 基线在 y=1（2D 立绘居中所需），3D 模型脚底补偿回地面；骑乘抬升 Body 时随之悬浮
            if (model != null) model.Position += new Vector3(0, -1f, 0);

            player.SetAnimator(model != null ? CharacterModels.FindAnimPlayer(model) : null,
                CharacterModels.LastIdleAnim, CharacterModels.LastWalkAnim);
            player.SetSpriteAnimator(model != null ? null : animSprite);
            _playerAppearance = ch.appearanceId;
        }

        private CameraRig BuildCamera(PlayerController player)
        {
            var cam = new CameraRig { Name = "Camera", Target = player, Current = true };
            if (MapId == "map_maincity") cam.Fov = 60f;
            AddChild(cam);

            string bgName = BiomeLibrary.Backdrop(MapId, BiomeLibrary.Of(ConfigLoader.Maps[MapId]));
            if (bgName != null)
                Data.SpriteLoader.CreateCameraBackdrop(cam, Data.SpriteLoader.Load("Scenes", bgName), 38f);
            return cam;
        }

        // ── 工具 ──

        private static void AddBox(Node3D parent, Vector3 size, float centerY)
        {
            var col = new CollisionShape3D { Shape = new BoxShape3D { Size = size } };
            col.Position = new Vector3(0, centerY, 0);
            parent.AddChild(col);
        }

        private void CreateLabel(Node3D parent, string text, Color color, float height)
        {
            var label = new Label3D
            {
                Text = text,
                Modulate = color,
                FontSize = 64,
                PixelSize = parent is NpcInteractable ? 0.0062f : 0.0075f,
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
                NoDepthTest = true,
                Shaded = false,
                OutlineSize = 12,
                OutlineModulate = new Color(0, 0, 0, 0.85f),
                Position = Vector3.Up * height,
            };
            parent.AddChild(label);
            if (parent is not PortalPoint) _labels.Add((label, height * 0.86f + 0.12f));
        }
    }
}
