# 《星羽幻穹》(Aetherwing) — 技术方案与项目结构

> 原创 2.5D/3D 回合制 MMORPG 原型。所有名称、剧情、角色、美术均为原创，不使用任何已有游戏资产。
> 版本: v0.1 设计稿 | 日期: 2026-06-12

---

## A. 游戏定位

- **类型**: 2.5D 回合制 MMORPG（Demo 阶段为单服小世界）
- **核心卖点**: 飞行宠物伙伴 + 变身形态切换 + 华丽连击回合制战斗 + 职业搭配策略
- **目标体验**: 易上手（自动寻路、引导任务、点选式战斗），有深度（速度轴博弈、Buff 链、宠物资质培养）
- **平台**: PC 优先（Unity 6），架构上兼容移动端
- **阶段目标**: 可运行 Demo——登录 → 选角 → 跑图接任务 → 触发战斗 → 服务端结算 → 客户端播放表现 → 交任务拿奖励，全链路打通

### 世界观（原创一句话设定）

浮空大陆"霄垠"上，人类与羽灵族共存。玩家是觉醒了"星羽契约"的旅者，可与飞灵（飞宠）缔约、借星羽之力变身，对抗侵蚀大陆的"蚀影"。

---

## B. 核心玩法循环

```
接任务 (NPC 对话)
   ↓
跑图 / 遇敌或点怪 → 回合制战斗（玩家 + 飞宠 vs 怪物队）
   ↓
胜利结算：经验 / 金币 / 道具 / 宠物经验
   ↓
养成：升级加点 → 学技能 → 培养飞宠 → 获取变身道具
   ↓
战力提升 → 解锁更高级地图 / 任务 → 回到顶部
```

短循环（5 分钟）：一场战斗 + 一次奖励。
中循环（30 分钟）：一条任务链 + 一次养成决策（技能/宠物/装备）。
长循环（Demo 外）：职业 Build、宠物图鉴、变身收集、多人组队。

---

## C. 技术架构（文字版架构图）

```
┌─────────────────────────────────────────────────┐
│                Unity 6 客户端                     │
│  UI 层 (UGUI/UIToolkit)  场景层  战斗表现层        │
│  ├ LoginPanel ├ MapScene ├ BattlePlayer(回放器)   │
│  └─────────── 客户端核心 ────────────────────────  │
│   NetworkManager (HTTP, 后期 SignalR)             │
│   DataCache (玩家/背包/宠物/任务 本地缓存)          │
└──────────────────┬──────────────────────────────┘
                   │ HTTPS / JSON (DTO)
┌──────────────────▼──────────────────────────────┐
│            .NET 8 Web API (Aetherwing.Api)       │
│  Controllers: Account/Character/Inventory/Pet/   │
│               Skill/Battle/Quest/Map             │
│  ── Services 层（业务逻辑）──                      │
│  ── BattleEngine（纯 C# 类库，无任何 Web 依赖）──   │
│      回合调度 / 伤害公式 / Buff系统 / 战报生成      │
│  ── Data 层: EF Core + SQLite (可切 MySQL) ──     │
│  ── 静态配置: JSON 配置表（技能/怪物/地图/任务）──   │
└─────────────────────────────────────────────────┘
```

### 关键架构决策

| 决策 | 选择 | 理由 |
|---|---|---|
| ORM | **EF Core 8** | 迁移工具成熟，`UseSqlite()` → `UseMySql()` 一行切换；LINQ 类型安全；社区资料多。SqlSugar 写 CRUD 快但生态偏国内、迁移弱 |
| 战斗归属 | **服务端权威计算** | 服务端一次算完整场战斗 → 输出 `BattleReport`（动作序列）→ 客户端当"播放器"逐条播放。天然防作弊，且天然适配回合制 |
| 静态数据 | **JSON 配置表**（技能/怪物/职业/地图/任务模板），不进数据库 | 策划改数值不动库；服务端启动时加载进内存；客户端持同份配置做表现 |
| 动态数据 | SQLite（玩家、角色、背包、宠物实例、任务进度、战报日志） | 玩家状态必须持久化 |
| 网络 | 阶段1 HTTP API；阶段2 SignalR 推送（聊天/同屏/组队） | 接口层抽象 `INetworkChannel`，客户端无感切换 |
| BattleEngine | 独立纯 C# 类库 | 可单元测试；未来可编译进 Unity 做客户端预演/单机模式 |

