using System.Text.Json;
using Aetherwing.Core.Config.Defs;

namespace Aetherwing.Core.Config;

/// <summary>
/// 启动时加载 configs/*.json 到内存的只读静态数据库。
/// </summary>
public class ConfigDatabase
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public IReadOnlyDictionary<string, SectDef> Sects { get; private set; } = new Dictionary<string, SectDef>();
    public IReadOnlyDictionary<string, ClassDef> Classes { get; private set; } = new Dictionary<string, ClassDef>();
    public IReadOnlyDictionary<string, SkillDef> Skills { get; private set; } = new Dictionary<string, SkillDef>();
    public IReadOnlyDictionary<string, BuffDef> Buffs { get; private set; } = new Dictionary<string, BuffDef>();
    public IReadOnlyDictionary<string, MonsterDef> Monsters { get; private set; } = new Dictionary<string, MonsterDef>();
    public IReadOnlyDictionary<string, SummonDef> Summons { get; private set; } = new Dictionary<string, SummonDef>();
    public IReadOnlyDictionary<string, MonsterGroupDef> MonsterGroups { get; private set; } = new Dictionary<string, MonsterGroupDef>();
    public IReadOnlyDictionary<string, PetDef> Pets { get; private set; } = new Dictionary<string, PetDef>();
    public IReadOnlyDictionary<string, MorphDef> Morphs { get; private set; } = new Dictionary<string, MorphDef>();
    public IReadOnlyDictionary<string, ItemDef> Items { get; private set; } = new Dictionary<string, ItemDef>();
    public IReadOnlyDictionary<string, MapDef> Maps { get; private set; } = new Dictionary<string, MapDef>();
    public IReadOnlyDictionary<string, NpcDef> Npcs { get; private set; } = new Dictionary<string, NpcDef>();
    public IReadOnlyDictionary<string, QuestDef> Quests { get; private set; } = new Dictionary<string, QuestDef>();
    public IReadOnlyDictionary<string, FashionDef> Fashions { get; private set; } = new Dictionary<string, FashionDef>();
    /// <summary>秘境章节（保持配置文件内顺序，解锁按线性推进）。</summary>
    public IReadOnlyList<DungeonChapterDef> DungeonChapters { get; private set; } = new List<DungeonChapterDef>();
    /// <summary>秘境关卡平铺索引：stageId → 关卡。</summary>
    public IReadOnlyDictionary<string, DungeonStageDef> DungeonStages { get; private set; } = new Dictionary<string, DungeonStageDef>();
    /// <summary>暗雷/三型/宝宝/奇遇全局配置。</summary>
    public EncountersFile Encounters { get; private set; } = new();

    public static ConfigDatabase LoadFromDirectory(string dir)
    {
        var db = new ConfigDatabase
        {
            Sects = LoadList<SectDef>(Path.Combine(dir, "sects.json")).ToDictionary(x => x.Id),
            Classes = LoadList<ClassDef>(Path.Combine(dir, "classes.json")).ToDictionary(x => x.Id),
            Skills = LoadList<SkillDef>(Path.Combine(dir, "skills.json")).ToDictionary(x => x.Id),
            Buffs = LoadList<BuffDef>(Path.Combine(dir, "buffs.json")).ToDictionary(x => x.Id),
            Pets = LoadList<PetDef>(Path.Combine(dir, "pets.json")).ToDictionary(x => x.Id),
            Morphs = LoadList<MorphDef>(Path.Combine(dir, "morphs.json")).ToDictionary(x => x.Id),
            Items = LoadList<ItemDef>(Path.Combine(dir, "items.json")).ToDictionary(x => x.Id),
            Maps = LoadList<MapDef>(Path.Combine(dir, "maps.json")).ToDictionary(x => x.Id),
            Npcs = LoadList<NpcDef>(Path.Combine(dir, "npcs.json")).ToDictionary(x => x.Id),
            Quests = LoadList<QuestDef>(Path.Combine(dir, "quests.json")).ToDictionary(x => x.Id),
            Fashions = LoadList<FashionDef>(Path.Combine(dir, "fashions.json")).ToDictionary(x => x.Id)
        };

        var monstersFile = LoadObject<MonstersFile>(Path.Combine(dir, "monsters.json"));
        db.Monsters = monstersFile.Monsters.ToDictionary(x => x.Id);
        db.Summons = monstersFile.Summons.ToDictionary(x => x.Id);
        db.MonsterGroups = monstersFile.Groups.ToDictionary(x => x.Id);

        db.DungeonChapters = LoadList<DungeonChapterDef>(Path.Combine(dir, "dungeons.json"));
        db.DungeonStages = db.DungeonChapters.SelectMany(c => c.Stages).ToDictionary(s => s.Id);

        db.Encounters = LoadObject<EncountersFile>(Path.Combine(dir, "encounters.json"));

        db.Validate();
        return db;
    }

    private static List<T> LoadList<T>(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<List<T>>(json, JsonOpts)
               ?? throw new InvalidDataException($"配置文件解析为空: {path}");
    }

    private static T LoadObject<T>(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<T>(json, JsonOpts)
               ?? throw new InvalidDataException($"配置文件解析为空: {path}");
    }

    /// <summary>引用完整性校验，配置错误在启动时立刻暴露。</summary>
    public void Validate()
    {
        var errors = new List<string>();

        foreach (var sect in Sects.Values)
        {
            if (!Battle.ElementSystem.ValidNames.Contains(sect.Element))
                errors.Add($"门派 {sect.Id} 的五行属性非法: {sect.Element}");
            if (sect.HomeMapId != "" && !Maps.ContainsKey(sect.HomeMapId))
                errors.Add($"门派 {sect.Id} 的驻地地图不存在 {sect.HomeMapId}");
        }

        foreach (var c in Classes.Values)
        {
            foreach (var s in c.Skills)
                if (!Skills.ContainsKey(s)) errors.Add($"角色 {c.Id} 引用了不存在的技能 {s}");
            if (c.SectId != "" && !Sects.ContainsKey(c.SectId))
                errors.Add($"角色 {c.Id} 引用了不存在的门派 {c.SectId}");
            if (c.SectId != "" && c.Gender is not ("m" or "f"))
                errors.Add($"角色 {c.Id} 的性别非法（必须 m/f）: {c.Gender}");
        }

        // 角色生成规范机器兜底：每门派恰好一男一女
        foreach (var sect in Sects.Values)
        {
            var members = Classes.Values.Where(c => c.SectId == sect.Id).ToList();
            if (members.Count(c => c.Gender == "m") != 1 || members.Count(c => c.Gender == "f") != 1)
                errors.Add($"门派 {sect.Id} 必须恰好一男一女角色（当前 {members.Count} 个: {string.Join(",", members.Select(m => m.Id))}）");
        }

        foreach (var s in Skills.Values)
        {
            if (s.BuffId != null && !Buffs.ContainsKey(s.BuffId)) errors.Add($"技能 {s.Id} 引用了不存在的Buff {s.BuffId}");
            if (s.SummonId != null && !Summons.ContainsKey(s.SummonId)) errors.Add($"技能 {s.Id} 引用了不存在的召唤物 {s.SummonId}");
        }

        foreach (var m in Monsters.Values)
        {
            foreach (var s in m.Skills)
                if (!Skills.ContainsKey(s)) errors.Add($"怪物 {m.Id} 引用了不存在的技能 {s}");
            if (!Battle.ElementSystem.ValidNames.Contains(m.Element))
                errors.Add($"怪物 {m.Id} 的五行属性缺失或非法: '{m.Element}'（必填 metal|wood|water|fire|earth|none）");
            if (m.BabyPetId != null && !Pets.ContainsKey(m.BabyPetId))
                errors.Add($"怪物 {m.Id} 的宝宝宠物映射不存在 {m.BabyPetId}");
            foreach (var d in m.Drops)
                if (!Items.ContainsKey(d.ItemId)) errors.Add($"怪物 {m.Id} 掉落引用了不存在的道具 {d.ItemId}");
        }

        foreach (var g in MonsterGroups.Values)
        {
            foreach (var m in g.Members)
                if (!Monsters.ContainsKey(m)) errors.Add($"怪物组 {g.Id} 引用了不存在的怪物 {m}");
            foreach (var d in g.Drops)
                if (!Items.ContainsKey(d.ItemId)) errors.Add($"怪物组 {g.Id} 掉落引用了不存在的道具 {d.ItemId}");
            if (!Maps.ContainsKey(g.MapId)) errors.Add($"怪物组 {g.Id} 引用了不存在的地图 {g.MapId}");
        }

        foreach (var p in Pets.Values)
        {
            foreach (var s in p.SkillPool)
                if (!Skills.ContainsKey(s)) errors.Add($"宠物 {p.Id} 技能池引用了不存在的技能 {s}");
            if (!Battle.ElementSystem.ValidNames.Contains(p.Element))
                errors.Add($"宠物 {p.Id} 的五行属性非法: {p.Element}");
            if (p.EvolvesToId != null && !Pets.ContainsKey(p.EvolvesToId))
                errors.Add($"宠物 {p.Id} 进化目标引用了不存在的宠物 {p.EvolvesToId}");
        }

        foreach (var m in Morphs.Values)
            foreach (var s in m.GrantedSkills)
                if (!Skills.ContainsKey(s)) errors.Add($"变身 {m.Id} 引用了不存在的技能 {s}");

        foreach (var i in Items.Values)
        {
            if (i.Effect.MorphId != null && !Morphs.ContainsKey(i.Effect.MorphId))
                errors.Add($"道具 {i.Id} 引用了不存在的变身 {i.Effect.MorphId}");
            if (i.Effect.FashionId != null && !Fashions.ContainsKey(i.Effect.FashionId))
                errors.Add($"道具 {i.Id} 引用了不存在的时装 {i.Effect.FashionId}");
            if (i.ItemType == "fashion" && i.Effect.FashionId == null)
                errors.Add($"时装道具 {i.Id} 缺少 effect.fashionId");
        }

        foreach (var f in Fashions.Values)
            if (string.IsNullOrEmpty(f.AppearanceId))
                errors.Add($"时装 {f.Id} 缺少 appearanceId");

        foreach (var map in Maps.Values)
        {
            foreach (var n in map.Npcs)
                if (!Npcs.ContainsKey(n)) errors.Add($"地图 {map.Id} 引用了不存在的NPC {n}");
            foreach (var sp in map.MonsterSpawns)
                if (!MonsterGroups.ContainsKey(sp.GroupId)) errors.Add($"地图 {map.Id} 引用了不存在的怪物组 {sp.GroupId}");
            foreach (var portal in map.Portals)
                if (!Maps.ContainsKey(portal.ToMapId)) errors.Add($"地图 {map.Id} 传送门指向不存在的地图 {portal.ToMapId}");

            if (map.MapType is not ("field" or "city" or "sect"))
                errors.Add($"地图 {map.Id} 的 mapType 非法: {map.MapType}（field|city|sect）");
            if (map.Encounter != null)
            {
                if (map.MapType != "field")
                    errors.Add($"地图 {map.Id} 不是野外图（{map.MapType}），不能配置暗雷");
                if (map.Encounter.Monsters.Count is < 1 or > 3)
                    errors.Add($"地图 {map.Id} 暗雷怪物池应为 1-3 种（当前 {map.Encounter.Monsters.Count}）");
                foreach (var m in map.Encounter.Monsters)
                    if (!Monsters.ContainsKey(m)) errors.Add($"地图 {map.Id} 暗雷怪物池引用了不存在的怪物 {m}");
                if (map.Encounter.LevelMin > map.Encounter.LevelMax || map.Encounter.LevelMin < 1)
                    errors.Add($"地图 {map.Id} 暗雷等级带非法 [{map.Encounter.LevelMin},{map.Encounter.LevelMax}]");
            }
        }

        foreach (var q in Quests.Values)
        {
            bool isAdventure = q.Trigger == "adventure";
            // 奇遇任务系统直发，无 giver NPC；提交 NPC 可留空（自动结算）
            if (!isAdventure && !Npcs.ContainsKey(q.GiverNpcId)) errors.Add($"任务 {q.Id} 的接取NPC不存在 {q.GiverNpcId}");
            if (!isAdventure && !Npcs.ContainsKey(q.TurnInNpcId)) errors.Add($"任务 {q.Id} 的提交NPC不存在 {q.TurnInNpcId}");
            if (isAdventure && q.TurnInNpcId != "" && !Npcs.ContainsKey(q.TurnInNpcId))
                errors.Add($"奇遇任务 {q.Id} 的提交NPC不存在 {q.TurnInNpcId}");
            if (q.Trigger != null && q.Trigger != "adventure")
                errors.Add($"任务 {q.Id} 的 trigger 非法: {q.Trigger}");
            if (q.PrereqQuestId != null && !Quests.ContainsKey(q.PrereqQuestId)) errors.Add($"任务 {q.Id} 的前置任务不存在 {q.PrereqQuestId}");
            if (q.QuestType == "kill" && (q.Target.MonsterId == null || !Monsters.ContainsKey(q.Target.MonsterId))) errors.Add($"任务 {q.Id} 的击杀目标无效");
            if (q.QuestType == "collect" && (q.Target.ItemId == null || !Items.ContainsKey(q.Target.ItemId))) errors.Add($"任务 {q.Id} 的收集目标无效");
            if (q.QuestType == "talk" && (q.Target.NpcId == null || !Npcs.ContainsKey(q.Target.NpcId))) errors.Add($"任务 {q.Id} 的对话目标无效");
            foreach (var it in q.Reward.Items)
                if (!Items.ContainsKey(it.Id)) errors.Add($"任务 {q.Id} 奖励引用了不存在的道具 {it.Id}");
            foreach (var p in q.Reward.Pets)
                if (!Pets.ContainsKey(p)) errors.Add($"任务 {q.Id} 奖励引用了不存在的宠物 {p}");
        }

        foreach (var ch in DungeonChapters)
        {
            if (ch.Stages.Count == 0) errors.Add($"秘境章节 {ch.Id} 没有关卡");
            foreach (var st in ch.Stages)
            {
                if (st.Enemies.Count == 0) errors.Add($"秘境关卡 {st.Id} 没有敌人");
                foreach (var m in st.Enemies)
                    if (!Monsters.ContainsKey(m)) errors.Add($"秘境关卡 {st.Id} 引用了不存在的怪物 {m}");
                foreach (var it in st.FirstClearReward.Items.Concat(st.RepeatReward.Items))
                    if (!Items.ContainsKey(it.Id)) errors.Add($"秘境关卡 {st.Id} 奖励引用了不存在的道具 {it.Id}");
            }
        }

        // 暗雷全局配置
        {
            var e = Encounters;
            var rankNames = e.Ranks.Select(r => r.Rank).OrderBy(x => x).ToList();
            if (!rankNames.SequenceEqual(new[] { "elite", "normal", "variant" }))
                errors.Add($"encounters.ranks 必须恰好包含 normal/elite/variant 三型（当前: {string.Join(",", rankNames)}）");
            foreach (var r in e.Ranks)
                if (r.Weight <= 0) errors.Add($"encounters.ranks[{r.Rank}] 权重必须为正");
            if (e.Encounter.TeamSize.Count == 0)
                errors.Add("encounters.encounter.teamSize 不能为空");
            foreach (var t in e.Encounter.TeamSize)
                if (t.Min < 1 || t.Min > t.Max || t.Max > 5)
                    errors.Add($"encounters.teamSize[partySize={t.PartySize}] 区间非法 [{t.Min},{t.Max}]（1≤min≤max≤5）");
            if (e.Baby.Chance is < 0 or > 1 || e.AdventureChance is < 0 or > 1)
                errors.Add("encounters 的 baby.chance / adventureChance 必须在 [0,1]");
            foreach (var a in e.Adventures)
            {
                if (a.Type is not ("battle" or "quest"))
                    errors.Add($"奇遇 {a.Id} 的 type 非法: {a.Type}");
                if (a.Type == "battle" && (a.Monsters.Count == 0 || a.Monsters.Any(m => !Monsters.ContainsKey(m))))
                    errors.Add($"奇遇 {a.Id} 的怪物列表为空或引用不存在的怪物");
                if (a.Type == "quest")
                {
                    if (a.QuestId == null || !Quests.TryGetValue(a.QuestId, out var aq))
                        errors.Add($"奇遇 {a.Id} 引用了不存在的任务 {a.QuestId}");
                    else if (aq.Trigger != "adventure")
                        errors.Add($"奇遇 {a.Id} 引用的任务 {a.QuestId} 必须 trigger=adventure");
                }
                foreach (var m in a.Maps)
                    if (!Maps.ContainsKey(m)) errors.Add($"奇遇 {a.Id} 限定了不存在的地图 {m}");
            }
        }

        if (errors.Count > 0)
            throw new InvalidDataException("配置表校验失败:\n" + string.Join("\n", errors));
    }
}
