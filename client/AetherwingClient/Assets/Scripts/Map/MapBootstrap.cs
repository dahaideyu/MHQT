using Unity.AI.Navigation;
using UnityEngine;

namespace Aetherwing.Client.Map
{
    /// <summary>
    /// 地图场景唯一入口：按配置表程序化搭建整张地图——
    /// 地面、NPC、怪点、传送门、玩家、相机、HUD、NavMesh。
    /// 场景文件里只需要一个挂着本组件的空物体（由 SceneBuilder 生成）。
    /// </summary>
    public class MapBootstrap : MonoBehaviour
    {
        public string mapId;

        private void Start()
        {
            Data.ConfigLoader.LoadAll();
            var map = Data.ConfigLoader.Maps[mapId];

            BuildGround(map);
            BuildNpcs(map);
            BuildMonsterSpawns(map);
            BuildPortals(map);

            var player = BuildPlayer(map);
            BuildCamera(player.transform);
            UI.WorldHud.Create(player);

            UI.ToastPanel.Show($"进入 {map.name}");
        }

        private void BuildGround(Data.MapConfig map)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(10, 1, 10); // 100×100m
            ground.GetComponent<Renderer>().material.color = mapId switch
            {
                "map_starter" => new Color(0.45f, 0.62f, 0.35f),  // 草绿
                "map_wildfield" => new Color(0.55f, 0.58f, 0.32f),// 原野黄绿
                _ => new Color(0.55f, 0.55f, 0.6f)                // 城市石灰
            };

            // 运行时烘焙 NavMesh，省去编辑器手工烘焙
            var surface = ground.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.BuildNavMesh();
        }

        private void BuildNpcs(Data.MapConfig map)
        {
            foreach (var npcId in map.npcs)
            {
                var npc = Data.ConfigLoader.Npcs[npcId];
                // 根物体只承载交互组件 + 点击用碰撞盒，视觉交给子物体的 Sprite 公告板。
                var go = new GameObject("NPC_" + npcId);
                go.transform.position = new Vector3(npc.position.x, 0f, npc.position.z);

                var col = go.AddComponent<BoxCollider>();
                col.center = new Vector3(0, 1.1f, 0);
                col.size = new Vector3(1.2f, 2.2f, 0.6f);
                go.AddComponent<NpcInteractable>().npcId = npcId;

                var sprite = Data.SpriteLoader.LoadAppearance(npc.appearanceId);
                var vis = Data.SpriteLoader.CreateWorldSprite(go.transform, sprite, 2.2f);
                vis.transform.localPosition = new Vector3(0, 1.1f, 0);

                CreateLabel(go.transform, npc.name, new Color(1f, 0.95f, 0.6f));
            }
        }

        private void BuildMonsterSpawns(Data.MapConfig map)
        {
            foreach (var spawn in map.monsterSpawns)
            {
                var group = Data.ConfigLoader.MonsterGroups[spawn.groupId];
                var go = new GameObject("Spawn_" + spawn.groupId);
                go.transform.position = new Vector3(spawn.x, 0f, spawn.z);

                var col = go.AddComponent<BoxCollider>();
                col.center = new Vector3(0, 1.0f, 0);
                col.size = new Vector3(1.6f, 2.2f, 0.8f);
                go.AddComponent<MonsterSpawnPoint>().groupId = spawn.groupId;

                var sprite = Data.SpriteLoader.LoadAppearance(LeadMonsterAppearance(group));
                var vis = Data.SpriteLoader.CreateWorldSprite(go.transform, sprite, 2.4f);
                vis.transform.localPosition = new Vector3(0, 1.0f, 0);

                CreateLabel(go.transform, group.name, new Color(1f, 0.6f, 0.6f), 2.6f);
            }
        }

        /// <summary>怪点用怪物组里第一只可解析的成员立绘代表。</summary>
        private static string LeadMonsterAppearance(Data.MonsterGroupConfig group)
        {
            if (group.members != null)
                foreach (var memberId in group.members)
                    if (Data.ConfigLoader.Monsters.TryGetValue(memberId, out var m))
                        return m.appearanceId;
            return null;
        }