---

## D. 后端项目结构

```
server/
├── Aetherwing.sln
├── Aetherwing.Api/                  # ASP.NET Core 8 Web API
│   ├── Program.cs                   # DI、中间件、JWT、Swagger
│   ├── Controllers/
│   │   ├── AccountController.cs     # 注册/登录/Token刷新
│   │   ├── CharacterController.cs   # 建角/选角/属性/加点
│   │   ├── InventoryController.cs   # 背包增删/使用道具
│   │   ├── PetController.cs         # 宠物列表/出战/改名/喂养
│   │   ├── SkillController.cs       # 技能学习/升级
│   │   ├── BattleController.cs      # 发起战斗→返回战报
│   │   ├── QuestController.cs       # 接取/进度/提交
│   │   └── MapController.cs         # 地图信息/传送/NPC列表
│   ├── Middleware/                  # 异常包装、请求日志
│   └── appsettings.json             # 连接串、JWT 密钥
│
├── Aetherwing.Core/                 # 纯 C# 领域逻辑（无 Web/EF 依赖）
│   ├── Battle/
│   │   ├── BattleEngine.cs          # 入口：Simulate(队伍A, 队伍B) → BattleReport
│   │   ├── BattleUnit.cs            # 战斗单位运行时（角色/宠物/怪物统一抽象）
│   │   ├── TurnScheduler.cs         # 速度排序、回合推进
│   │   ├── SkillExecutor.cs         # 技能效果管线
│   │   ├── BuffSystem.cs            # Buff/Debuff 挂载、跳回合、过期
│   │   ├── DamageCalculator.cs      # 伤害/暴击/连击公式
│   │   └── Models/                  # BattleReport, BattleAction, BattleEvent
│   ├── Config/                      # 配置表加载器 + 强类型配置模型
│   │   ├── ConfigDatabase.cs        # 启动时加载全部 JSON，内存只读
│   │   └── Defs/                    # SkillDef, MonsterDef, ClassDef, PetDef,
│   │                                #   MorphDef, QuestDef, MapDef, ItemDef
│   └── Formulas/                    # 升级经验、宠物成长等公式集中地
│
├── Aetherwing.Data/                 # EF Core
│   ├── AetherwingDbContext.cs
│   ├── Entities/                    # 与 F 节表结构一一对应
│   └── Migrations/
│
├── Aetherwing.Shared/               # 客户端/服务端共享 DTO（可发布为 .dll 给 Unity 用）
│   └── Dtos/                        # LoginRequest, CharacterDto, BattleReportDto...
│
├── Aetherwing.Tests/                # xUnit，重点覆盖 BattleEngine
│
└── configs/                         # JSON 配置表（服务端读取，客户端拷贝一份）
    ├── classes.json    skills.json    monsters.json
    ├── pets.json       morphs.json    items.json
    ├── maps.json       npcs.json      quests.json
```

**依赖方向**: Api → Core + Data + Shared；Data → Core(实体引用枚举)；Core 不依赖任何项目。

---

## E. Unity 项目结构

