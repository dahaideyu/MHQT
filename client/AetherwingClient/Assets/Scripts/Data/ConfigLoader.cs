using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace Aetherwing.Client.Data
{
    // ── 客户端用配置模型（与 server/configs/*.json 同构，仅保留客户端需要的字段）──

    [Serializable]
    public class ClassConfig
    {
        public string id, name, description, appearanceId;
        public List<string> skills;
    }

    [Serializable]
    public class SkillConfig
    {
        public string id, name, classId, skillType, targetType, vfx;
        public int mpCost, cooldown, comboHits, learnLevel;
        public double power;
        public string buffId;
    }

    [Serializable]
    public class ItemConfig
    {
        public string id, name, itemType, description;
        public int maxStack, sellPrice;
    }

    [Serializable]
    public class PetConfig
    {
        public string id, name, description, appearanceId;
        public bool isFlying;
        public List<string> skillPool;
    }

    [Serializable]
    public class MorphConfig
    {
        public string id, name, description, appearanceId;
        public int battleDuration, worldDurationSec;
    }

    [Serializable] public class Vec3Config { public float x, y, z; }

    [Serializable]
    public class SpawnConfig { public string groupId; public float x, y, z; }

    [Serializable]
    public class PortalConfig { public string toMapId, name; public float x, y, z; }

    [Serializable]
    public class MapConfig
    {
        public string id, name, description, sceneName;
        public int minLevel;
        public Vec3Config spawnPoint;
        public List<string> npcs;
        public List<SpawnConfig> monsterSpawns;
        public List<PortalConfig> portals;
    }

    [Serializable]
    public class NpcConfig
    {
        public string id, name, mapId, appearanceId;
        public Vec3Config position;
        public List<string> defaultDialogue;
        public List<string> shopItems;
    }

    [Serializable]
    public class QuestTargetConfig { public string npcId, monsterId, itemId; public int count; }

    [Serializable]
    public class QuestDialogueConfig { public List<string> offer; public List<string> complete; }

    [Serializable]
    public class QuestConfig
    {
        public string id, name, questType, description, mapId, giverNpcId, turnInNpcId, prereqQuestId;
        public int minLevel;
        public QuestTargetConfig target;
        public QuestDialogueConfig dialogue;
    }

    [Serializable]
    public class MonsterConfig
    {
        public string id, name, appearanceId;
        public int level, hp;
    }

    [Serializable]
    public class MonsterGroupConfig { public string id, name, mapId; public List<string> members; }

    [Serializable]
    public class MonstersFileConfig
    {
        public List<MonsterConfig> monsters;
        public List<MonsterGroupConfig> groups;
    }

    /// <summary>启动时从 StreamingAssets/configs 加载配置表（与服务端同一份 JSON）。</summary>
    public static class ConfigLoader
    {
        public static Dictionary<string, ClassConfig> Classes { get; private set; }
        public static Dictionary<string, SkillConfig> Skills { get; private set; }
        public static Dictionary<string, ItemConfig> Items { get; private set; }
        public static Dictionary<string, PetConfig> Pets { get; private set; }
        public static Dictionary<string, MorphConfig> Morphs { get; private set; }
        public static Dictionary<string, MapConfig> Maps { get; private set; }
        public static Dictionary<string, NpcConfig> Npcs { get; private set; }
        public static Dictionary<string, QuestConfig> Quests { get; private set; }
        public static Dictionary<string, MonsterConfig> Monsters { get; private set; }
        public static Dictionary<string, MonsterGroupConfig> MonsterGroups { get; private set; }

        public static bool Loaded { get; private set; }

        public static void LoadAll()
        {
            if (Loaded) return;
            string dir = Path.Combine(Application.streamingAssetsPath, "configs");

            Classes = LoadDict<ClassConfig>(Path.Combine(dir, "classes.json"), c => c.id);
            Skills = LoadDict<SkillConfig>(Path.Combine(dir, "skills.json"), s => s.id);
            Items = LoadDict<ItemConfig>(Path.Combine(dir, "items.json"), i => i.id);
            Pets = LoadDict<PetConfig>(Path.Combine(dir, "pets.json"), p => p.id);
            Morphs = LoadDict<MorphConfig>(Path.Combine(dir, "morphs.json"), m => m.id);
            Maps = LoadDict<MapConfig>(Path.Combine(dir, "maps.json"), m => m.id);
            Npcs = LoadDict<NpcConfig>(Path.Combine(dir, "npcs.json"), n => n.id);
            Quests = LoadDict<QuestConfig>(Path.Combine(dir, "quests.json"), q => q.id);

            var monstersFile = JsonConvert.DeserializeObject<MonstersFileConfig>(
                File.ReadAllText(Path.Combine(dir, "monsters.json")));
            Monsters = new Dictionary<string, MonsterConfig>();
            foreach (var m in monstersFile.monsters) Monsters[m.id] = m;
            MonsterGroups = new Dictionary<string, MonsterGroupConfig>();
            foreach (var g in monstersFile.groups) MonsterGroups[g.id] = g;

            Loaded = true;
            Debug.Log($"[Config] 加载完成: {Skills.Count}技能 {Quests.Count}任务 {Maps.Count}地图");
        }

        private static Dictionary<string, T> LoadDict<T>(string path, Func<T, string> key)
        {
            var list = JsonConvert.DeserializeObject<List<T>>(File.ReadAllText(path));
            var dict = new Dictionary<string, T>();
            foreach (var item in list) dict[key(item)] = item;
            return dict;
        }
    }
}