        private void BuildPortals(Data.MapConfig map)
        {
            foreach (var portal in map.portals)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "Portal_" + portal.toMapId;
                go.transform.position = new Vector3(portal.x, 1.5f, portal.z);
                go.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
                go.GetComponent<Renderer>().material.color = new Color(0.5f, 0.7f, 1f, 0.8f);
                go.AddComponent<PortalPoint>().toMapId = portal.toMapId;
                CreateLabel(go.transform, "▶ " + portal.name, new Color(0.7f, 0.85f, 1f), 2.2f);
            }
        }

        private PlayerController BuildPlayer(Data.MapConfig map)
        {
            var session = Core.GameManager.Instance.Session;
            var go = new GameObject("Player");

            // 出生位置：同图用上次坐标，跨图用出生点
            Vector3 pos = session.Character.currentMapId == mapId &&
                          (Mathf.Abs((float)session.Character.posX) > 0.01f ||
                           Mathf.Abs((float)session.Character.posZ) > 0.01f)
                ? new Vector3((float)session.Character.posX, 0, (float)session.Character.posZ)
                : new Vector3(map.spawnPoint.x, 0, map.spawnPoint.z);
            go.transform.position = pos;

            // 角色立绘：变身中显示变身形态，否则用职业立绘。Body 无碰撞盒，避免射线打到自己。
            string appearanceId = null;
            var ch = session.Character;
            if (!string.IsNullOrEmpty(ch.activeMorphId) &&
                Data.ConfigLoader.Morphs.TryGetValue(ch.activeMorphId, out var morph))
                appearanceId = morph.appearanceId;
            else if (Data.ConfigLoader.Classes.TryGetValue(ch.classId, out var cls))
                appearanceId = cls.appearanceId;

            var body = Data.SpriteLoader.CreateWorldSprite(
                go.transform, Data.SpriteLoader.LoadAppearance(appearanceId), 2.2f);
            body.name = "Body";
            body.transform.localPosition = new Vector3(0, 1f, 0);

            var agent = go.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = 0.4f;
            agent.height = 2f;

            CreateLabel(go.transform, session.Character.name, Color.white, 2.4f);
            return go.AddComponent<PlayerController>();
        }

        private void BuildCamera(Transform target)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.35f, 0.5f, 0.7f);
            var follow = cam.gameObject.GetComponent<CameraFollow>() ??
                         cam.gameObject.AddComponent<CameraFollow>();
            follow.target = target;

            if (Object.FindFirstObjectByType<Light>() == null)
            {
                var lightGo = new GameObject("Sun");
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                lightGo.transform.rotation = Quaternion.Euler(55, -30, 0);
            }

            // 远景幕布：按地图选概念图
            string bgName = mapId switch
            {
                "map_starter" => "scene_starter_village",
                "map_wildfield" => "scene_wildfield",
                "map_maincity" => "scene_maincity",
                _ => "scene_starter_village"
            };
            Data.SpriteLoader.CreateCameraBackdrop(cam, Data.SpriteLoader.Load("Scenes", bgName), 38f);
        }

        private static void CreateLabel(Transform parent, string text, Color color, float height = 2.6f)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0, height, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 48;
            tm.characterSize = 0.06f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = color;
            go.AddComponent<Billboard>();
        }
    }

    /// <summary>让标签始终面向相机。</summary>
    public class Billboard : MonoBehaviour
    {
        private void LateUpdate()
        {
            if (Camera.main != null)
                transform.rotation = Camera.main.transform.rotation;
        }
    }

    /// <summary>简易跟随相机：45°俯视。</summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0, 12, -9);

        private void LateUpdate()
        {
            if (target == null) return;
            transform.position = Vector3.Lerp(transform.position, target.position + offset, Time.deltaTime * 5f);
            transform.LookAt(target.position + Vector3.up * 1.2f);
        }
    }
}