```
client/AetherwingClient/   (Unity 6, URP)
├── Assets/
│   ├── Scenes/
│   │   ├── Login.unity              # 登录 + 角色选择（合一场景，两个Panel）
│   │   ├── Map_StarterVillage.unity # 新手村「初羽村」
│   │   ├── Map_Wildfield.unity      # 野外「风语原野」
│   │   ├── Map_MainCity.unity       # 主城「霄垠城」
│   │   └── Battle.unity             # 战斗场景（Additive 加载）
│   ├── Scripts/
│   │   ├── Core/
│   │   │   ├── GameManager.cs       # 全局状态机：Login→CharSelect→World→Battle
│   │   │   ├── SceneLoader.cs
│   │   │   └── EventBus.cs          # 轻量事件总线，UI 与逻辑解耦
│   │   ├── Network/
│   │   │   ├── ApiClient.cs         # UnityWebRequest + JSON，统一 BaseUrl/Token
│   │   │   ├── INetworkChannel.cs   # 抽象，后期 SignalR 实现同接口
│   │   │   └── Api/                 # 每模块一个静态封装: AccountApi, BattleApi...
│   │   ├── Data/
│   │   │   ├── PlayerSession.cs     # 当前角色/背包/宠物/任务 缓存
│   │   │   └── ConfigLoader.cs      # 读取 StreamingAssets/configs/*.json
│   │   ├── Map/
│   │   │   ├── PlayerController.cs  # 点击寻路 (NavMesh)
│   │   │   ├── NpcInteractable.cs   # NPC 点击→对话
│   │   │   └── MonsterSpawn.cs      # 野外怪点，点击→发起战斗
│   │   ├── Battle/
│   │   │   ├── BattleDirector.cs    # 战报回放器：逐 Action 播放
│   │   │   ├── BattleUnitView.cs    # 单位占位模型 + 动画触发点
│   │   │   ├── DamagePopup.cs       # 伤害飘字（暴击放大变色、连击计数）
│   │   │   └── VfxAnchor.cs         # 特效挂点（施法/命中/受击）
│   │   ├── Quest/
│   │   │   └── QuestTracker.cs      # 任务追踪 HUD
│   │   └── UI/
│   │       ├── LoginPanel.cs        CharacterSelectPanel.cs
│   │       ├── DialoguePanel.cs     InventoryPanel.cs
│   │       ├── PetPanel.cs          BattleHudPanel.cs
│   │       └── QuestPanel.cs        MorphBar.cs (变身快捷栏)
│   ├── Prefabs/        # 占位单位(胶囊体+色块)、NPC、UI预制体
│   ├── StreamingAssets/configs/     # 与服务端同步的 JSON 配置表
│   └── Art/            # 占位素材（ProBuilder 几何体、纯色UI）
└── Packages/           # URP, TextMeshPro, Newtonsoft.Json
```

**客户端原则**: Demo 期一切美术用占位（胶囊体角色、Cube 怪物、色块 UI），但**特效触发点、镜头点、飘字点全部预留**，后期换皮不动逻辑。

---

## F. 数据库表设计

> 静态模板（技能定义、怪物、任务模板）在 JSON 配置表；数据库只存**玩家动态数据**。表里的 `*_def_id` 字段引用配置表 ID。

