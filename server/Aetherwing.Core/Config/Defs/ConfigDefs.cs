namespace Aetherwing.Core.Config.Defs;

/// <summary>六大门派（逆命重构新增）。角色五行由所属门派推导。</summary>
public class SectDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>metal | wood | water | fire | earth | none</summary>
    public string Element { get; set; } = "none";
    public string Description { get; set; } = "";
    /// <summary>门派驻地地图（空=未开放，阶段2 落地）。</summary>
    public string HomeMapId { get; set; } = "";
    /// <summary>门派徽记外观（阶段3 出图）。</summary>
    public string EmblemAppearanceId { get; set; } = "";
}

/// <summary>逆命重构后 classes.json 演进为"角色表"：一条=一个可选角色（保留 ClassDef 类名与文件名兼容旧引用）。</summary>
public class ClassDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    /// <summary>所属门派（引用 sects.json，空=旧数据兼容）。</summary>
    public string SectId { get; set; } = "";
    /// <summary>m | f（每门派恰好一男一女，Validate 兜底）。</summary>
    public string Gender { get; set; } = "";
    /// <summary>命途名（发展路线，如"重剑·断岳"）。</summary>
    public string RouteName { get; set; } = "";
    /// <summary>定位 tag：输出|治疗|控制|坦克|辅助|召唤。</summary>
    public string RoleTag { get; set; } = "";
    /// <summary>一句话人设（宿命→逆命结构）。</summary>
    public string Lore { get; set; } = "";
    /// <summary>选角台词。</summary>
    public string Quote { get; set; } = "";
    public int BaseHp { get; set; }
    public int BaseMp { get; set; }
    public int BaseAttack { get; set; }
    public int BaseDefense { get; set; }
    public int BaseSpeed { get; set; }
    public double CritRate { get; set; }
    public double CritDamage { get; set; }
    public double HpPerLevel { get; set; }
    public double MpPerLevel { get; set; }
    public double AtkPerLevel { get; set; }
    public double DefPerLevel { get; set; }
    public double SpdPerLevel { get; set; }
    public List<string> Skills { get; set; } = new();
    public string AppearanceId { get; set; } = "";
}

public class SkillDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string ClassId { get; set; } = "";
    /// <summary>attack | heal | buff | debuff | summon</summary>
    public string SkillType { get; set; } = "";
    /// <summary>enemy_single | enemy_all | ally_single | ally_all | ally_pets | self</summary>
    public string TargetType { get; set; } = "";
    public int MpCost { get; set; }
    public int Cooldown { get; set; }
    public double Power { get; set; }
    public int ComboHits { get; set; } = 1;
    public int LearnLevel { get; set; } = 1;
    public string? BuffId { get; set; }
    public double CritBonus { get; set; }
    public int Cleanse { get; set; }
    public string? SummonId { get; set; }
    public string Vfx { get; set; } = "";
}

public class BuffDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>attack | defense | speed | critRate | none</summary>
    public string Stat { get; set; } = "none";
    /// <summary>percent | flat</summary>
    public string ModType { get; set; } = "flat";
    public double Value { get; set; }
    public int DurationTurns { get; set; }
    public double TickDamagePower { get; set; }
    public bool BlocksAction { get; set; }
    public int MaxStacks { get; set; } = 1;
    public bool IsDebuff { get; set; }
    public string Vfx { get; set; } = "";
}

public class MonsterDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>基准等级（数值锚点，暗雷 roll 出的等级按 GameFormulas 缩放）。</summary>
    public int Level { get; set; }
    /// <summary>五行属性（必填，Validate 强校验）：metal|wood|water|fire|earth|none。</summary>
    public string Element { get; set; } = "";
    /// <summary>怪物宝宝 → 宠物映射（null=该怪不出宝宝）。</summary>
    public string? BabyPetId { get; set; }
    /// <summary>单怪掉落（暗雷动态队伍逐怪 roll；明雷/秘境仍走 GroupDef.Drops）。</summary>
    public List<DropDef> Drops { get; set; } = new();
    public int Hp { get; set; }
    public int Mp { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int Speed { get; set; }
    public double CritRate { get; set; }
    public double CritDamage { get; set; }
    public List<string> Skills { get; set; } = new();
    public int ExpReward { get; set; }
    public int GoldReward { get; set; }
    public string AppearanceId { get; set; } = "";
}

