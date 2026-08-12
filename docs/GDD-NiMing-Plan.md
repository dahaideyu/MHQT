# 《星羽幻穹》逆命重构计划 — Q版风格统一 + 六派五行 + 31图 + 暗雷奇遇

> **本文档是逆命重构的唯一进度真源**。每完成一项勾选一项；每个会话开始先读本文件「进度总览」确认当前位置。
> 计划批准日期：2026-07-10。原计划文件（会话产物备份）：`C:\Users\slu5szh\.claude\plans\godot-3d-q-1-20-5-6-0-5-0-5-2-3-2-5-3-q-moonlit-crayon.md`

---

## ⚡ 进度总览（每次会话先看这里）

**当前状态：阶段1-4 全部完成（2026-07-14）。逆命重构主线（世界观/门派五行/31图/暗雷奇遇/Q版美术）+ 可选收尾（战斗平衡调优/EF Migrations/暗雷位置防作弊/宝宝进化系统）全部落地，单测59/59、冒烟50/50、后端+客户端编译0错误。下一步 = 由用户指定新方向（新玩法/新内容/正式化部署等），本计划文档使命完成。**

### 阶段1（核心系统 + 打样）— ✅ 已完成（2026-07-10）
- [x] 1.1 配置 schema 扩展：sects.json / encounters.json 新建；classes/skills/monsters/maps/pets/quests 演进字段；ConfigDefs.cs + ConfigDatabase.Validate（含"每门派恰好一男一女"兜底）
- [x] 1.2 服务端五行：ElementSystem.cs / BattleUnit(+Element/Rank/Level) / DamageCalculator 克制乘子 / SkillExecutor 写 Param（elem:strong|weak）
- [x] 1.3 服务端公式：GameFormulas + MonsterStatsAtLevel / MonsterRewardAtLevel / RollEncounterTeamSize / RollRank
- [x] 1.4 BattleService 管线重构：SpawnedMonster/组队/奖励纯逻辑下沉 **Core/Battle/MonsterSpawner.cs**（可单测），ResolveBattleAsync 奖励按实际单位求和；BuildMonsterTeam 旧契约保留（秘境零改动）
- [x] 1.5 暗雷：EncounterController + EncounterService（POST /api/encounter/step，IMemoryCache 节流+免战窗+伪随机保底，奇遇 roll 骨架就绪）
- [x] 1.6 捕捉：PendingCapture 实体（已删库重建）+ POST /api/battle/capture + BattleResultDto.CaptureOffer（错误码 2901）
- [x] 1.7 客户端暗雷：EncounterTracker.cs + PlayerController.CancelMove + **BattleFlow**（明雷/暗雷共用进入链 + 全局防双开旗标）
- [x] 1.8 客户端选角：CharacterSelectPanel 数据驱动（6门派五行配色→男/女角色卡：命途/人设/台词）+ ConfigLoader 新字段（Sects/encounter/decorTemplates）
- [x] 1.9 客户端表现：三型缩放(精英1.25/变异1.15/宝宝0.6)+变异五行染色+名字五行徽标[金]与三型着色 + 克制飘字("克制!/抵抗…") + 捕捉弹窗（BattleDirector.Finish 拦截）
- [x] 1.10 地图规模化打样：BiomeLibrary.cs（地面/背景/色调生态表）+ decor_templates.json（forest/village）+ mapId 哈希确定性散布 + NPC/怪点/传送门/**行走走廊**避让
- [x] 1.11 配置内容：12角色（48技能克隆承接）+ 现有10怪补 element/drops/babyPetId(3种) + 3旧图补 mapType/biome + 新增城南郊外(map_chengnan 1-5)/落霞坡(map_luoxia 5-10)
- [x] 1.12 配套：SeedData/smoke-test 改 char_metal_m、sync-configs.ps1、Program.cs 注册 EncounterService+AddMemoryCache、CharacterModels 12角色映射
- [x] 1.13 文档：docs/GDD-NiMing-Design.md + docs/character-authoring.md + docs/art-style-bible.md
- [x] 1.14 验收：单测 **55/55**（新增 ElementSystem 5/GameFormulas 6/Encounter 5/BattleService 6，含"平均回合<25"风险5断言）；冒烟 **46/46**（新增暗雷/捕捉/免战窗 7 步）；截图四张全过（选角面板/暗雷战斗[五行徽标]/城南郊外[模板散布34/34]/明雷回归）

### 阶段2（31图全量 + 奇遇内容 + 明雷三型）— ✅ 已完成（2026-07-10）
- [x] 2.1 内容全量填表：**33 张图**（20野外+5主城[承天/青梧/焱明/白铁/玄水]+6门派+初羽村/风语原野）传送门全连通（承天城=枢纽）；npcs +15（含逆命阁主/云游道人/6门派掌门）；monsters +44（36带内怪+5首批新怪+3奇遇怪，美术复用现有 appearanceId 待阶段3 换图）；items +逆命点/补天残卷碎片/觉醒之种；霄垠城→承天城更名
- [x] 2.2 decor_templates 扩全 6 生态（forest/village/city/snow/cave/desert）：从 tianshumijing 拷 snow/dongxue/desert 精选子集 76 FBX+贴图（dds 死链用同名 tga AlbedoFallback 回填，见 bug-124 黑贴图模型剔除）；BiomeLibrary 新生态地面色/幕布（cave 露幽暗背景）；新增 DecorLineupTest 认脸质检工具
- [x] 2.3 明雷 rank roll 开关：encounters.json `fieldRankRoll:true` + StartBattleAsync 逐只 roll 三型（变异换五行；秘境/宝宝不受影响）
- [x] 2.4 奇遇落表：3 奇遇怪（灵宝童子[肥金币]/命星残魂[必掉逆命点]/蚀·迷雾残影[限雾隐泽/蚀空裂谷/星坠之渊]）+ 4 奇遇任务（宿命签×2/云游道人赠药/残卷补天）+ 逆命阁 3 个逆命点兑换任务（灵契珠/月影绫/变身卡）
- [x] 2.5 验收：单测 55/55（Validate 全绿=内容合格线）；冒烟 **49/49**（新增跨图传送链 承天→青梧→春疆→玄水→承天、95级图拦截、奇遇任务不进可接列表）；AllMapsScreenshotTest 33/33 批量截图（雪山/洞窟/沙漠/新主城抽查通过）

### 阶段3（Q版美术全量重生成 + 技能线深化）— ✅ 已完成（2026-07-14）
- [x] 3.1 art-manifest.json v2 全量重写（2026-07-11 完成）：**118 条**全带显式 output 到 Godot 工程——重写65条Q版（淘汰旧5职业立绘；Pets 5 张 regen=false 复检保留）+ 新增 12角色立绘 / 12新怪（§6.4 首批10只+灵宝童子+命星残魂，含 new_monster_wiring 接线表）/ 门派徽记×6 / 五行图标×6（含汉字玉珠底）/ 精英·变异角标×2 / 新场景×6（城南/落霞/青梧/焱明/白铁/玄水）/ 时装礼盒+新材料图标×6 / 雪·洞窟·沙漠地面×3；校验脚本 `.wolf/check-art-manifest.ps1` schema 全绿（落盘 65/118，53 新图待 Codex）；Codex-Art-Prompts.md 已改 v2 核对表（Godot 路径+后处理规则）
- [x] 3.2 Codex 分批出图（2026-07-12/13 完成）→ 接入完成：118/118 落盘 missing=0（`.wolf/check-art-manifest.ps1` 全绿）；monsters.json 按 new_monster_wiring 换 appearanceId 完成（12怪接线）；SpriteLoader 加 Sects 路由；五行图标/三型角标接入 BattleUnitView/UiFactory；BiomeLibrary 挂三生态新地面（雪/洞窟/沙漠）
- [x] 3.3 12角色专属技能线（2026-07-11 完成）：skills.json 重写为 12角色×7技能=84条（门派共通3[1/5/15级] + 命途专属3[10/25/40级] + 觉醒技1[50级]，另 monster4/morph3/pet6 共97条）；classes.json 逐角色接新技能id；客户端新增 SkillPanel（[门派]白/[命途]蓝/[觉醒]金 三档标色+已学/未解锁状态）+ WorldHud 第7按钮；验收=单测55/55 + 冒烟50/50（新增：1级自动学技能/7技能线查询/觉醒技低级不可学）+ SkillPanelScreenshotTest 截图确认
- [x] 3.4 验收（2026-07-14 完成）：manifest 校验脚本全绿 118/118 + monster lineup 批量截图 12/12（`.wolf/lineup-captures/monster-lineup-3.4.png`）+ 技能面板截图（随 3.3 完成）；补漏发现并修复——5新主城+2新野外的专属场景背景图（scene_chengnan/luoxia/qingwu/yanming/baitie/xuanshui）此前只生成未接线（BiomeLibrary.Backdrop 只按 biome 不按 mapId，6张新图是死资产）→ 加 mapId 精确映射表覆盖生态默认图 → AllMapsScreenshotTest 7/7 截图确认背景生效；单测55/55 + 后端/客户端编译0错误

### 阶段4（可选收尾：平衡与健壮性）— ✅ 已完成（2026-07-14）
- [x] 4.1a 队伍规模曲线修正（2026-07-14 完成）：**工具已建成**：`server/Aetherwing.Tests/BalanceSimTests.cs`，两组对照（单人 partySize=1 / 带通用宠 pet_windchick partySize=2），12角色×20野外图×每格50场，纯 BattleEngine 模拟，跑 `dotnet run --project Aetherwing.Tests` 输出报告。发现原 `teamSize` 曲线（partySize=2 敌人2-4只均~3）导致"带宠"净收益为负（比单人还弱，全门派胜率降16-24点）——根因是敌人数随 partySize 线性增长，但通用宠战力涨幅追不上。修正为 partySize=1/2 共用敌数区间 1-3（不再因带宠额外加敌），已 sync-configs + 复跑验证：**带宠版对全部6门派均胜率反超单人版**（sect_metal 60%→74%，sect_wood 38%→53%，全线上扬）。已同步更新 §六设计条目。
- [x] 4.1b-1 春枝雀/木行歌 DOT 技能修复（2026-07-14 完成）：排查发现春枝雀(翠春林女·治疗)全部7个技能里**没有一个是攻击类型**——门派共通技"藤蔓缚"复用的是纯减速 buff(tickDamagePower=0)，与设计文档§3.2明确写的"翠春林=治疗+藤蔓DOT"矛盾，是真实content bug（不是数值弱是压根没伤害手段）；木行歌(同门派男)共享同一技能同样受影响。新增 `debuff_vine_bind` buff（-20%速度+tickDamagePower 0.4，仿照已有 debuff_burn/debuff_poison 写法），改 `mu_tengfu`/`chun_tengfu` 指向新 buff。验证：单测57/57 + 复跑模拟，春枝雀单人版 22%→36%(+14点)，sect_wood 单人均胜率 38%→46%。
- [x] 4.1b-2 磐灵玉/天机门攻击技能 power 小幅上调（2026-07-14 完成，用户选择"小幅提升power值"而非改定位/换宠测试）：磐灵玉(char_earth_f) 磐岩击1.4→1.6/大地震击1.0→1.15/觉醒·宁为玉碎1.7→1.95（磐岩击、大地震击是门派共通技，与岩不动共享，同步上调不破坏"同派男女共享"设计规则，岩不动本就强势、小幅一并上调无碍）；算九章(char_none_m) 天机拨算(共通,与天璇玑共享)1.2→1.4/机关铳1.5→1.7/觉醒·天机十算2.8→3.2；天璇玑(char_none_f) 窃星手1.4→1.6/觉醒·逆写天书1.8→2.05。统一约 +15% 幅度。验证：单测57/57 + 冒烟全绿 + 复跑模拟——磐灵玉 单人29%→36%/带宠40%→42%，算九章 单人38%→43%/带宠53%→54%，天璇玑 单人53%→53%/带宠57%→65%。**磐灵玉/春枝雀仍是垫底两名(33-44%)，但已从原始 20-31% 明显抬升**；离顶部(65-78%)差距未完全消除是"小幅调整"的预期结果，不追求完全拉平（辅助型角色保留天然弱于纯输出的定位差异）。
- [x] 4.2a EnsureCreated→EF Migrations（2026-07-14 完成）：装 `dotnet-ef` 本地工具 + `Aetherwing.Api.csproj` 加 `Microsoft.EntityFrameworkCore.Design 9.0.0`（首次 restore 走 rb-proxy 卡在 Roslyn 相关大包 51 分钟失败，换 `10.8.136.209:3128` 代理 +`--disable-parallel` 37 分钟成功，已入 cerebrum）；生成 `Aetherwing.Data/Migrations/20260714113102_InitialCreate.cs`；`Program.cs` 的 `EnsureCreated()` 改 `Database.Migrate()`。验证：删旧 aetherwing.db 重建，起后端确认自动建表成功，冒烟50/50 + 单测57/57 全绿。**今后改实体不用再删库**，流程见 cerebrum。
- [x] 4.2b 防作弊位置采样（2026-07-14 完成）：排查发现 `encounters.json` 的 `checkIntervalMeters:8` 字段是"设计了但从没接线"——`EncounterService.StepAsync` 只按时间(`minCheckIntervalSec`)节流，完全不检查上报坐标的合理性，理论上客户端可以站着不动或伪造瞬移坐标、每秒调一次 `/api/encounter/step` 疯狂刷判定次数。修复：`EncounterState` 加 `LastMapId/LastX/LastZ/LastPosAt/AccumMeters`，每次上报按 `min(实际位移, MaxSpeedMps×耗时)` 入账可信距离（MaxSpeedMps=10，覆盖骑乘 6.75m/s 留余量），累计达 `checkIntervalMeters` 才允许进入伪随机判定；换图/首次请求只落新基准不判定，防止跨图坐标误判。验证：单测57/57 + 冒烟50/50（暗雷触发从平均1-4次步进变为5次步进，因新逻辑首次调用只建基准不计判定，符合预期，仍在15次重试预算内）。
- [x] 4.2c 宝宝进化系统（2026-07-14 完成，用户选定方向：现有5只宠物都叫"XX崽/雏鸟/小蛇"，名字本身暗示还没成年形态）：`PetDef` 加 `evolvesToId`/`evolveLevel`；5只宝宝各配一个20级进化目标（风羽神鹰/焰尾狐仙/岩甲战熊/云纹蛟龙/华光蝶灵），基础属性约1.6-1.9倍提升；`skills.json` 每个进化目标追加1个专属技能（裂空/业火焚/地裂重击/云海啸/月华鳞尘）。`PetLogic.Evolve()`：等级门槛校验→切换 PetDefId→自动补齐进化目标技能池里所有未学会的技能（含进化专属技，不必等下个10级门槛，且能自愈"中途漏学"的旧技能）。新增 `POST /api/pet/evolve`，`PetDto` 加 `evolvesToId/evolveLevel/canEvolve`；Godot `PetPanel` 加"进化"按钮（`canEvolve` 时紫色可点，未到级显示"N级可进化"提示）。**美术占位**：进化形态复用宝宝的 appearanceId（同宠物大图鉴条目下"进化即换血条不换外观"），待后续 Codex 批次补专属立绘再换。验证：`PetEvolutionTests`（Core 层配置完整性：目标存在/更强/终形态不可再进化/技能池超集）单测59/59 + 手动起服务端直接改DB等级到20验证真实进化(HP226→402/攻52→92/技能[疾啄]→[疾啄/风刃/鳞粉/裂空]全补齐) + 冒烟50/50 + 客户端编译0错误 + `PetEvolveScreenshotTest` 截图确认"进化"按钮在宠物面板正确渲染（金色按钮，与收回/喂养并列）。

---

## 一、背景与目标（Context）

**为什么做**：Godot 版（client/AetherwingGodot）已完成 Unity 全功能对等迁移（登录/地图/战斗回放/宠物/任务/秘境/时装，阶段0-6验收通过），但当前是"Demo 骨架"：只有 3 张地图、5 职业、10 只怪、明雷点怪；且 70 条 AI 生成美术风格不统一（仅宠物是 Q 版，其余正常头身比），世界观是西幻浮空大陆，缺乏辨识度与长线内容。

**做什么**：以中国道家文化为魂做一次世界观级重构——
1. 统一 **卡通 Q 版** 美术风格（风格圣经 + 全量重生成提示词，3D 模型继续借用 tsm）
2. **六大门派 + 五行** 角色体系：开局选角色即选门派，12 角色（每派一男一女），角色决定发展路线/专属技能/回合制策略定位，附可扩展的角色生成规范
3. **31 张地图**：20 野外（0-5 级起每 5 级一张）+ 5 主城 + 6 门派
4. **暗雷遇敌**：野外走/跑随机触发战斗，怪物数量随队伍人数、等级在地图 5 级带内随机
5. **怪物体系**：全怪物五行化（克制±20%），普通/精英/变异三型，极低概率刷可捕捉的怪物宝宝
6. **奇遇系统**：奇遇怪物 + 奇遇任务，承载"宿命 vs 逆命"主题

**用户已定决策**：设计文档+分阶段实施；六门派=黑铁钥(金)/翠春林(木)/浩瀚海(水)/深焚渊(火)/巨岩堡(土)/天机门(无)，克制增伤 20% 被克减伤 20% 天机门无增减；先做 12 角色并定好生成规范；风格圣经+全量重生成。

---

## 二、世界观重构：《星羽幻穹·逆命篇》

道家云：**「我命在我不在天」**（《抱朴子》）。这就是本作的魂。

- **宿命**：上古天道以五行轮转织就万物命数，刻于周天星盘。人人生而有"命格"——贫富、寿夭、荣辱皆有定数。掌管星盘的世俗权威 **司命殿** 以"顺天应命"之名统治九州，世人安于命格，不敢越雷池半步。
- **逆命**：千百年来总有不甘者，以自身五行之力强行改写命盘——这些人被斥为异端，却自称 **逆命者**。六大门派，就是六条逆命之路（金者以锋断命、木者以生续命、水者以柔化命、火者以焚炼命、土者以坚抗命、天机者算尽天机窃改命数）。
- **蚀**：命数被强行改写后产生的扭曲残渣（现有"蚀影"怪物系无缝并入，appearanceId/模型全部复用），是逆命的代价，也是司命殿攻讦六派的口实。
- **玩家**：天生 **无命格** 之人——命星空白，世俗视为不祥弃子；但命星空白，意味着是世上唯一能 **自由书写命运** 的人。开局选门派 = 写下命运的第一笔。
- 项目名/代号不变（Aetherwing/星羽幻穹），"星"释义为命星，"羽"释义为逆风而上的逆命者。

---

## 三、六大门派 + 12 角色 + 角色生成规范

### 3.1 五行环（定稿）

相克（顺时针）：**金→克→木→克→土→克→水→克→火→克→金**；相生：金生水、水生木、木生火、火生土、土生金。
战斗规则：攻击方克制目标 **伤害×1.2**；被目标克制 **伤害×0.8**；无属性（天机门及无属怪）恒 ×1.0。实现落点见技术方案。

> 注：采用"金克木、木克土、土克水、水克火、火克金"经典链（斧伐木、木破土、土掩水、水灭火、火熔金），配色与图标按此环设计。

### 3.2 六门派定位（回合制策略角色）

| 门派 | 五行 | 逆命之道 | 战斗定位 | 承接旧职业数据 |
|---|---|---|---|---|
| 黑铁钥 | 金 | 以锋断命 | 物理爆发+破甲/连击 | warrior+assassin |
| 翠春林 | 木 | 以生续命 | 治疗+藤蔓DOT/复活 | priest |
| 浩瀚海 | 水 | 以柔化命 | 控制+减速+封技 | mage(寒霜系) |
| 深焚渊 | 火 | 以焚炼命 | 法术AOE爆发+灼烧 | mage(火系) |
| 巨岩堡 | 土 | 以坚抗命 | 坦克+护盾+反伤嘲讽 | warrior(防御系) |
| 天机门 | 无 | 算改天机 | 召唤傀儡+奇门辅助/减益 | summoner |

### 3.3 首发 12 角色（每派一男一女，各带"命格 vs 逆命"人设钩子）

| 角色 | 门派 | 路线（命途） | 人设一句话（宿命→逆命） |
|---|---|---|---|
| 铁无锋(男) | 黑铁钥 | 重剑·断岳（单体重击破甲） | 命格断他"终生无锋"，他偏将钝铁磨成天下利刃 |
| 钥青锁(女) | 黑铁钥 | 锁链·飞钥（连击速攻） | 生为狱卒之女守锁一生，她以万锁为刃自开牢门 |
| 木行歌(男) | 翠春林 | 药毒·枯荣（DOT+削弱） | 命定药童碌碌无为，他让毒草也开出救人的花 |
| 春枝雀(女) | 翠春林 | 回春·生息（治疗+复活） | 命书写她活不过十六，如今她专续他人将断之命 |
| 海观澜(男) | 浩瀚海 | 冰封·镇海（控制+封技） | 渔村命格世代困于一隅，他冻住的是命运的洪流 |
| 洛潮音(女) | 浩瀚海 | 潮汐·涌浪（法伤+减速） | 天生哑女命中无声，她以潮声为喉唱碎命盘 |
| 焚天烬(男) | 深焚渊 | 燎原·天火（群体AOE） | 命格言他"焚尽所爱"，他以火护人偏不认命 |
| 炎小离(女) | 深焚渊 | 离火·爆燃（单体高爆） | 弃婴生于火场是为"灾星"，她把灾字烧成了光 |
| 岩不动(男) | 巨岩堡 | 磐岳·不动（嘲讽反伤） | 命定塌方殉山之人，他把整座山扛成了盾 |
| 磐灵玉(女) | 巨岩堡 | 璞玉·护心（护盾辅助） | 世人只当她是待价之玉，她自琢为守人之璧 |
| 算九章(男) | 天机门 | 傀儡·机枢（召唤流） | 命盘算他"算无遗策却孤独终老"，他造傀儡为友证道 |
| 天璇玑(女) | 天机门 | 星轨·窃机（减益辅助） | 司命殿弃徒，窃出半卷天机反手改写众生命签 |

### 3.4 角色生成规范（以后加角色照此模板，保平衡）

每个角色卡 = 固定 schema，加角色只填内容不动公式：
- **六维总点恒定**：基础属性（HP/MP/攻/防/速按权重折点）总预算恒定（沿用现有 5 职业的总量基准），按定位分配百分比；成长率总和同理恒定 → 任何新角色数值天然平衡。
- **技能构成恒定**：门派共通技 3 个（同派男女共享，1/5/15 级）+ 个人专属技 3 个（10/25/40 级，体现命途差异）+ 觉醒技 1 个（50 级，"逆命时刻"演出技，倍率最高冷却最长）。
- **必填字段**：id、门派、五行、性别、命途名、定位 tag（输出/治疗/控制/坦克/辅助/召唤）、appearanceId、一句话人设（宿命→逆命结构）、选角台词 1 句。
- **命名规范**：姓氏取门派意象字（铁/钥/木/春/海/洛/焚/炎/岩/磐/算/璇），名含命途意象；禁用现实名人与其它游戏名。

---

## 四、31 张地图总规划

### 4.1 五方五城（主城 ×5，中国五方五行宇宙观）

| 主城 | 方位 | 五行 | 定位 | tsm 生态素材 |
|---|---|---|---|---|
| 承天城 | 中央 | 土 | 新手主城/主线枢纽（"城南郊外"即其城郊） | zhucheng |
| 青梧城 | 东 | 木 | 宠物/生活玩法城 | Forest+zhucheng |
| 焱明城 | 南 | 火 | 竞技/试炼城 | Desert+zhucheng |
| 白铁城 | 西 | 金 | 装备/锻造城 | dongxue+zhucheng |
| 玄水城 | 北 | 水 | 秘境/奇遇玩法城 | snow+zhucheng |

### 4.2 六门派地图（×6）

黑铁钥·万锋窟（金，剑冢矿窟）/ 翠春林·春疆（木，巨木灵田）/ 浩瀚海·沧溟岛（水，环礁岛城）/ 深焚渊·赤瞳火窟（火，熔岩洞天）/ 巨岩堡·磐城（土，山体要塞）/ 天机门·璇玑观星台（无，浮空观星台）。门派图=安全区：师门 NPC、门派任务、专属传送阵，无暗雷。

### 4.3 二十野外（0-100 级，每 5 级一张，怪物 2-3 种/张）

| # | 地图 | 等级带 | 五行主题 | 生态(tsm) | # | 地图 | 等级带 | 五行主题 | 生态(tsm) |
|---|---|---|---|---|---|---|---|---|---|
| 1 | 城南郊外 | 0-5 | 土/木 | Forest | 11 | 幽篁古道 | 50-55 | 木 | Forest |
| 2 | 落霞坡 | 5-10 | 火/土 | Forest | 12 | 溶月寒潭 | 55-60 | 水 | snow |
| 3 | 青竹涧 | 10-15 | 木/水 | Forest | 13 | 烬火山麓 | 60-65 | 火 | Desert |
| 4 | 雾隐泽 | 15-20 | 水/木 | Forest | 14 | 玄冰川 | 65-70 | 水/金 | snow |
| 5 | 铁砂原 | 20-25 | 金/土 | Desert | 15 | 惊雷泽 | 70-75 | 水/无 | Forest |
| 6 | 焦木林 | 25-30 | 火/木 | Forest | 16 | 昆吾矿脉 | 75-80 | 金/火 | dongxue |
| 7 | 寒潭谷 | 30-35 | 水/土 | snow | 17 | 蚀空裂谷 | 80-85 | 无/金 | dongxue |
| 8 | 赤岩荒漠 | 35-40 | 火/金 | Desert | 18 | 无妄海滨 | 85-90 | 水/火 | Desert |
| 9 | 云梦古泽 | 40-45 | 木/水 | Forest | 19 | 天残峰 | 90-95 | 土/金 | snow |
| 10 | 断剑岭 | 45-50 | 金/土 | dongxue | 20 | 星坠之渊 | 95-100 | 五行混沌 | dongxue |

- 怪物等级=地图等级带内随机（如城南郊外 0-5 级随机）。
- 地图串联：承天城为中心枢纽，1-4 号图挂承天城；每 4-5 张野外挂一座主城（青梧 5-8、焱明 9-12、白铁 13-16、玄水 17-20），门派图从各主城传送。
- **地图不再手工布局 31 次**：MapDecorator 改为"生态布局模板"驱动——每个生态（Forest/zhucheng/snow/dongxue/Desert）做 1 套装饰模板 + 每图差异参数（地面贴图、密度、色调、点位盐值），31 张图 = 5 模板 × 参数化。

---

## 五、怪物体系设计

### 5.1 设计规则（怪物生成规范）

- **外观两极化**：小怪走"很萌很 Q"（圆润大眼二头身），头目/变异走"Q 版威武"（Q 头身比但甲胄/鬃毛/火焰等霸气元素）。每只怪 3-5 个外观关键词入库，供风格圣经模板拼提示词。
- **全怪五行**：每只怪一个 element（金木水火土/无），怪物技能继承怪物五行；同图 2-3 种怪覆盖该图五行主题。
- **三型体系**（同模板派生，不新增美术，用外观变体表现）：

| 型 | 出现率(每场暗雷) | 数值 | 奖励/掉落 | 表现 |
|---|---|---|---|---|
| 普通 | ~84% | ×1.0 | ×1.0 | 原模型 |
| 精英 | 12% | HP×1.8 攻防×1.4 | ×2.5 | 模型放大 1.25 + 金色描边/名字前缀「精英」 |
| 变异 | 4% | HP×2.5 攻防×1.7 +换五行 | ×4 +稀有材料 | 模型变色(五行色调) + 名字前缀「变异」 |

- **怪物宝宝**：每场暗雷约 2% 概率替换一只怪为"宝宝"（等级=带内最低、数值×0.3、名字带「宝宝」、模型缩小 0.6，每场最多 1 只）。**战斗胜利即获捕捉资格**（一次性结算引擎无"战斗中捕捉"回合，这是回合制一次性结算下唯一自洽的规则）→ 结算弹窗【捕捉/放弃】→ 捕捉入宠物栏。怪→宠映射（babyPetId）写进配置，每图至少 1 种怪可出宝宝。与现有灵契珠"缔约"（道具全图随机）并存，UI 文案区分"缔约/捕捉"。
- **蚀系怪**：旧"蚀影"三怪并入世界观的"蚀"，无属性，作为奇遇怪与剧情怪保留。

### 5.2 首批怪物（阶段1，1-4 号图 + 承天城郊，约 10 种）

城南郊外：灵尾竹鼠(木)/滚玉团子(土)/桃芽精(木)；落霞坡：赤羽火雉(火)/霞纹陶俑(土)；青竹涧：青竹蛇(木)/溪石蟹(水)；雾隐泽：雾灵蛙(水)/泽中藤妖(木)/蚀·迷雾残影(无,奇遇怪)。旧 10 怪数值并入对应等级带复用美术，逐批替换 Q 版新图。

---

## 六、暗雷遇敌设计

- **触发**（客户端累积、服务端裁决组成）：玩家在野外图移动时按步距累积，每走 2m 掷一次；基础概率使平均 **每 18-25m 一遇**；战斗结束后 8 秒/12m 免战窗口；60m 未遇怪保底必遇。主城/门派图无暗雷。
- **队伍规模适配**（2026-07-14 阶段4.1 平衡模拟修正）：单人(partySize=1)与单人带宠(partySize=2)共用同一敌数区间 1-3 只——**不再随 partySize 1→2 线性加敌**。原公式"敌方数量=我方人数+roll(0..2)"实测会让"带宠"净收益为负（多出1只敌人的威胁 > 一只中等资质通用宠的战力），批量模拟验证：改成共用区间后带宠版对全部6门派均胜率反超单人版（详见本文件阶段4.1 记录）。partySize≥3（多人组队，尚未实装）保留原递增区间不变，上限 5。
- **等级随机**：从该图等级带 [L, L+5) 均匀 roll，怪物按 roll 出的等级用成长公式缩放数值（放 GameFormulas 统一调平衡）。
- **明雷保留**：现有 MonsterSpawnPoint 保留用于头目/任务怪（任务链引用 groupId 不受影响），普通刷怪点从野外图移除。
- **防作弊姿态（Demo 折衷）**：客户端只上报"触发"，遇敌组成/三型 roll/宝宝 roll/奖励全部服务端裁决；服务端加最小间隔限流（<5s 拒绝）防刷。

---

## 七、奇遇系统设计（宿命 ↔ 逆命的玩法载体）

**理念**：奇遇 = "天机漏出的命隙"。宿命论下一切既定，而奇遇是命盘上的空白处——抓住它，就是一次小小的逆天改命。

### 7.1 奇遇怪物（暗雷替换型，占暗雷总量 ~3%）

| 奇遇怪 | 触发 | 玩法 | 奖励 |
|---|---|---|---|
| 灵宝童子(土) | 野外暗雷 1.2% | Q版童子背大葫芦，每回合逃跑概率递增，撑到它逃走=空手 | 高额金币+随机丹药 |
| 命星残魂(无) | 野外暗雷 1.0% | 高速高闪、会封技，击败视为"拾回一段命数" | 大额经验+逆命点 |
| 蚀·迷雾残影(无) | 特定图暗雷 0.8% | 精英级强敌，变异概率翻倍 | 稀有材料+变身卡碎片 |

### 7.2 奇遇任务（事件型，胜利结算后 ~2% 触发，自动入任务栏）

- **云游道人**：野外偶遇道人对话（战后弹出）→ 选择"求教"或"赠药"→ 求教得临时战斗 buff（3 场），赠药消耗 1 药换"道缘"计数（集 3 道缘兑换稀有丹药）。
- **宿命签**：拾获一支命签，签文指向"到 X 图击败 Y 怪 N 只"（服务端在邻近等级带随机生成）→ 完成得 **逆命点** + 经验；逆命点是奇遇专属货币，在玄水城"逆命阁"NPC 兑换奇珍（宝宝捕捉珠/时装礼盒/变身卡）。
- **残卷补天**：极低概率(0.5%)拾获《补天残卷》碎片，集齐 3 片兑换觉醒技能材料——为 50 级觉醒技铺垫。
- 奇遇任务复用 QuestDef 结构，新增"系统直发（无 giver NPC）"任务来源。

---

## 八、Q 版风格圣经（美术统一）

### 8.1 全局风格核心（所有提示词共用前缀基因）

- **画风**：`chibi cartoon game art, 2.5-head proportions, big expressive eyes, thick clean line art, soft cel shading, bright candy-like colors, rounded cute shapes, Chinese xianxia fantasy (东方仙侠) motifs`
- **统一约束**：统一 3/4 正面视角、统一顶光、统一描边粗细；negative 统一含 `realistic proportions, photorealistic, 3d render, western cartoon, text, watermark`。
- **五行色板**（贯穿角色/怪物/UI/特效）：金=鎏金×银白、木=青翠×嫩芽黄、水=靛蓝×冰青、火=赤红×琥珀橙、土=赭黄×岩褐、无=玄紫×星银。
- **类别模板**：角色立绘（Q版全身 站姿+门派武器+五行光效）/ 萌系小怪（圆润大眼）/ 威武头目（Q头身+霸气元素）/ NPC 半身 / 场景（手绘卡通俯视概念图，中式建筑）/ 图标（Q版厚涂描边）/ UI（中式卷轴木纹+五行玉饰）——每类一段固定模板，写死在 art-manifest defaults，条目只填主体差异词。

### 8.2 重生成范围

- 重写 docs/art-manifest.json 全部 70 条提示词为 Q 版模板制；新增：12 角色立绘、首批新怪、首批新场景概念图、五行/三型 UI 标记（元素图标×6、精英/变异角标）、奇遇怪立绘。
- Codex 按 manifest 分批执行（沿用既有流水线与 process_generated_art.py 后处理）；输出统一落 `client/AetherwingGodot/art/`（条目显式 output 字段）。
- 3D：角色/怪物继续用 tsm 模型映射（拥有完全商业版权），精英=放大+金色调、变异=五行染色（材质 tint，零新模型成本）。

---

## 九、技术实施方案（文件级）

**总纲**：静态数据全走 configs/*.json + ConfigDatabase fail-fast 校验，零硬编码数值。核心重构一处：把"敌方队伍=静态 groupId"泛化为"敌方队伍=运行时生成的 `SpawnedMonster(模板×等级×三型×宝宝)` 列表"，明雷/暗雷/秘境三入口共用同一结算管线。遇敌 roll/队伍生成/三型判定/捕捉资格全部服务端裁决。向后兼容红线：`MonsterGroupDef`/groupId 契约不动（明雷/秘境/掉落/任务钩子零破坏）；战报 `UnitSnapshot` 只增字段；`BattleEventType` 不加枚举值（克制标记走 Damage 事件 `Param="elem:strong|weak"`），老战报回放兼容。

### 9.1 配置表扩展（server/configs/ + 同步 client/AetherwingGodot/configs/）

**新增文件**：
- `sects.json`：6 门派 `{id, name, element(metal|wood|water|fire|earth|none), description, homeMapId, emblemAppearanceId}`
- `encounters.json`（单对象，同 monsters.json 风格）：
  - `encounter`：暗雷全局参数 `{checkIntervalMeters:8, baseChance, chanceIncrementPerMiss(伪随机保底递增), maxChance, postBattleCooldownSec, minCheckIntervalSec(服务端节流), teamSize:[{partySize,min,max}]}`
  - `ranks`：三型倍率表 `[{rank(normal 84/elite 12/variant 4 权重), statMult{hp,atk,def,spd}, rewardMult{exp,gold,drop}, namePrefix("精英·/变异·")}]`
  - `baby`：`{chance:0.02, statMult(×0.3), maxPerBattle:1, rewardMult}`
  - `adventures`：奇遇表 `[{id, weight, type(battle|quest), monsters[]|questId, rewardMult, maps[](空=全野外)}]` + `adventureChance:0.03`

**演进文件**（全部新增可选字段，JSON 缺字段自然容忍）：
- `classes.json` → **演进为 12 角色表，保留文件名与 ClassDef 类名**（新建 characters.json 会波及十余处引用，收益为负）。每条 +`sectId`、`gender`；元素由 Sects[sectId] 推导；id 规范 `char_{门派}_{m|f}`；删除旧 5 职业条目（引用清理见风险3）。
- `skills.json`：12 角色 × 首发 4 技能（classId=角色 id，`SkillController.Learn` 有精确匹配校验）。阶段1 克隆现有 33 技能改 id/名承接数值，专属技能线深化放阶段3。SkillDef 不加 element（克制跟随施放者元素）。
- `monsters.json`：MonsterDef +`element`（必填强校验）、+`babyPetId?`（怪→宠映射）、+`drops[]`（单怪掉落，暗雷动态队伍用；GroupDef.Drops 保留服务明雷/秘境）；Level 语义=基准等级（缩放锚点）。
- `maps.json`：MapDef +`mapType(field|city|sect)`、+`biome`（生态主题，驱动地面/背景/装饰模板）、+`encounter?:{enabled, monsters[2-3], levelMin, levelMax, chanceMult?}`；monsterSpawns 保留（明雷并存）。
- `pets.json`：+`element`（默认 none）。`quests.json`：+`trigger?`（"adventure"=奇遇任务，不进 NPC 可接列表，只能奇遇发放）。

**`ConfigDefs.cs`/`ConfigDatabase.cs`**：新增 SectDef/EncountersFile 等定义类 + Sects/Encounters 加载；Validate 增量校验：怪物 element 合法+babyPetId/drops 引用存在、地图 encounter 引用存在且仅 field 可开、ranks 恰含三型、adventure 引用的 quest 必须 trigger=adventure、**每门派恰好一男一女**（角色生成规范的机器兜底）。

### 9.2 服务端

- **新 `Aetherwing.Core/Battle/ElementSystem.cs`**：`enum Element{None,Metal,Wood,Water,Fire,Earth}` + 克制环单点定义（金→木→土→水→火→金）+ `Multiplier(atk,def)`→1.2/0.8/1.0。
- `BattleUnit.cs` +`Element/Rank(Normal|Elite|Variant|Baby)/Level`，`ToSnapshot()` 带出；`BattleModels.cs` UnitSnapshot 同步加字段。
- `DamageCalculator.Calculate`：浮动前插 `raw *= ElementSystem.Multiplier(...)`，DamageResult +ElementRelation；`SkillExecutor.ApplyDamageHit` 把 relation 写入 Damage 事件 Param（客户端飘"克制!"）。
- `GameFormulas.cs` 新增：`MonsterStatsAtLevel(def, level)`（以 def.Level 为锚，Δ 每级 hp+10%/atk+8%/def+6%/spd+4%，Max(1,..)）、`MonsterRewardAtLevel`（×(1+0.08Δ)）、`RollEncounterTeamSize`、`RollRank`。
- **`BattleService.cs` 管线重构**：新 `record SpawnedMonster(Def, Level, Rank, IsBaby)`；新 `BuildMonsterTeamFromSpawns`（缩放→倍率→注入 Element/Rank/Level→Name=前缀拼接）；旧 `BuildMonsterTeam(ids)` 保留为薄包装（秘境 DungeonService 零改动）；抽取通用 `ResolveBattleAsync(db, character, enemies, groupDrops?, label)`——奖励按**实际生成单位**求和×rankMult、暗雷掉落按单怪 drops×dropMult 独立 roll（沿用 report.Seed 可复现范式）、kill 任务钩子对暗雷天然生效、胜利且有宝宝→写 PendingCapture→填 CaptureOffer。
- **新 `EncounterController` + `EncounterService`**（不复用 battle/start——暗雷无 groupId，且判定+开战必须服务端原子完成防"丢弃不利判定"）：
  - `POST /api/encounter/step {characterId,x,z,steps}` → `{triggered, kind(battle|adventure_battle|adventure_quest|null), battle?, quest?}`（顺手更新坐标省一次 map/move）。
  - 服务端裁决：mapType==field 且 encounter.enabled；IMemoryCache 记录每角色判定/战斗时间做节流（Demo 防作弊折衷：不模拟位置，作弊上限=多遇怪刷级被节流钳死，正式版再上位置采样）；伪随机保底 miss 计数；命中→先 roll 奇遇（battle 型按 adventure.monsters 组队×rewardMult；quest 型走 QuestLogic 新增 `AcceptQuestInternalAsync`）→否则常规：teamSize roll（partySize=1+出战宠）→逐只 roll 等级[levelMin,levelMax]→逐只 roll 三型→宝宝 roll（≤maxPerBattle 且 babyPetId!=null）→ ResolveBattleAsync。
- **捕捉**：新实体 `PendingCapture{Id,CharacterId,PetDefId,MonsterDefId,CreatedAt,ClaimedAt?}`（DB 表，本次反正删库）；`BattleResultDto +CaptureOfferDto?`；新 `POST /api/battle/capture` →校验→`PetLogic.CreatePet`（复用资质/成长 roll）→返回 PetDto。
- 杂项：SeedData/smoke-test.ps1 改新角色 id；Program.cs 注册 EncounterService+AddMemoryCache。

### 9.3 客户端（client/AetherwingGodot）

- **新 `scripts/Map/EncounterTracker.cs`**（Node，仅 encounter.enabled 图挂载）：帧间位置差累积≥8m 且冷却结束→`GameApi.EncounterStep`→triggered 则 `PlayerController.CancelMove()`（新增：清 _moving/_onArrive）→复用战斗进入链（把 `MonsterSpawnPoint.Engage` 后半段抽成静态 `BattleFlow.EnterServerBattle` 供两处复用）；_busy 防重入+try/catch 包 async void（失败 Toast 解锁，防卡死整图交互）。
- `GameApi.cs`/`Dtos.cs`：+EncounterStep/CaptureBaby；BattleResult+captureOffer；ReportUnit+element/rank/level（Newtonsoft 缺字段容忍）。
- **`CharacterSelectPanel.cs` 数据驱动改造**：删硬编码 5 职业按钮→ConfigLoader 新增 Sects→6 门派按钮（五行配色）→选派后展示男/女两张角色卡（立绘+命途+人设一句话）。ConfigLoader 同步加 sectId/gender/element/mapType/biome/encounter 字段。
- **地图规模化**：新 `scripts/Map/BiomeLibrary.cs`（biome→地面贴图/背景/色调表，消灭 MapBootstrap 按 mapId 的 switch 硬编码）；`MapDecorator` 增加**生态模板+确定性散布**管线——新 `configs/decor_templates.json` 每 biome 一套 `{anchors[](地标), scatter[](散布规则)}`，以 mapId 哈希为种子生成确定性布局（每次进图一致），避让 NPC/怪点/传送门 3m；现有 3 图手工数组保留为精修覆盖。**新增一张野外图的成本 ≈ maps.json 一条配置**。
- **三型/宝宝表现**（BattleUnitView）：精英=Scale×1.25+金色名字；变异=Scale×1.15+材质乘色（tsm Unshaded 直接乘色，2D 立绘 Modulate）；宝宝=Scale×0.6；名字前缀服务端已拼好零逻辑。元素先用名字文本徽标`[金]`（阶段3换图标）；Damage Param==elem:strong 时飘橙色"克制!"。
- **捕捉弹窗**：BattleDirector.Finish 前查 captureOffer→UiFactory 确认框【捕捉/放弃】→CaptureBaby→Toast。
- **配置同步脚本 `sync-configs.ps1`**（robocopy server/configs → client configs），每次改配置必跑。

### 9.4 美术管线（阶段3 执行，阶段1 定稿风格圣经）

新 `docs/art-style-bible.md`（§八的风格圣经落文档）→ 重写 `docs/art-manifest.json` v2：全部 70 条换 Q 版模板前缀 + 新增（12 角色立绘、首批怪物、门派徽记×6、五行图标×6、精英/变异角标、新场景概念图、biome 地面贴图），条目显式 `output` 指向 `client/AetherwingGodot/art/`；同步更新 Codex-Art-Prompts.md 过时的"58条"核对表→Codex 分批执行；三型不需要单独出图（运行时缩放/染色）。3D 继续 tsm 映射（新角色/怪需过 ModelLineupTest/MonsterShowcaseTest 认脸质检再入映射表）。

---

## 十、阶段划分与验收

### 阶段1（本次会话落地）：核心系统 + 打样
- 全部 schema+Validate；ElementSystem/BattleUnit/DamageCalculator/GameFormulas/BattleService 重构/EncounterService/捕捉 API/PendingCapture；客户端 EncounterTracker/选角面板/三型表现/捕捉弹窗/BiomeLibrary+模板管线打样。
- 配置内容：12 角色（技能克隆承接旧数值）、现有 10 怪补 element/drops/babyPetId、3 张现有图补新字段、**新增野外图 2 张**（城南郊外+落霞坡，验证模板管线）、风格圣经文档定稿。
- **验收**：`dotnet run --project Aetherwing.Tests` 新增 ElementSystemTests（克制矩阵全查）/GameFormulasTests（缩放单调+负Δ边界）/EncounterTests（三型权重分布、baby≤1、队伍规模区间）/BattleServiceTests（奖励=实际单位求和）；smoke-test.ps1 扩展（新角色建角→循环 encounter/step 至 triggered→战报含 element/rank→capture 全流程）；截图验收（12 角色选角面板、EncounterScreenshotTest 精英染色+克制飘字、新图 MapScreenshotTest）。

### 阶段2：31 图全量 + 奇遇内容 + 明雷三型
20 野外+5 主城+6 门派的 maps/npcs/monsters/quests 内容全量填表；decor_templates 扩全 biome；传送门连通；明雷 rank roll 开关开启；奇遇怪/奇遇任务落表（云游道人/宿命签/残卷补天）。
**验收**：Validate 全绿=内容合格线；新 AllMapsScreenshotTest 循环 31 图批量截图；冒烟跨图传送链。

### 阶段3：Q 版美术全量重生成 + 技能线深化
art-manifest v2 全量重写→Codex 分批出图→接入；12 角色专属技能线（每人 6-8 技能：门派共通 3+专属 3+觉醒 1）。
**验收**：manifest 校验脚本、lineup 批量截图、技能面板截图。

### 阶段4（可选收尾）：平衡与健壮性
批量战斗模拟统计调平衡（各门派×等级带胜率/回合数）；防作弊位置采样；EnsureCreated→EF Migrations；宝宝养成扩展。

---

## 十一、风险与坑（执行时必读）

1. **EnsureCreated 删库**：PendingCapture 新表→必须删 server/aetherwing.db 重建（demo 数据丢失，SeedData 自动重种）；阶段1 实体改动一次做完避免反复删库。
2. **Validate fail-fast**：配置与 ConfigDefs 必须同批改完，提交前必跑 Tests（TestConfig 加载真实配置即冒烟）。
3. **旧 5 职业引用残留**：删条目前全局 grep `warrior|mage|priest|assassin|summoner`——SeedData、smoke-test.ps1、CharacterSelectPanel 默认值、SkillController.Learn 精确匹配、截图测试硬编码、CharacterModels 模型映射、pets.json skillPool。
4. **战报兼容**：只增 UnitSnapshot 字段、不加 BattleEventType 枚举、不改字段名。
5. **等级缩放×MaxTurns=30 超时判负**：倍率保守起步+Tests 加"标称等级打本图暗雷平均回合<25"断言，必要时 MaxTurns 提 40（回放无上限假设，安全）。
6. **暗雷与点击交互重入**：途中触发必须 CancelMove 清回调；全局战斗迁移旗标防 MonsterSpawnPoint 与 Tracker 双开；战后 EnterMap 重建时 Tracker 重置冷却。
7. **双份 configs 漂移**：症状隐蔽（暗雷不触发/面板空白），sync-configs.ps1 纳入流程。
8. **遇敌手感**：伪随机递增+免战窗全部进 encounters.json 可调参，不写死。
9. **async void 异常黑洞**：Engage/Tracker/捕捉链路必须 try/catch+Toast，否则 _busy 卡死（历史 bug 模式）。
10. **美术前缀路由**：12 角色沿用 `app_class_` 前缀则 SpriteLoader 零改动；门派徽记等新类别需同步 SpriteLoader 映射。
11. **本机代理**：联网 dotnet/下载前设 HTTP(S)_PROXY（cerebrum 既有约定）；本地构建全缓存无需联网。

---

## 十二、执行流程约定

- 每阶段完成：跑单测+冒烟+截图三件套；更新 .wolf/memory.md、cerebrum.md、anatomy.md；bug 入 buglog.json。
- 设计内容（§二~§八）在阶段1 同时落成 `docs/GDD-NiMing-Design.md`（逆命篇设计文档）+ `docs/character-authoring.md`（角色生成规范）+ `docs/art-style-bible.md`（风格圣经），作为后续会话逐批填内容的唯一真源。
- **重启/新会话接续方法**：说「继续逆命重构」即可——新会话按 CLAUDE.md 协议读 .wolf/cerebrum.md（有本计划的决策记录与文档指针）→ 打开本文件看「进度总览」→ 从第一个未勾选项继续。