```sql
-- 账号
Users (
  Id            INTEGER PK AUTOINCREMENT,
  Username      TEXT UNIQUE NOT NULL,
  PasswordHash  TEXT NOT NULL,           -- PBKDF2/BCrypt
  CreatedAt     DATETIME,
  LastLoginAt   DATETIME
)

-- 角色（一个账号最多3个）
Characters (
  Id            INTEGER PK,
  UserId        INTEGER FK→Users,
  Name          TEXT UNIQUE,
  ClassId       TEXT,                    -- 'warrior'|'mage'|'priest'|'assassin'|'summoner'
  Level         INTEGER DEFAULT 1,
  Exp           BIGINT DEFAULT 0,
  Gold          BIGINT DEFAULT 0,
  CurrentMapId  TEXT,                    -- 配置表地图ID
  PosX REAL, PosY REAL, PosZ REAL,
  ActivePetId   INTEGER NULL FK→Pets,    -- 出战宠物
  ActiveMorphId TEXT NULL,               -- 当前变身形态(地图外观用)
  CreatedAt     DATETIME
)

-- 角色属性（拆表便于战斗结算后整行更新）
CharacterStats (
  CharacterId   INTEGER PK FK→Characters,
  Hp INTEGER, MaxHp INTEGER,
  Mp INTEGER, MaxMp INTEGER,
  Attack INTEGER, Defense INTEGER,
  Speed INTEGER,
  CritRate REAL DEFAULT 0.05,            -- 暴击率
  CritDamage REAL DEFAULT 1.5,           -- 暴击倍率
  StatPoints INTEGER DEFAULT 0           -- 未分配点数
)

-- 宠物实例
Pets (
  Id            INTEGER PK,
  CharacterId   INTEGER FK→Characters,
  PetDefId      TEXT,                    -- 配置表宠物种类ID
  Nickname      TEXT,
  Level INTEGER, Exp BIGINT,
  -- 资质：出生随机，决定成长上限 (0.5~1.5)
  AptitudeHp REAL, AptitudeAttack REAL,
  AptitudeDefense REAL, AptitudeSpeed REAL,
  GrowthRate REAL,                       -- 成长率，吃道具可提升
  Loyalty INTEGER DEFAULT 100,
  IsFlying BOOLEAN,                      -- 可否作为飞行坐骑
  SkillsJson TEXT,                       -- ["pet_skill_01", ...] 已习得技能
  CreatedAt DATETIME
)

-- 技能定义快照表（可选：MVP直接用JSON配置，不建此表；列出供切MySQL后落库）
Skills (
  Id TEXT PK,                            -- 'war_cleave'
  Name TEXT, ClassId TEXT,
  SkillType TEXT,    -- attack|aoe|heal|buff|debuff|summon
  TargetType TEXT,   -- enemy_single|enemy_all|enemy_row|ally_single|ally_all|self
  MpCost INTEGER, Cooldown INTEGER,
  Power REAL,                            -- 技能威力系数
  EffectsJson TEXT                       -- 附加效果(buff/debuff定义)
)

-- 角色已学技能
CharacterSkills (
  Id INTEGER PK,
  CharacterId INTEGER FK→Characters,
  SkillDefId TEXT,
  SkillLevel INTEGER DEFAULT 1,
  UNIQUE(CharacterId, SkillDefId)
)

-- 道具定义快照（同 Skills，MVP 用 JSON 配置）
Items (
  Id TEXT PK,                            -- 'potion_hp_small'
  Name TEXT,
  ItemType TEXT,     -- consumable|morph_card|pet_food|quest|material
  EffectJson TEXT,   -- {"heal":200} / {"morphId":"morph_flamefox"}
  MaxStack INTEGER, SellPrice INTEGER
)

-- 背包
InventoryItems (
  Id INTEGER PK,
  CharacterId INTEGER FK→Characters,
  ItemDefId TEXT,
  Quantity INTEGER,
  SlotIndex INTEGER,
  UNIQUE(CharacterId, SlotIndex)
)

-- 任务定义快照（MVP 用 JSON 配置）
Quests (
  Id TEXT PK,                            -- 'q_starter_01'
  Name TEXT, Description TEXT,
  QuestType TEXT,    -- talk|kill|collect
  MapId TEXT, GiverNpcId TEXT, TurnInNpcId TEXT,
  TargetJson TEXT,   -- {"npcId":"npc_elder"} / {"monsterId":"mob_slimewing","count":5}
  RewardJson TEXT,   -- {"exp":100,"gold":50,"items":[{"id":"potion_hp_small","n":3}]}
  PrereqQuestId TEXT NULL,
  MinLevel INTEGER
)

-- 角色任务进度
CharacterQuests (
  Id INTEGER PK,
  CharacterId INTEGER FK→Characters,
  QuestDefId TEXT,
  Status INTEGER,    -- 0未接取(不入库) 1进行中 2可提交 3已完成
  Progress INTEGER DEFAULT 0,            -- 击杀数/收集数
  AcceptedAt DATETIME, CompletedAt DATETIME,
  UNIQUE(CharacterId, QuestDefId)
)

-- 战报日志
BattleLogs (
  Id INTEGER PK,
  CharacterId INTEGER FK→Characters,
  MapId TEXT,
  EnemyGroupId TEXT,                     -- 怪物组配置ID
  Result INTEGER,    -- 1胜 0负 2逃跑
  Turns INTEGER,
  ReportJson TEXT,                       -- 完整 BattleReport（可回放）
  RewardJson TEXT,
  CreatedAt DATETIME
)
```

索引：`Characters.UserId`、`Pets.CharacterId`、`InventoryItems.CharacterId`、`CharacterQuests(CharacterId,Status)`、`BattleLogs.CharacterId`。

---

## G. API 列表

统一约定：`POST /api/...`，Body/Response 均 JSON；登录后携带 `Authorization: Bearer <JWT>`；响应包 `{ code, message, data }`。

### Account
| 方法 | 路径 | 说明 |
|---|---|---|
| POST | `/api/account/register` | 注册 {username, password} |
| POST | `/api/account/login` | 登录 → {token, userId} |

### Character
| POST | `/api/character/create` | 建角 {name, classId} |
| GET  | `/api/character/list` | 账号下角色列表 |
| POST | `/api/character/select` | 选角进入游戏 → 全量角色数据(属性/技能/出战宠) |
| POST | `/api/character/allocate-stats` | 加点 {hp, attack, defense, speed} |

### Map
| GET  | `/api/map/{mapId}` | 地图信息：NPC 列表、怪点、可去地图 |
| POST | `/api/map/move` | 上报位置/切图 {mapId, x, y, z}（Demo 期信任客户端）|