public class SummonDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Hp { get; set; }
    public int Mp { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int Speed { get; set; }
    public double CritRate { get; set; }
    public double CritDamage { get; set; }
    public List<string> Skills { get; set; } = new();
    public string AppearanceId { get; set; } = "";
}

public class DropDef
{
    public string ItemId { get; set; } = "";
    public double Chance { get; set; }
    public int Min { get; set; } = 1;
    public int Max { get; set; } = 1;
}

public class MonsterGroupDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string MapId { get; set; } = "";
    public List<string> Members { get; set; } = new();
    public List<DropDef> Drops { get; set; } = new();
}

public class MonstersFile
{
    public List<MonsterDef> Monsters { get; set; } = new();
    public List<SummonDef> Summons { get; set; } = new();
    public List<MonsterGroupDef> Groups { get; set; } = new();
}

public class PetDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    /// <summary>五行属性，默认 none。</summary>
    public string Element { get; set; } = "none";
    public int BaseHp { get; set; }
    public int BaseMp { get; set; }
    public int BaseAttack { get; set; }
    public int BaseDefense { get; set; }
    public int BaseSpeed { get; set; }
    public bool IsFlying { get; set; }
    public List<string> SkillPool { get; set; } = new();
    public List<string> CaptureMaps { get; set; } = new();
    public string AppearanceId { get; set; } = "";
    /// <summary>进化目标宠物ID（引用另一条 PetDef；null=无进化/已是终形态）。</summary>
    public string? EvolvesToId { get; set; }
    /// <summary>达到此等级可进化（EvolvesToId 非空时生效）。</summary>
    public int EvolveLevel { get; set; }
}

public class MorphStatModifiers
{
    public double AttackPct { get; set; }
    public double SpeedPct { get; set; }
    public double DefensePct { get; set; }
    public double HpPct { get; set; }
}

public class MorphDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string AppearanceId { get; set; } = "";
    public MorphStatModifiers StatModifiers { get; set; } = new();
    /// <summary>add | replace</summary>
    public string SkillMode { get; set; } = "add";
    public List<string> GrantedSkills { get; set; } = new();
    public int BattleDuration { get; set; }
    public int WorldDurationSec { get; set; }
    /// <summary>item | skill</summary>
    public string Source { get; set; } = "item";
}

public class FashionStatBonus
{
    public double AttackPct { get; set; }
    public double DefensePct { get; set; }
    public double HpPct { get; set; }
    public double SpeedPct { get; set; }
}

public class FashionDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    /// <summary>品质 1-3，影响面板展示。</summary>
    public int Quality { get; set; } = 1;
    /// <summary>穿戴后覆盖角色基础外观（变身优先级更高）。</summary>
    public string AppearanceId { get; set; } = "";
    public FashionStatBonus Bonus { get; set; } = new();
}

public class ItemDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>consumable | morph_card | capture | pet_food | quest | material | fashion</summary>
    public string ItemType { get; set; } = "";
    public ItemEffect Effect { get; set; } = new();
    public int MaxStack { get; set; } = 99;
    public int SellPrice { get; set; }
    public string Description { get; set; } = "";
}

public class ItemEffect
{
    public int Heal { get; set; }
    public int Mana { get; set; }
    public string? MorphId { get; set; }
    public bool CaptureRandomPet { get; set; }
    public int PetExp { get; set; }
    public int Loyalty { get; set; }
    public double GrowthRate { get; set; }
    public string? TeleportMapId { get; set; }
    public string? FashionId { get; set; }
}

public class Vec3
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
}

