using System;
using System.Collections.Generic;
using Godot;
using Newtonsoft.Json;

namespace Aetherwing.Godot.Data
{
    // ── 客户端用配置模型（与 server/configs/*.json 同构，仅保留客户端需要的字段）──

    public class SectConfig
    {
        public string id, name, element, description, homeMapId, emblemAppearanceId;
    }

    public class ClassConfig
    {
        public string id, name, description, appearanceId;
        public string sectId, gender, routeName, roleTag, lore, quote;
        public List<string> skills;
    }

    public class SkillConfig
    {
        public string id, name, classId, skillType, targetType, vfx;
        public int mpCost, cooldown, comboHits, learnLevel;
        public double power;
        public string buffId;
    }

    public class ItemConfig
    {
        public string id, name, itemType, description;
        public int maxStack, sellPrice;
    }

    public class PetConfig
    {
        public string id, name, description, appearanceId;
        public bool isFlying;
        public List<string> skillPool;
    }

    public class MorphConfig
    {
        public string id, name, description, appearanceId;
        public int battleDuration, worldDurationSec;
    }

    public class Vec3Config { public float x, y, z; }

    public class SpawnConfig { public string groupId; public float x, y, z; }

    public class PortalConfig { public string toMapId, name; public float x, y, z; }

    public class MapEncounterConfig
    {
        public bool enabled;
        public List<string> monsters;
        public int levelMin, levelMax;
        public double chanceMult;
    }

    public class MapConfig
    {
        public string id, name, description, sceneName;
        public int minLevel;
        /// <summary>field | city | sect（缺省按 field，但不开暗雷）。</summary>
        public string mapType;
        /// <summary>生态主题：forest | village | city | snow | cave | desert…（驱动地面/背景/装饰模板）。</summary>
        public string biome;
        public MapEncounterConfig encounter;
        public Vec3Config spawnPoint;
        public List<string> npcs;
        public List<SpawnConfig> monsterSpawns;
        public List<PortalConfig> portals;
    }

    // ── encounters.json（客户端只用暗雷步距/免战窗，判定全在服务端）──

    public class EncounterGlobalConfig
    {
        public double checkIntervalMeters = 8;
        public double postBattleCooldownSec = 8;
    }

    public class EncountersFileConfig
    {
        public EncounterGlobalConfig encounter;
    }

    // ── decor_templates.json（生态装饰模板：确定性散布）──

    public class DecorScatterConfig
    {
        /// <summary>候选模型（tsm 相对名），每个点位随机挑一个。</summary>
        public List<string> models;
        public int count;
        public float sizeMin, sizeMax;
        /// <summary>散布范围（以地图中心为原点）。</summary>
        public float xMin, xMax, zMin, zMax;
        /// <summary>摆放模式："random"(默认/留空)、"hero"(钉在焦点附近)、"mirror"(沿x=0对称成对摆放)。</summary>
        public string mode;
        /// <summary>hero 模式：焦点坐标。</summary>
        public float heroX, heroZ;
        /// <summary>mirror 模式：每对在 z = mirrorZ + i*mirrorSpacing，左右分别落在 (-mirrorX,z)/(+mirrorX,z)。</summary>
        public float mirrorX, mirrorZ, mirrorSpacing;
    }

    public class DecorTemplateConfig
    {
        public string biome;
        public List<DecorScatterConfig> scatter;
    }

    public class NpcConfig
    {
        public string id, name, mapId, appearanceId;
        public Vec3Config position;
        public List<string> defaultDialogue;
        public List<string> shopItems;
    }

    public class QuestTargetConfig { public string npcId, monsterId, itemId; public int count; }

    public class QuestDialogueConfig { public List<string> offer; public List<string> complete; }

    public class QuestConfig
    {
        public string id, name, questType, description, mapId, giverNpcId, turnInNpcId, prereqQuestId;
        public int minLevel;
        public QuestTargetConfig target;
        public QuestDialogueConfig dialogue;
    }

    public class MonsterConfig
    {
        public string id, name, appearanceId;
        public int level, hp;
    }

    public class MonsterGroupConfig { public string id, name, mapId; public List<string> members; }

    public class MonstersFileConfig
    {
        public List<MonsterConfig> monsters;
        public List<MonsterGroupConfig> groups;
    }

    /// <summary>
    /// 启动时从 res://configs 加载配置表（与服务端同一份 JSON）。
    /// 从 Unity 版重写：Application.streamingAssetsPath + System.IO.File → Godot.FileAccess
    /// （res:// 在编辑器与导出后的 pck 中均可读）。
    /// </summary>
    public static class ConfigLoader
    {
        public static Dictionary<string, SectConfig> Sects { get; private set; }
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
        /// <summary>暗雷全局参数（步距/免战窗）。</summary>
        public static EncounterGlobalConfig Encounter { get; private set; } = new EncounterGlobalConfig();
        /// <summary>biome → 装饰散布模板。</summary>
        public static Dictionary<string, DecorTemplateConfig> DecorTemplates { get; private set; }
            = new Dictionary<string, DecorTemplateConfig>();

        public static bool Loaded { get; private set; }

        private const string Dir = "res://configs/";

        public static void LoadAll()
        {
            if (Loaded) return;

            Sects = LoadDict<SectConfig>("sects.json", s => s.id);
            Classes = LoadDict<ClassConfig>("classes.json", c => c.id);
            Skills = LoadDict<SkillConfig>("skills.json", s => s.id);
            Items = LoadDict<ItemConfig>("items.json", i => i.id);
            Pets = LoadDict<PetConfig>("pets.json", p => p.id);
            Morphs = LoadDict<MorphConfig>("morphs.json", m => m.id);
            Maps = LoadDict<MapConfig>("maps.json", m => m.id);
            Npcs = LoadDict<NpcConfig>("npcs.json", n => n.id);
            Quests = LoadDict<QuestConfig>("quests.json", q => q.id);

            var monstersFile = JsonConvert.DeserializeObject<MonstersFileConfig>(ReadText("monsters.json"));
            Monsters = new Dictionary<string, MonsterConfig>();
            foreach (var m in monstersFile.monsters) Monsters[m.id] = m;
            MonsterGroups = new Dictionary<string, MonsterGroupConfig>();
            foreach (var g in monstersFile.groups) MonsterGroups[g.id] = g;

            var encFile = JsonConvert.DeserializeObject<EncountersFileConfig>(ReadText("encounters.json"));
            if (encFile?.encounter != null) Encounter = encFile.encounter;

            DecorTemplates = new Dictionary<string, DecorTemplateConfig>();
            if (FileAccess.FileExists(Dir + "decor_templates.json"))
                foreach (var t in JsonConvert.DeserializeObject<List<DecorTemplateConfig>>(ReadText("decor_templates.json")))
                    DecorTemplates[t.biome] = t;

            Loaded = true;
            GD.Print($"[Config] 加载完成: {Skills.Count}技能 {Quests.Count}任务 {Maps.Count}地图");
        }

        private static string ReadText(string fileName)
        {
            string path = Dir + fileName;
            using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
            if (f == null)
                throw new Exception($"[Config] 无法打开 {path}: {FileAccess.GetOpenError()}");
            return f.GetAsText();
        }

        private static Dictionary<string, T> LoadDict<T>(string fileName, Func<T, string> key)
        {
            var list = JsonConvert.DeserializeObject<List<T>>(ReadText(fileName));
            var dict = new Dictionary<string, T>();
            foreach (var item in list) dict[key(item)] = item;
            return dict;
        }
    }
}