### Quest
| GET  | `/api/quest/available` | 当前可接任务（按地图+等级+前置过滤）|
| GET  | `/api/quest/mine` | 我的任务（进行中/可提交）|
| POST | `/api/quest/accept` | 接取 {questId} |
| POST | `/api/quest/turn-in` | 提交 {questId} → 奖励结算 |

### Battle
| POST | `/api/battle/start` | {enemyGroupId, useMorphId?} → **完整 BattleReport + 奖励**（服务端一次算完）|

### Inventory
| GET  | `/api/inventory` | 背包列表 |
| POST | `/api/inventory/use` | 使用道具 {inventoryItemId} → 效果结果（含变身触发）|
| POST | `/api/inventory/discard` | 丢弃 |

### Pet
| GET  | `/api/pet/list` | 宠物列表 |
| POST | `/api/pet/set-active` | 设置出战宠 {petId?}（null=收回）|
| POST | `/api/pet/rename` | 改名 |
| POST | `/api/pet/feed` | 喂养（消耗 pet_food，加经验/忠诚）|

### Skill
| GET  | `/api/skill/mine` | 已学技能 + 可学列表 |
| POST | `/api/skill/learn` | 学习 {skillId}（校验等级/金币）|
| POST | `/api/skill/upgrade` | 升级 {skillId} |

### Morph (变身)
| GET  | `/api/morph/list` | 已解锁形态 |
| POST | `/api/morph/apply` | 地图变身 {morphId}（道具触发走 inventory/use）|
| POST | `/api/morph/revert` | 解除变身 |

---

## H. 战斗系统详细设计

### H.1 总体流程（服务端权威 + 客户端回放）

```
客户端: POST /api/battle/start {enemyGroupId}
服务端: 1. 组建我方 BattleUnit[]（角色+出战宠物，应用变身加成）
        2. 从配置表实例化敌方 BattleUnit[]
        3. BattleEngine.Simulate() 循环回合直到一方全灭/超30回合
        4. 生成 BattleReport（含每个动作的完整事件流）
        5. 结算奖励、更新任务进度、扣血回写、存 BattleLogs
        6. 返回 {report, rewards, questUpdates}
客户端: BattleDirector 逐条播放 report.actions，播完显示结算面板
```

> Demo 期玩家不手动操作每回合（服务端按简单 AI 自动放技能）；
> **第二阶段**改为逐回合交互：`POST /api/battle/{battleId}/action` 提交指令、服务端算单回合返回。BattleEngine 的 `AdvanceTurn()` 设计为可单步调用，天然支持该升级。

### H.2 核心数据结构

```csharp
class BattleUnit {
  string UnitId;           // "c_1001" / "p_2001" / "m_slot0"
  UnitKind Kind;           // Character | Pet | Monster | Summon
  int Hp, MaxHp, Mp, MaxMp, Attack, Defense, Speed;
  float CritRate, CritDamage;
  List<string> SkillIds;
  List<BuffInstance> Buffs;
  Dictionary<string,int> Cooldowns;   // skillId → 剩余回合
  int Team;                // 0 我方 / 1 敌方
}

class BattleReport {
  string BattleId;
  List<UnitSnapshot> InitialUnits;    // 客户端据此摆场
  List<BattleAction> Actions;         // 按时间顺序的完整动作流
  int Result; int Turns;
}

class BattleAction {
  int Turn;
  string ActorId; string SkillId;     // null = 普攻
  List<BattleEvent> Events;           // 本动作产生的全部事件
}

class BattleEvent {                   // 客户端表现的最小指令单元
  EventType Type;   // Damage|Heal|BuffApply|BuffExpire|Crit|Combo|Death|MpCost|MorphTrigger
  string TargetId;
  int Value;        // 伤害/治疗量
  string Param;     // buffId / 特效ID / 连击段数
}
```

### H.3 回合调度

1. 每回合开始：所有存活单位按 `Speed` 降序排队（同速随机，种子记入战报保证可回放）。
2. 单位行动前：结算其身上 Buff 的"回合开始"钩子（中毒掉血、眩晕跳过）。
3. 行动：AI/玩家选技能 → `SkillExecutor` 执行 → 产出 `BattleEvent[]`。
4. 行动后：冷却 -1，持续型 Buff 剩余回合 -1，到期移除（发 `BuffExpire` 事件）。
5. 任一方全灭 → 结束；30 回合未分胜负 → 判负（防无限战斗）。

### H.4 伤害公式（简单、可调）