public class MonsterSpawnDef
{
    public string GroupId { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
}

public class PortalDef
{
    public string ToMapId { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public double Z { get; set; }
    public string Name { get; set; } = "";
}

/// <summary>地图暗雷区配置（仅 mapType=field 可启用）。</summary>
public class MapEncounterDef
{
    public bool Enabled { get; set; } = true;
    /// <summary>本图暗雷怪物池（2-3 种，覆盖本图五行主题）。</summary>
    public List<string> Monsters { get; set; } = new();
    /// <summary>等级带下限（含）。</summary>
    public int LevelMin { get; set; } = 1;
    /// <summary>等级带上限（含）。</summary>
    public int LevelMax { get; set; } = 1;
    /// <summary>遇敌概率倍率（默认 1.0，调"手感"用）。</summary>
    public double ChanceMult { get; set; } = 1.0;
}

public class MapDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int MinLevel { get; set; }
    public string SceneName { get; set; } = "";
    /// <summary>field(野外,可暗雷) | city(主城) | sect(门派)。旧数据缺省按 field 处理但不开暗雷。</summary>
    public string MapType { get; set; } = "field";
    /// <summary>生态主题（forest|village|city|snow|cave|desert...），驱动地面/背景/装饰模板。</summary>
    public string Biome { get; set; } = "";
    /// <summary>暗雷遇敌配置（null=本图无暗雷）。</summary>
    public MapEncounterDef? Encounter { get; set; }
    public Vec3 SpawnPoint { get; set; } = new();
    public List<string> Npcs { get; set; } = new();
    public List<MonsterSpawnDef> MonsterSpawns { get; set; } = new();
    public List<PortalDef> Portals { get; set; } = new();
}

public class NpcDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string MapId { get; set; } = "";
    public Vec3 Position { get; set; } = new();
    public string AppearanceId { get; set; } = "";
    public List<string> DefaultDialogue { get; set; } = new();
    public List<string> ShopItems { get; set; } = new();
}

public class QuestTargetDef
{
    public string? NpcId { get; set; }
    public string? MonsterId { get; set; }
    public string? ItemId { get; set; }
    public int Count { get; set; } = 1;
}

public class QuestRewardItem
{
    public string Id { get; set; } = "";
    public int N { get; set; } = 1;
}

public class QuestRewardDef
{
    public long Exp { get; set; }
    public long Gold { get; set; }
    public List<QuestRewardItem> Items { get; set; } = new();
    public List<string> Pets { get; set; } = new();
}

public class QuestDialogueDef
{
    public List<string> Offer { get; set; } = new();
    public List<string> Complete { get; set; } = new();
}

// ───────────────────────── 暗雷/三型/宝宝/奇遇（encounters.json）─────────────────────────

/// <summary>队伍规模 → 敌方数量区间。</summary>
public class EncounterTeamSizeDef
{
    public int PartySize { get; set; } = 1;
    public int Min { get; set; } = 1;
    public int Max { get; set; } = 3;
}

/// <summary>暗雷全局参数（全部可调，不写死代码）。</summary>
public class EncounterGlobalDef
{
    /// <summary>客户端每走多少米上报一次判定。</summary>
    public double CheckIntervalMeters { get; set; } = 8;
    /// <summary>基础触发概率。</summary>
    public double BaseChance { get; set; } = 0.25;
    /// <summary>伪随机保底：每 miss 一次概率递增量。</summary>
    public double ChanceIncrementPerMiss { get; set; } = 0.12;
    public double MaxChance { get; set; } = 1.0;
    /// <summary>战斗结束后免战窗口（秒），客户端与服务端各自执行。</summary>
    public double PostBattleCooldownSec { get; set; } = 8;
    /// <summary>服务端节流：两次判定最小间隔（秒），小于则直接不触发。</summary>
    public double MinCheckIntervalSec { get; set; } = 1;
    public List<EncounterTeamSizeDef> TeamSize { get; set; } = new();
}