```
基础伤害 = Attack * 技能威力Power - Defense * 0.6
基础伤害 = max(基础伤害, Attack * 0.05)        // 保底5%
浮动     = ×(0.95 ~ 1.05 随机)
暴击     = 若 roll < CritRate: ×CritDamage，发 Crit 事件
最终伤害 = round(上述结果)
```

法术技能用同公式（Demo 不区分物/法防，`ClassDef` 里用 Power 差异化）。

### H.5 爽快感设计（全部由事件驱动，客户端表现）

| 机制 | 服务端逻辑 | 客户端表现 |
|---|---|---|
| **连击 Combo** | 技能可配 `comboHits: 2~4`，伤害拆成多段，每段一个 Damage 事件 + Combo 事件(段数) | 飘字连续弹出、连击计数器累积、最后一段镜头微震 |
| **暴击** | Crit 事件 | 飘字放大 1.6 倍、橙色、屏幕轻闪 |
| **技能特效触发点** | 每个 Action 带 skillId | `VfxAnchor`: cast(施法者脚下) → projectile(弹道,可选) → hit(每个目标) 三段占位特效 |
| **伤害飘字** | Damage/Heal 事件的 Value | 世界坐标→屏幕坐标，上飘渐隐；治疗绿色，Debuff 紫色 |
| **击杀** | Death 事件 | 单位倒地溶解 + 慢放 0.2s |

### H.6 Buff/Debuff 系统

```csharp
class BuffInstance {
  string BuffDefId;      // 配置表: 'buff_atk_up', 'debuff_poison'
  int RemainingTurns;
  float Value;           // 效果量(±攻击%、每回合伤害…)
  string SourceUnitId;
}
```

- 配置驱动：`BuffDef { stat, modType(percent/flat), tickDamage, blocksAction(眩晕), maxStacks }`
- 同 ID 重复施加：刷新回合数；可叠层的累加到 maxStacks。
- 属性计算：`有效Attack = 基础 × (1+Σ百分比buff) + Σ固定buff`，每次取值实时算，不缓存。

### H.7 五职业技能表（各 4 技能，配置表示例）

| 职业 | 技能 | 类型 | 目标 | MP | CD | 效果 |
|---|---|---|---|---|---|---|
| **Warrior 战士** | 裂地斩 | attack | 单体 | 10 | 0 | 1.5×Power |
| | 旋风连斩 | aoe | 全体 | 25 | 2 | 0.9×，2段连击 |
| | 战吼 | buff | 我方全体 | 20 | 3 | 攻+20% 3回合 |
| | 破甲击 | attack+debuff | 单体 | 15 | 2 | 1.2× + 防-30% 2回合 |
| **Mage 法师** | 星火弹 | attack | 单体 | 8 | 0 | 1.4× |
| | 流星雨 | aoe | 全体 | 30 | 2 | 1.1×，3段连击 |
| | 寒霜新星 | aoe+debuff | 全体 | 25 | 3 | 0.7× + 速-25% 2回合 |
| | 奥术涌动 | buff | 自身 | 15 | 4 | 暴击率+25% 3回合 |
| **Priest 牧师** | 圣光术 | heal | 单体 | 15 | 0 | 治疗 2.0× |
| | 群体祷言 | heal | 我方全体 | 35 | 3 | 治疗 1.2× |
| | 庇护 | buff | 单体 | 20 | 2 | 防+40% 2回合 |
| | 惩戒 | attack | 单体 | 10 | 0 | 1.0× |
| **Assassin 刺客** | 影袭 | attack | 单体 | 12 | 0 | 1.3×，暴击率+15%(本次) |
| | 三连刺 | attack | 单体 | 20 | 2 | 0.7×，3段连击 |
| | 淬毒 | debuff | 单体 | 15 | 2 | 中毒：每回合 0.5× 3回合 |
| | 疾影步 | buff | 自身 | 10 | 3 | 速+40% 2回合 |
| **Summoner 御灵师** | 灵爪 | attack | 单体 | 8 | 0 | 1.1× |
| | 唤灵·岩偶 | summon | - | 30 | 5 | 召唤岩偶单位(战斗内临时 BattleUnit) |
| | 灵能共鸣 | buff | 宠物+召唤物 | 20 | 3 | 攻+30% 3回合 |
| | 献祭灵息 | heal | 我方全体 | 25 | 4 | 治疗 0.8× + 解除1个Debuff |