public class RankStatMultDef
{
    public double Hp { get; set; } = 1.0;
    public double Atk { get; set; } = 1.0;
    public double Def { get; set; } = 1.0;
    public double Spd { get; set; } = 1.0;
}

public class RankRewardMultDef
{
    public double Exp { get; set; } = 1.0;
    public double Gold { get; set; } = 1.0;
    public double Drop { get; set; } = 1.0;
}

/// <summary>三型倍率表（normal/elite/variant，权重 roll）。</summary>
public class RankDef
{
    /// <summary>normal | elite | variant</summary>
    public string Rank { get; set; } = "normal";
    public int Weight { get; set; } = 1;
    public RankStatMultDef StatMult { get; set; } = new();
    public RankRewardMultDef RewardMult { get; set; } = new();
    /// <summary>名字前缀（如"精英·"），普通为空。</summary>
    public string NamePrefix { get; set; } = "";
}

/// <summary>怪物宝宝参数。</summary>
public class BabyRuleDef
{
    /// <summary>每场暗雷出宝宝的概率。</summary>
    public double Chance { get; set; } = 0.02;
    /// <summary>宝宝数值倍率。</summary>
    public double StatMult { get; set; } = 0.3;
    public int MaxPerBattle { get; set; } = 1;
    /// <summary>宝宝奖励倍率。</summary>
    public double RewardMult { get; set; } = 0.5;
}

/// <summary>奇遇条目（battle=奇遇怪，quest=奇遇任务直发）。</summary>
public class AdventureDef
{
    public string Id { get; set; } = "";
    public int Weight { get; set; } = 1;
    /// <summary>battle | quest</summary>
    public string Type { get; set; } = "battle";
    public List<string> Monsters { get; set; } = new();
    public string? QuestId { get; set; }
    public double RewardMult { get; set; } = 1.0;
    /// <summary>限定地图（空=全野外图）。</summary>
    public List<string> Maps { get; set; } = new();
}

/// <summary>encounters.json 根对象。</summary>
public class EncountersFile
{
    public EncounterGlobalDef Encounter { get; set; } = new();
    public List<RankDef> Ranks { get; set; } = new();
    public BabyRuleDef Baby { get; set; } = new();
    /// <summary>明雷（静态怪物组）也参与三型 roll（不出宝宝；秘境不受影响）。</summary>
    public bool FieldRankRoll { get; set; }
    /// <summary>触发暗雷后先 roll 奇遇的概率。</summary>
    public double AdventureChance { get; set; } = 0.03;
    public List<AdventureDef> Adventures { get; set; } = new();
}

public class DungeonStageDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public List<string> Enemies { get; set; } = new();
    /// <summary>回合数 ≤ 此值时额外+1星。</summary>
    public int StarTurnLimit { get; set; } = 8;
    /// <summary>每日挑战+扫荡合计次数上限。</summary>
    public int DailyLimit { get; set; } = 5;
    public bool IsBoss { get; set; }
    public QuestRewardDef FirstClearReward { get; set; } = new();
    public QuestRewardDef RepeatReward { get; set; } = new();
}

public class DungeonChapterDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int MinLevel { get; set; } = 1;
    public List<DungeonStageDef> Stages { get; set; } = new();
}

public class QuestDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>talk | kill | collect</summary>
    public string QuestType { get; set; } = "";
    /// <summary>任务来源：null=NPC 可接；"adventure"=奇遇系统直发（无 giver NPC，不进可接列表）。</summary>
    public string? Trigger { get; set; }
    public string Description { get; set; } = "";
    public string MapId { get; set; } = "";
    public string GiverNpcId { get; set; } = "";
    public string TurnInNpcId { get; set; } = "";
    public QuestTargetDef Target { get; set; } = new();
    public QuestRewardDef Reward { get; set; } = new();
    public string? PrereqQuestId { get; set; }
    public int MinLevel { get; set; } = 1;
    public QuestDialogueDef Dialogue { get; set; } = new();
}