---

## I. 宠物系统详细设计

### I.1 数据模型（实例 = 模板 × 资质 × 等级）

- **PetDef（配置表）**: 种类、基础属性、可学技能池、是否飞行、外观ID、捕捉地图。
- **Pet（数据库实例）**: 见 F 节——核心是 4 项**资质**（0.5~1.5 出生随机）+ **成长率**。

### I.2 属性公式

```
MaxHp   = PetDef.BaseHp   × AptitudeHp   × (1 + Level × 0.1 × GrowthRate)
Attack  = PetDef.BaseAtk  × AptitudeAtk  × (1 + Level × 0.08 × GrowthRate)
Defense / Speed 同理（系数 0.06 / 0.05）
```

资质决定上限 → 玩家有"刷极品宠"的追求；成长率吃道具可提升 → 养成投入有产出。

### I.3 行为规则

- 出战宠随主人进战斗，作为独立 `BattleUnit(Kind=Pet)` 占我方一个位置。
- 宠物获得战斗经验 = 角色经验 × 60%；升级自动成长，每 10 级从技能池随机/选择学 1 技能（Demo 先自动）。
- 忠诚度：战败 -5，喂养 +10；低于 30 战斗中 20% 概率跳过行动（发呆事件）。
- **飞行坐骑**：`IsFlying=true` 的宠物在地图界面可"骑乘"——Demo 表现为角色贴一个飞宠占位模型 + 移动速度 ×1.5 + 漂浮高度偏移。纯客户端表现 + 服务端记录状态字段。

### I.4 获取途径（Demo）

新手任务送 1 只（风羽雏鸟，飞行）；野外战斗胜利后小概率掉"灵契珠"道具，使用后随机获得该地图宠物。

---

## J. 变身系统详细设计

### J.1 MorphDef（配置表）

```json
{
  "id": "morph_flamefox",
  "name": "焰尾灵狐",
  "appearanceId": "app_flamefox",
  "statModifiers": { "attackPct": 0.3, "speedPct": 0.2, "defensePct": -0.1 },
  "skillMode": "add",                 // add=新增 | replace=替换全部
  "grantedSkills": ["morph_fox_flame"],
  "battleDuration": 5,                // 战斗内持续回合
  "worldDurationSec": 1800,           // 地图持续时间(秒)
  "source": "item"                    // item=变身卡 | skill=职业技能
}
```

### J.2 两种触发方式

1. **道具触发**（变身卡，`ItemType=morph_card`）：地图上使用 → 改变外观、记录 `Characters.ActiveMorphId` + 过期时间戳 → 带入下一场战斗。
2. **技能触发**（战斗内，预留给后续职业进阶）：战斗中释放 → `MorphTrigger` 事件 → 该单位属性即时按 modifiers 重算，`battleDuration` 回合后自动解除。

### J.3 规则

- 同时只能存在一个形态；新变身覆盖旧的。
- 属性修正实现复用 Buff 系统（变身 = 一个特殊的复合 Buff + 外观替换 + 技能集变更），**不另写一套时效逻辑**。
- 战斗开始时若角色带地图变身，按 `battleDuration` 转为战斗内 Buff。
- 客户端表现：占位模型替换（换色/换形状）+ 变身光柱特效点 + UI 头像角标 + 剩余时间/回合显示。

---

## K. 第一阶段 MVP 开发计划（约 6 周）

| 周 | 里程碑 | 内容 | 验收标准 |
|---|---|---|---|
| 1 | 后端骨架 | 解决方案搭建、EF Core+SQLite、JWT、Account/Character API、配置表加载器 | Swagger 里注册→登录→建角→选角全通 |
| 2 | **战斗引擎** | BattleEngine 全部逻辑 + xUnit 单测（伤害/暴击/连击/Buff/召唤/死亡判定） | 单测绿；控制台跑一场 5v5 输出可读战报 |
| 3 | 后端补全 | Battle/Quest/Inventory/Pet/Skill/Morph API + 三张地图与任务配置表 | Postman 走通"接任务→战斗→交任务"数据流 |
| 4 | 客户端骨架 | Unity 工程、登录/选角 UI、ApiClient、新手村场景、点击寻路、NPC 对话 | 能登进新手村、和 NPC 对话、接任务 |
| 5 | **战斗表现** | Battle 场景、BattleDirector 回放、飘字/连击/暴击/特效点、结算面板 | 点野怪→打完→拿奖励→任务进度更新 |
| 6 | 系统闭环 | 背包/宠物/变身 UI、飞宠骑乘表现、三图传送、打磨 + Bug | **完整 Demo 流程录屏验收** |

风险预案：第 5 周战斗表现量大，可砍弹道特效与镜头震动，保飘字+连击+结算。

---

## L. 可交给 Codex 执行的任务拆分

> 每个任务独立可验收，按序号依赖。标 ⚙ = 后端，🎮 = 客户端，📦 = 配置。

**T01 ⚙** 创建 `server/` 解决方案四项目结构（Api/Core/Data/Shared），配 EF Core SQLite，空 DbContext，Swagger 可启动。
**T02 ⚙** 实现 F 节全部 Entity + DbContext + 初始 Migration；写 SeedData。
**T03 ⚙** Account 模块：注册(密码哈希)、登录(JWT签发)、鉴权中间件、统一响应包/异常中间件。
**T04 ⚙** Character 模块：建角(从 classes.json 取初始属性)、列表、选角、加点；升级经验公式。
**T05 📦** 编写 9 个 JSON 配置表初版：5职业、20技能（H.7 表）、3地图、12种怪物+怪物组、5种宠物、3个变身形态、15个道具、10条任务链、NPC。
**T06 ⚙** `ConfigDatabase`：启动加载/校验全部 JSON（引用完整性检查：技能引用的 buff 存在等）。
**T07 ⚙** BattleEngine：BattleUnit/TurnScheduler/DamageCalculator（含暴击、连击、浮动、随机种子）。
**T08 ⚙** BattleEngine：SkillExecutor + BuffSystem + 召唤 + 死亡/胜负判定 + BattleReport 生成。
**T09 ⚙** BattleEngine 单元测试 ≥15 个用例（边界：保底伤害、眩晕跳回合、Buff叠层上限、30回合判负）。
**T10 ⚙** Battle API：组队伍(角色+宠物+变身换算) → Simulate → 奖励结算 → 任务进度钩子 → 存 BattleLogs。
**T11 ⚙** Quest 模块：available 过滤、accept、kill/collect 进度更新（由战斗结算调用）、turn-in 发奖。
**T12 ⚙** Inventory + Item 使用管线（治疗药/变身卡/灵契珠/宠物粮 四类效果处理器）。
**T13 ⚙** Pet 模块：列表/出战/改名/喂养；捕捉(灵契珠生成随机资质实例)；属性公式实现在 Core/Formulas。
**T14 ⚙** Skill + Morph API；变身状态过期清理（请求时惰性检查，不开后台任务）。
**T15 🎮** Unity 工程初始化（URP、Newtonsoft.Json、目录结构）、GameManager 状态机、SceneLoader、EventBus。
**T16 🎮** ApiClient（UnityWebRequest 封装、Token 管理、错误弹窗）+ 各模块 Api 静态类 + DTO（拷贝 Shared）。
**T17 🎮** 登录/注册/角色选择 UI 流程，对接 T03/T04。
**T18 🎮** 新手村场景：地形占位、NavMesh 点击寻路、NPC 交互、DialoguePanel、任务接取/追踪 HUD。
**T19 🎮** Battle 场景 + BattleDirector：解析 BattleReport 逐事件播放（移动占位、飘字、连击计数、暴击表现、死亡、结算面板）。
**T20 🎮** 背包 UI（使用/丢弃）、宠物 UI（出战/喂养/属性资质展示）、变身快捷栏 + 变身表现。
**T21 🎮** 野外练级区 + 主城场景、地图间传送门、飞宠骑乘表现（模型挂接+速度加成）。
**T22 📦⚙🎮** 联调：完整流程测试脚本、SeedData 完善、Demo 验收清单核对、README（启动文档）。

---

## 附：命名一览（全部原创）

| 项 | 名称 |
|---|---|
| 游戏名 | 星羽幻穹 (Aetherwing) |
| 大陆 | 霄垠 |
| 敌对势力 | 蚀影 |
| 新手村 | 初羽村 (Map_StarterVillage) |
| 野外练级区 | 风语原野 (Map_Wildfield) |
| 主城 | 霄垠城 (Map_MainCity) |
| 初始飞宠 | 风羽雏鸟 |
| 召唤师职业名 | 御灵师 |
