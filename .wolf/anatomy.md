# anatomy.md

> Auto-maintained by OpenWolf. Last scanned: 2026-08-04T22:42:01.549Z
> Files: 335 tracked | Anatomy hits: 0 | Misses: 0

## ./

- `.gitignore` — Git ignore rules (~117 tok)
- `CLAUDE.md` — OpenWolf (~57 tok)
- `README.md` — Project documentation (~456 tok)

## .claude/

- `settings.json` (~441 tok)

## .claude/rules/

- `openwolf.md` (~313 tok)

## .wolf/

- `anatomy.md` — OpenWolf 文件索引与阅读预算。 (~6400 tok)
- `buglog.json` — 项目错误与修复记录，按 bug-NNN 递增。 (~1500 tok)
- `cerebrum.md` — 项目长期记忆：用户偏好、关键学习、不要重复、决策日志。 (~1000 tok)
- `memory.md` — 会话动作流水记录。 (~1200 tok)
- `OPENWOLF.md` — OpenWolf 会话协议：读 anatomy/cerebrum、动作后写 memory、错误写 buglog。 (~1163 tok)
- `process_generated_art.py` — Codex 生图后处理脚本：取最新 generated_images 文件，按透明/黑底/JPG 模式规整尺寸并保存到 Assets/Art。 (~1100 tok)

## C:/Users/slu5szh/.claude/plans/

- `godot-3d-q-1-20-5-6-0-5-0-5-2-3-2-5-3-q-moonlit-crayon.md` — 《星羽幻穹》逆命重构计划 — Q版风格统一 + 六派五行 + 31图 + 暗雷奇遇 (~3982 tok)
- `shimmering-noodling-parnas.md` — 地图美化：给"city"生态地图补上中国园林的唯美感 (~1880 tok)

## C:/Users/slu5szh/AppData/Local/Temp/claude/D--Projects-MHQT/27d862d8-a649-4560-bc71-81f56f096138/scratchpad/

- `copy_biomes.ps1` — 从 tianshumijing MapRes 拷贝 snow/dongxue/Desert 精选装饰子集到 tsm_placeholder (~902 tok)

## C:/Users/slu5szh/AppData/Local/Temp/claude/D--Projects-MHQT/6d77e7c8-2160-4dfd-8756-75c09cc464cc/scratchpad/

- `add_jinwujing_manifest.py` — 给二长老·金无竟新增 art-manifest 条目（沿用 chibi2 人物前缀），并生成独立出图批次。 (~779 tok)
- `add_sanqian_manifest.py` — 给三钱/叶青萝新增 art-manifest 条目（沿用 chibi2 人物前缀），并生成独立出图批次。 (~940 tok)
- `append_bug177.py` — -*- coding: utf-8 -*- (~422 tok)
- `append_bug178_wal.py` — -*- coding: utf-8 -*- (~298 tok)
- `append_bug178.py` — -*- coding: utf-8 -*- (~279 tok)
- `append_bug180.py` — -*- coding: utf-8 -*- (~325 tok)
- `append_bug181.py` — -*- coding: utf-8 -*- (~625 tok)
- `append_bug183.py` — -*- coding: utf-8 -*- (~314 tok)
- `append_bug184.py` — -*- coding: utf-8 -*- (~397 tok)
- `append_bugs.py` — -*- coding: utf-8 -*- (~564 tok)
- `build_environment_manifest.py` — -*- coding: utf-8 -*- (~4229 tok)
- `codex_chibi2_prompt.txt` (~162 tok)
- `codex_env_prompt_template.txt` (~152 tok)
- `codex_fashion2_prompt.txt` (~155 tok)
- `codex_jinwujing_prompt.txt` (~173 tok)
- `codex_monsterfix_prompt.txt` (~158 tok)
- `codex_sanqian_prompt.txt` (~172 tok)
- `contact_sheet.py` — 把 22 张 final 拼成质检大图（中灰底显示透明区域，6 列）。 (~322 tok)
- `count_decor_models.py` — -*- coding: utf-8 -*- (~401 tok)
- `despeckle_chunzhique.py` — 春枝雀残渣清理：棋盘格清完后，把'被透明区包围的中性亮色孤岛/格线'迭代清掉。 (~320 tok)
- `env_sheet.py` — 把108张场景装饰拼成多张质检大图（按biome分开，中灰底，8列）。 (~482 tok)
- `finalize_chibi2_v2.py` — chibi2 后处理 v2：从 staging 重新落位。 (~798 tok)
- `finalize_chibi2.py` — chibi2 批次后处理：staging → (已带alpha则直接规整 / 不透明则抠底) → 规整到目标尺寸 → final。 (~680 tok)
- `finalize_environment.py` — 地图装饰物108张后处理：纯灰实底 -> 边界泛洪转alpha -> 规整落位 -> 复检。 (~654 tok)
- `finalize_fashion2.py` — 时装批次后处理：纯灰实底 → 小阈值边界泛洪转 alpha → 规整落位 → 复检。 (~481 tok)
- `finalize_fix2.py` — 处理重生成的 2 张纯灰底图：小阈值边界泛洪 → 规整 → final，并复检。 (~500 tok)
- `finalize_jinwujing.py` — -*- coding: utf-8 -*- (~518 tok)
- `finalize_monsterfix.py` — 怪物修复批次后处理：纯灰实底 → 边界泛洪转 alpha → 规整落位 → 复检。 (~552 tok)
- `finalize_sanqian.py` — -*- coding: utf-8 -*- (~517 tok)
- `find_metal_mobs.py` — -*- coding: utf-8 -*- (~154 tok)
- `fix_checker_pockets.py` — 棋盘格假透明精准清除：中性灰双色带 + 错位配对检测（真棋盘格才会 A/B 交替出现）， (~668 tok)
- `make_env_prompts.py` — -*- coding: utf-8 -*- (~153 tok)
- `make_env_prompts2.py` — -*- coding: utf-8 -*- (~307 tok)
- `make_fix_batch.py` — 生成 2 张问题图的重生成批次：提示词追加纯灰实底要求，staging 落到 _fix 子目录。 (~318 tok)
- `make_probe_batch.py` — -*- coding: utf-8 -*- (~198 tok)
- `monster_sheet.py` — 把 23 张怪物拼成质检大图（中灰底，5 列）。 (~359 tok)
- `run_codex_chibi2.cmd` (~79 tok)
- `run_codex_fashion2.cmd` (~81 tok)
- `run_codex_monsterfix.cmd` (~83 tok)
- `update_manifest_chibi2.py` — chibi2 风格升级：改写 art-manifest.json 中 Classes/Npcs/Morphs 的提示词，并抽出本批次执行清单。 (~832 tok)
- `update_manifest_fashion2.py` — 时装 chibi2 风格升级：换新前缀 + 简化主体描述(去纱幔/流苏) + 纯灰实底(吸取bug-177教训)。 (~872 tok)
- `update_manifest_monster_fix.py` — 怪物质检后定点重出：23张里11张到位(taoyajing系新怪批次)保留不动， (~1713 tok)
- `verify_alpha.py` — 校验 chibi2 全部 final：尺寸正确 + 四角透明 + 中心不透明（防假棋盘格背景）。 (~288 tok)

## C:/Users/slu5szh/AppData/Local/Temp/claude/D--Projects-MHQT/995d8729-a3d0-48a1-ac9c-016a167dc4f2/scratchpad/

- `analyze.py` — mstats, cstats (~751 tok)
- `apply_final.py` — Apply the calibrated hp/attack values in place, preserving the file's one-line-per-monster (~655 tok)
- `compare.py` — parse, avg_runs (~625 tok)
- `log_bug.py` (~491 tok)
- `sim.ps1` — Run the balance sim and print both per-map tables (solo + with-pet) compactly. (~177 tok)
- `tune.py` — Apply per-map monster stat multipliers to monsters.json, always from a pristine backup. (~560 tok)

## C:/Users/slu5szh/AppData/Local/Temp/claude/D--Projects-MHQT/a09ac8d8-2460-4565-a3e5-e22653c7bd6d/scratchpad/

- `append_bug199.js` — Declares fs (~302 tok)
- `append_bug200.js` — Declares fs (~304 tok)
- `append_bug201.js` — Declares fs (~336 tok)
- `append_bug202.js` — Declares fs (~404 tok)
- `codex_chaos_token_prompt.txt` (~286 tok)
- `codex_ground_cave_prompt.txt` (~326 tok)
- `codex_ground_desert_prompt.txt` (~325 tok)
- `codex_ground_grass_prompt.txt` (~325 tok)
- `codex_ground_grass2_prompt.txt` (~326 tok)
- `codex_ground_snow_prompt.txt` (~325 tok)
- `codex_ground_stone_prompt.txt` (~336 tok)
- `codex_items_wuxingmen_prompt.txt` (~288 tok)
- `codex_redmist_prompt.txt` (~275 tok)
- `codex_shenmosuo_prompt.txt` (~271 tok)
- `codex_zhucheng2_prompt.txt` (~312 tok)
- `contact_sheet_items.py` (~211 tok)
- `finalize_chaos_token.py` (~313 tok)
- `finalize_items_wuxingmen.py` (~334 tok)
- `finalize_redmist.py` (~399 tok)
- `finalize_shenmosuo.py` (~300 tok)
- `finalize_zhucheng2.py` (~422 tok)
- `tile_preview.py` (~146 tok)

## C:/Users/slu5szh/AppData/Local/Temp/claude/D--Projects-MHQT/b6eada0c-a7f6-483b-a4d6-3105990d00e7/scratchpad/

- `restore_tsm.py` — 恢复 tsm 装饰素材：按旧布局清单拷 FBX，并从 FBX 二进制抠贴图引用、查全局索引拷贝到同目录 (~876 tok)
- `splice_tables.py` — 把 MapDecorator 的 KayKit 布局表整块替换回 tsm 旧表 (~172 tok)
- `tsm_tables.txt` — (模型文件名不含扩展, x, z, 目标最大尺寸, y旋转角) (~1620 tok)

## C:/Users/slu5szh/AppData/Local/Temp/claude/D--Projects-MHQT/ff231f27-be4d-4a11-8855-215668c0ef11/scratchpad/

- `ceiling.py` — 每个角色在各等级段的『单次行动有效威力上限』。 (~740 tok)
- `compare.py` — 对比基线与最终配置：多次运行取均值消噪。 (~791 tok)
- `kits.py` (~390 tok)
- `log_bug210.py` (~406 tok)
- `log_bugs.py` (~1136 tok)

## client/AetherwingClient/Assets/Art/

- `Classes/` — 职业全身立绘 PNG，5 个。 (~0 tok)
- `Items/` — 道具图标 PNG，15 个。 (~0 tok)
- `Monsters/` — 怪物与召唤物图标 PNG，11 个。 (~0 tok)
- `Morphs/` — 变身全身立绘 PNG，3 个。 (~0 tok)
- `Npcs/` — NPC 半身头像 PNG，7 个。 (~0 tok)
- `Pets/` — 飞宠 Q 版图标 PNG，5 个。 (~0 tok)
- `Scenes/` — 场景概念图 JPG，4 个。 (~0 tok)
- `UI/` — Logo 与技能框 PNG，2 个。 (~0 tok)
- `Vfx/` — 黑底 additive 特效贴图 PNG，6 个。 (~0 tok)

## client/AetherwingClient/Assets/Scripts/Battle/

- `BattleDirector.cs` — 战报回放器：把服务端 BattleReport 逐 Action / 逐 Event 播放成画面。 场景里只需要一个空物体挂本组件，单位与UI全部程序化生成。 (~1886 tok)
- `BattleHud.cs` — 战斗HUD：回合横幅、技能横幅、连击计数、暴击闪屏、结算面板。全程序化UI。 (~2004 tok)
- `BattleModels.cs` — 地图场景与战斗场景之间传递数据的静态信箱。 (~412 tok)
- `BattleSceneBootstrap.cs` — Battle 场景唯一入口：战斗相机 + 地台 + BattleDirector。 (~443 tok)
- `BattleUnitView.cs` — 战斗单位表现：按 appearanceId 加载的世界空间 Sprite 立绘（公告板）+ 头顶血条 + 飘字挂点。 美术经 SpriteLoader 加载，单位/血条仍全程序化生成；换美术只需替换 (~2064 tok)
- `DamagePopup.cs` — 世界空间伤害/治疗/状态飘字：上飘渐隐，暴击放大变色。 (~751 tok)
- `VfxPlayer.cs` — 战斗技能特效：在世界坐标生成一个 additive Sprite，做放大 + 淡出后销毁。 注意：skills.json 里的 vfx 字段有 30+ 种，但实际美术只有 6 张特效贴图 (vfx_s (~989 tok)

## client/AetherwingClient/Assets/Scripts/Core/

- `EventBus.cs` — 轻量事件总线：UI 与逻辑解耦。 (~266 tok)
- `GameManager.cs` — 全局状态机 + 会话持有者。挂在 Login 场景的常驻对象上。 (~464 tok)
- `LoginBootstrap.cs` — Login 场景唯一入口：创建 GameManager 常驻对象 + 登录UI + 背景。 (~189 tok)

## client/AetherwingClient/Assets/Scripts/Data/

- `ConfigLoader.cs` — 启动时从 StreamingAssets/configs 加载配置表（与服务端同一份 JSON）。 (~1509 tok)
- `PlayerSession.cs` — 当前登录会话的数据缓存。所有 UI 从这里读，刷新方法负责拉取并广播事件。 (~562 tok)
- `SpriteLoader.cs` — 按 appearanceId / itemDefId 从 Assets/Art 加载正式美术 Sprite。 命名规则(见 docs/art-manifest.json): 文件名 = 配置表 app (~1662 tok)

## client/AetherwingClient/Assets/Scripts/Editor/

- `SceneBuilder.cs` — 一键生成全部场景并加入 Build Settings。 菜单: Aetherwing → Build All Scenes 每个场景只放一个 Bootstrap 空物体，其余内容全部运行时程序化生成。 (~581 tok)

## client/AetherwingClient/Assets/Scripts/Map/

- `MapBootstrap.cs` — 地图场景唯一入口：按配置表程序化搭建整张地图—— 地面、NPC、怪点、传送门、玩家、相机、HUD、NavMesh。 场景文件里只需要一个挂着本组件的空物体（由 SceneBuilder 生成）。 (~2383 tok)
- `MonsterSpawnPoint.cs` — 野外怪点：点击发起战斗，服务端结算后进入战斗场景回放。 (~308 tok)
- `NpcInteractable.cs` — NPC 交互：对话 → 任务接取/提交。由 SceneBuilder/MapBootstrap 程序化创建。 (~591 tok)
- `PlayerController.cs` — 点击寻路控制器。左键点地面移动，点NPC/怪/传送门交互。 (~1135 tok)
- `PortalPoint.cs` — 地图间传送门。 (~142 tok)

## client/AetherwingClient/Assets/Scripts/Network/

- `ApiClient.cs` — 让 UnityWebRequest 支持 await。 (~908 tok)
- `Dtos.cs` — Class: LoginResult (~839 tok)
- `GameApi.cs` — 每个后端模块一组静态封装，路径与服务端 Controller 一一对应。 (~1377 tok)

## client/AetherwingClient/Assets/Scripts/UI/

- `CharacterSelectPanel.cs` — 角色选择 + 创建。 (~1188 tok)
- `DialoguePanel.cs` — 底部对话框：逐句显示NPC台词，最后一句后触发回调（接任务/交任务）。 (~593 tok)
- `InventoryPanel.cs` — 背包面板：物品列表 + 使用/丢弃。 (~1256 tok)
- `LoginPanel.cs` — 登录/注册界面。挂在 Login 场景的 LoginBootstrap 上自动创建。 (~677 tok)
- `PetPanel.cs` — 宠物面板：列表、出战切换、资质/成长展示、喂养。 (~1355 tok)
- `QuestPanel.cs` — 任务面板：进行中/可提交/已完成列表。 (~859 tok)
- `ToastPanel.cs` — 右上角滚动提示（任务进度、获得物品等）。 (~521 tok)
- `UiFactory.cs` — 程序化 UGUI 构建工具。Demo 期全部 UI 用代码搭，替换美术时再转 Prefab。 (~1353 tok)
- `WorldHud.cs` — 地图场景常驻HUD：角色信息、任务追踪、功能按钮（背包/宠物/任务/变身/骑乘）。 (~1663 tok)

## client/AetherwingClient/Packages/

- `manifest.json` (~211 tok)

## client/AetherwingGodot/

- `AetherwingGodot.sln` (~307 tok)
- `export_presets.cfg` (~323 tok)
- `export-demo.ps1` — 打包《星羽幻穹》(Aetherwing) Godot 客户端为独立 Windows .exe (~391 tok)
- `MIGRATION_PROGRESS.md` — Unity → Godot 迁移进度 (~1584 tok)
- `run-demo.ps1` — 一键运行《星羽幻穹》(Aetherwing) Godot 客户端 Demo (~391 tok)

## client/AetherwingGodot/art/

- `Fashions/` — 时装全身立绘 PNG，3 个；文件名匹配 `app_fashion_*`，供 Godot `SpriteLoader` 按 appearanceId 自动加载。 (~0 tok)
- `ground/` — 原创地图地面贴图 PNG，3 个；`ground_grass/grass2/stone` 由 `MapDecorator.LoadTexture` 优先加载。 (~0 tok)
- `ui_skin/` — 原创 Godot UI 皮肤 PNG，6 个；面板、按钮、页签由 `UiFactory.LoadSkinTex` 优先加载。 (~0 tok)

## client/AetherwingGodot/art/tsm_placeholder/

- `README.md` — Project documentation (~201 tok)

## client/AetherwingGodot/scenes/

- `AllMapsScreenshotTest.tscn` (~66 tok)
- `AppearanceRefreshTest.tscn` (~68 tok)
- `BattleScreenshotTest.tscn` (~67 tok)
- `CharPackShowcaseTest.tscn` (~66 tok)
- `CharSelectScreenshotTest.tscn` (~70 tok)
- `CharShowcaseTest.tscn` (~65 tok)
- `DecorLineupTest.tscn` (~65 tok)
- `DungeonScreenshotTest.tscn` (~68 tok)
- `EmptyStateShotTest.tscn` (~70 tok)
- `EncounterScreenshotTest.tscn` (~67 tok)
- `FashionScreenshotTest.tscn` (~68 tok)
- `InteractiveBattleShotTest.tscn` (~71 tok)
- `MapScreenshotTest.tscn` (~63 tok)
- `ModelLineupTest.tscn` (~62 tok)
- `MonsterShowcaseTest.tscn` (~67 tok)
- `PanelsScreenshotTest.tscn` (~67 tok)
- `PetEvolveScreenshotTest.tscn` (~71 tok)
- `Player3DWalkTest.tscn` (~64 tok)
- `PropShowcaseTest.tscn` (~65 tok)
- `ResultScreenshotTest.tscn` (~67 tok)
- `SkillPanelScreenshotTest.tscn` (~68 tok)
- `TsmCharTest.tscn` (~60 tok)
- `UiShowcaseTest.tscn` (~61 tok)

## client/AetherwingGodot/scripts/Battle/

- `BattleDirector.cs` — 战报回放器（对应 Unity 版 BattleDirector）：把服务端 BattleReport 逐 Action / 逐 Event 播成画面。 Unity 协程 → Godot async/a (~6657 tok)
- `BattleFlow.cs` — 战斗进入链（明雷 MonsterSpawnPoint 与暗雷 EncounterTracker 共用）： 任务进度 Toast → GameManager.EnterBattle 回放 → 战后刷新会 (~567 tok)
- `BattleHud.cs` — 战斗HUD（对应 Unity 版 BattleHud）：回合横幅、技能横幅、连击计数、暴击闪屏、 指令栏（普攻/技能/道具/逃跑/自动）+ 道具二级选择面板、结算面板（胜利/战败/脱离）。 (~4105 tok)
- `BattleModels.cs` — 五行（metal|wood|water|fire|earth|none），老战报为空。 (~590 tok)
- `BattleSceneBootstrap.cs` — 战斗场景入口（对应 Unity 版 BattleSceneBootstrap）：战斗相机 + 地台 + 背景 + BattleDirector。 2026-08-04 视觉翻新（用户反馈"绿色草地打怪 (~2642 tok)
- `BattleUnitView.cs` — 战斗单位表现（对应 Unity 版 BattleUnitView）： 职业/蚀影系怪物 → tsm 3D 模型（stand 待机 + att01 攻击 + atted 受击 + dead 死亡）， 其 (~4313 tok)
- `DamagePopup.cs` — 世界空间伤害/治疗/状态飘字（对应 Unity 版 DamagePopup）：上飘渐隐，暴击放大变色。 (~575 tok)
- `VfxPlayer.cs` — 战斗技能特效（对应 Unity 版 VfxPlayer）：在世界坐标生成一个 additive 四边形，放大+淡出后销毁。 Godot 用 MeshInstance3D(QuadMesh) + Sta (~949 tok)

## client/AetherwingGodot/scripts/Core/

- `GameManager.cs` — 全局状态机 + 会话持有者（Godot autoload 单例，对应 Unity 版 GameManager）。 在 project.godot 的 [autoload] 注册为 "GameManag (~977 tok)

## client/AetherwingGodot/scripts/Data/

- `CharacterModels.cs` — 3D 角色模型加载。主管线 = tsm 角色（art/tsm_placeholder/chars，用户拥有完全商业版权）： 基础 FBX + fbm 贴图回填 + stand/run 动画库挂载（动画 (~2896 tok)
- `ConfigLoader.cs` — field | city | sect（缺省按 field，但不开暗雷）。 (~2239 tok)
- `SpriteLoader.cs` — 按 appearanceId / itemDefId 从 res://art 加载正式美术 Texture2D（对应 Unity 版 SpriteLoader）。 命名规则(见 docs/art-ma (~1451 tok)

## client/AetherwingGodot/scripts/Map/

- `BiomeLibrary.cs` — 生态外观表：biome → 地面贴图/回退色/远景幕布。 消灭 MapBootstrap 按 mapId 的 switch 硬编码——新增一张野外图的成本 ≈ maps.json 一条配置。 (~738 tok)
- `CameraRig.cs` — 45° 俯视跟随相机（对应 Unity 版 CameraFollow）。 平滑跟随 target，并始终看向其稍上方。 (~207 tok)
- `EncounterTracker.cs` — 暗雷步距追踪器（仅 mapType=field 且 encounter.enabled 的地图挂载，MapBootstrap 创建）。 客户端只累积移动距离并上报"判定点"；触发概率/队伍组成/三型/ (~946 tok)
- `MapBootstrap.cs` — 地图场景唯一入口（对应 Unity 版 MapBootstrap）：按配置表程序化搭建整张地图—— 地面、NPC、怪点、传送门、玩家、相机、HUD。挂在 GameManager.EnterMap 创建 (~3392 tok)
- `MapDecorator.cs` — 地图装饰摆放器。装饰来源两套管线，Place() 里按优先级选择： ① 2.5D Q 版贴图 → art/environment_q（跟角色/NPC 同一套 SpriteLoader.CreateWo (~6218 tok)
- `MonsterSpawnPoint.cs` — 野外怪点（明雷）：点击发起战斗，服务端结算后进入战斗场景回放（对应 Unity 版 MonsterSpawnPoint）。 战斗进入链与暗雷共用 BattleFlow（全局旗标防双开）。 (~333 tok)
- `NpcInteractable.cs` — NPC 交互：对话 → 任务接取/提交（对应 Unity 版 NpcInteractable）。 本身是 StaticBody3D，点击射线直接命中即触发 Interact()。 (~631 tok)
- `PlayerController.cs` — 点击寻路控制器（对应 Unity 版 PlayerController）。左键点地面移动，点 NPC/怪/传送门交互。 地图为平坦无障碍地面，故用直线移动替代 NavMesh（Godot 适配：更稳、 (~1861 tok)
- `PortalPoint.cs` — 地图间传送门（对应 Unity 版 PortalPoint）。 (~188 tok)
- `ToonStyle.cs` — 3D 场景卡通化：给现有 3D 环境模型（KayKit/tsm 装饰、建筑、地形）加背面挤出描边 + 全局提高饱和度/对比度，让写实质感的低模场景在观感上向 Q 版角色靠拢。 不重新出图、不换材质管线 (~992 tok)

## client/AetherwingGodot/scripts/Network/

- `Dtos.cs` — 服务端解析后的当前显示外观：有效变身 > 时装 > 职业。 (~1896 tok)
- `GameApi.cs` — 每个后端模块一组静态封装，路径与服务端 Controller 一一对应。（从 Unity 版平移） (~2095 tok)

## client/AetherwingGodot/scripts/Tests/

- `_ApiProbe.cs` — Class: ApiProbe (~86 tok)
- `AllMapsScreenshotTest.cs` — 阶段2 批量截图验收：登录后循环 maps.json 全部地图，逐张在本节点下搭建 → 1.2 秒 → 截图 → 拆除 → 下一张。产物 user://allmaps/{mapId}.png（拼图后人 (~803 tok)
- `AppearanceRefreshTest.cs` — 外观即时刷新验收：登录建图（战士立绘）→ 1 秒后用变身卡 + RefreshCharacter （触发 CharacterChanged → MapBootstrap 重建立绘为焰尾灵狐）→ 再 1 (~736 tok)
- `BattleScreenshotTest.cs` — 阶段4 截图验收：真连后端 login→选角→StartBattle 取真实战报→在本节点下直接建战斗场景回放， 1.6 秒(回放进行中)截图，供 AI 读图确认单位/血条/名字/技能横幅/飘字/特效 (~868 tok)
- `CharPackShowcaseTest.cs` — KayKit CC0 角色包验证：5 个 GLB 排开、各播一个动画，打印 Knight 的完整动画名清单， 1.5 秒后截图 user://charpack_shot.png（动画中间帧 ≠ T-p (~846 tok)
- `CharSelectScreenshotTest.cs` — 逆命重构阶段1 截图验收：登录 demo → 打开数据驱动选角面板 （6 门派五行配色按钮 + 男/女角色卡），2 秒后截图 user://charselect_shot.png。 运行：godot (~461 tok)
- `CharShowcaseTest.cs` — 角色骨骼模型验证：陈列 chars/ 下 4 个角色的基础模型（应为绑定姿势）+ @run 动画剪辑场景。 若动画 FBX 含 AnimationPlayer 则自动播放第一段，截图能看到姿势差异即说 (~1020 tok)
- `DecorLineupTest.cs` — 装饰模型认脸质检：TSM_DIR 环境变量传 tsm_placeholder 子目录名（如 desert）， 把该目录全部 FBX 摆成网格 + 名字标签，2 秒后顶视截图 user://decor_ (~707 tok)
- `DungeonScreenshotTest.cs` — 星穹秘境截图验收（两段式，真连后端）： ① login→选角→建地图→开秘境面板 → 2秒截图 dungeon_shot.png（章节页签/关卡行/星级/按钮）； ② 调 dungeon/challe (~991 tok)
- `EmptyStateShotTest.cs` — 面板"空状态"文字对比度验收：打开变身面板（演示账号默认未解锁任何形态， 触发"尚未解锁任何变身形态"空状态文案），确认在羊皮纸底上文字改深棕后清晰可读。 运行：godot --path . scen (~506 tok)
- `EncounterScreenshotTest.cs` — 逆命重构阶段1 截图验收：真连后端 login→选角→移动到城南郊外→循环 encounter/step 至触发→ 在本节点下直接建战斗场景回放暗雷战报，1.6 秒截图 user://encounte (~752 tok)
- `FashionScreenshotTest.cs` — 时装面板截图验收：真连后端 login→选角→（若有礼盒则解锁并穿戴星纹羽衣）→建地图→开时装面板， 1.8 秒后截图 user://fashion_shot.png。 运行：godot --path (~687 tok)
- `InteractiveBattleShotTest.cs` — 交互式战斗截图验收（真连后端）：login→选角→start-session 建会话→建战斗场景， ① 2.2 秒截图 user://ibattle_cmd_shot.png（应见：底部指令栏"轮到「 (~1386 tok)
- `MapScreenshotTest.cs` — 阶段3 截图验收：真连后端 login→选角→在本节点下直接搭建地图(不走场景切换， 以便本测试节点存活到截图)，2秒后截图供 AI 读图确认地面/玩家/NPC/怪点/HUD 渲染。 运行：godot (~847 tok)
- `ModelLineupTest.cs` — 通用模型认脸质检：TSM_MODELS 环境变量传逗号分隔的 chars/ 模型名， 排成两行 + 头顶名字标签 + 播 stand 待机，1.5 秒后截图 user://lineup_shot.pn (~1141 tok)
- `MonsterShowcaseTest.cs` — tsm 怪物模型质检：走 CharacterModels.AttachBattle 真实管线（映射+贴图回填+动画库）， 按 appearanceId 排开播放待机动画，1.5 秒后截图 user:/ (~752 tok)
- `PanelsScreenshotTest.cs` — 阶段5 截图验收：真连后端 login→选角→建地图→刷新会话→打开背包面板， 1.8 秒后截图，确认 HUD(任务追踪/变身状态/按钮) + 背包面板(物品图标/列表/使用丢弃) 渲染。 运行：go (~536 tok)
- `PetEvolveScreenshotTest.cs` — 阶段4.2c 截图验收：真连后端 login→选角→建地图→刷新会话→打开宠物面板， 1.8 秒后截图，确认宠物行的"进化"按钮/资质成长信息渲染正确。 运行前需把演示宠物等级手动调到 20+（进化门 (~575 tok)
- `Player3DWalkTest.cs` — 3D 玩家角色验收：登录建图（KayKit 骑士替代 2D 立绘）→ 1 秒后命令走向远点 → 1.9 秒行走中截图 user://player3d_shot.png（应见行走姿态 + 面朝移动方向） (~615 tok)
- `PropShowcaseTest.cs` — 占位道具陈列质检：把 art/tsm_placeholder 的 FBX 摆成网格（统一归一化到4m）+ 名字标签， 顶视截图供 AI 读图剔除坏模型。无需后端。 运行：godot --path . (~1143 tok)
- `ResultScreenshotTest.cs` — 结算面板换皮截图验收（不连后端）：深色底 + BattleHud.ShowResult 假奖励， 1.2 秒后截图 user://result_shot.png。 运行：godot --path . (~533 tok)
- `SkillPanelScreenshotTest.cs` — 阶段3 技能线截图验收：登录 demo → 打开技能面板（7 技能线：门派共通/命途专属/觉醒）， 2 秒后截图 user://skillpanel_shot.png。 运行：godot --path (~518 tok)
- `TsmCharTest.cs` — tsm 角色动画重定向验证：加载 chars/zhanchi 基础模型（fbm 贴图回填）， 把 Anim/zhanchi@run.FBX 的动画库挂到模型的 AnimationPlayer 上播放， (~966 tok)

## client/AetherwingGodot/scripts/UI/

- `CharacterSelectPanel.cs` — 角色选择 + 创建（逆命重构版）：数据驱动——sects.json 6 门派按钮（五行配色）→ 选派后展示男/女两张角色卡（命途/人设/台词）→ 选角创建。 (~2193 tok)
- `DialoguePanel.cs` — 底部对话框（对应 Unity 版 DialoguePanel）：逐句显示 NPC 台词， 最后一句后点击「继续」触发回调（接任务/交任务）。 全局单例由 MapBootstrap 创建；Show 为静 (~1108 tok)
- `DungeonPanel.cs` — 星穹秘境面板：章节页签 + 关卡列表（星级/每日次数/挑战/扫荡）。 挑战成功后走 GameManager.EnterBattle 复用战斗回放；三星通关解锁扫荡。 信息接口自包含（名字/敌人/奖励都 (~2804 tok)
- `FashionPanel.cs` — 时装面板：全部时装列表（品质/加成/拥有状态）+ 穿戴/卸下。 解锁走背包使用时装礼盒（UseItem effect=fashion）；列表数据由服务端自包含下发。 (~1711 tok)
- `InventoryPanel.cs` — 背包面板（对应 Unity 版 InventoryPanel）：物品列表 + 使用/丢弃。自挂当前场景。 (~1328 tok)
- `LoginPanel.cs` — 登录/注册界面（对应 Unity 版 LoginPanel）。 (~744 tok)
- `MorphPanel.cs` — 变身面板：展示当前变身状态 + 已解锁形态列表 + 解除变身。 变身的「激活」走背包使用变身卡（UseItem effect=morph），此面板只读+解除。 (~1257 tok)
- `PetPanel.cs` — 宠物面板（对应 Unity 版 PetPanel）：列表、出战切换、资质/成长展示、喂养。 (~1610 tok)
- `QuestPanel.cs` — 任务面板（对应 Unity 版 QuestPanel）：进行中/可提交/已完成列表。 (~911 tok)
- `SkillPanel.cs` — 技能面板（阶段3 技能线深化配套）：展示本角色 7 技能线 （门派共通 1/5/15 + 命途专属 10/25/40 + 50 级觉醒技），可学习/升级。 数据以服务端 /api/skill/mine (~1479 tok)
- `ToastPanel.cs` — 右上角滚动提示（对应 Unity 版 ToastPanel）。任务进度、获得物品等短消息。 (~626 tok)
- `UiFactory.cs` — 程序化 UI 构建工具（Godot Control 版，对应 Unity 版 UiFactory）。 Demo 期全部 UI 用代码搭。坐标约定：以父节点中心为原点的偏移(offset)， 贴近 Un (~2716 tok)
- `WorldHud.cs` — 地图场景常驻 HUD（对应 Unity 版 WorldHud）：角色信息 + HP/MP + 功能按钮。 骑乘按钮接 PlayerController；背包/宠物/任务/变身在阶段5 接入面板（暂占位 (~2186 tok)

## client/AetherwingGodot/shaders/

- `backdrop_blur.gdshader` — 远景幕布：高斯模糊 + 压暗去饱和，伪造景深。 (~277 tok)
- `battle_ground.gdshader` — 战斗地台：平铺地面贴图 + 远景空气雾 + 椭圆软淡出。 (~360 tok)
- `battle_prop.gdshader` — 战斗场地布景（树/石/花草）：跟地台同一条空气透视曲线褪向天色。 (~196 tok)
- `toon_outline.gdshader` — Declares spatial (~302 tok)

## dist/

- `_repack.py` — 把 dist/Aetherwing-Demo/ 整包压成 Aetherwing-Demo.zip（临时文件写完后原子替换） (~210 tok)

## dist/Aetherwing-Demo/

- `启动游戏.bat` (~316 tok)
- `说明-README.txt` (~648 tok)

## docs/

- `art-batch-chaos-token.json` (~355 tok)
- `art-batch-environment-zhucheng-2.json` (~859 tok)
- `art-batch-items-wuxingmen.json` (~910 tok)
- `art-batch-redmist.json` (~794 tok)
- `art-batch-shenmosuo.json` (~343 tok)
- `art-manifest.json` (~34117 tok)
- `art-style-bible.md` — Q 版风格圣经（art-style-bible） (~873 tok)
- `character-authoring.md` — 角色生成规范（character-authoring） (~661 tok)
- `Codex-Art-Prompts.md` — 《星羽幻穹·逆命篇》美术资源生成执行指南（Codex · manifest v2） (~651 tok)
- `Demo-AcceptanceChecklist.md` — 《星羽幻穹》Demo 验收清单 (~519 tok)
- `GDD-NiMing-Design.md` — 《星羽幻穹·逆命篇》设计文档 (~1484 tok)
- `GDD-NiMing-Plan.md` — 《星羽幻穹》逆命重构计划 — Q版风格统一 + 六派五行 + 31图 + 暗雷奇遇 (~5954 tok)
- `GDD-TechnicalDesign.md` — 《星羽幻穹》(Aetherwing) — 技术方案与项目结构 (~5047 tok)
- `wuxingmen.doc` — 《五行门》小说原著（安阳，约1.1万字+AI续写大纲）：朱玄大陆五行地理/主角三钱/精灵捕捉/门徒之墓解谜/五行试炼/混沌教派。游戏故事情节参考源，六派名（黑铁钥/巨岩堡）直接出自本书。GBK 二进制 .doc，需 Word COM SaveAs2 转文本读取。 (~15000 tok)

## server/

- `redmist-quest-test.ps1` — 支线《红雾清影》任务链验证：q_pet_redmist_01 ~ q_pet_redmist_03 全流程走通 (~1065 tok)
- `smoke-test.ps1` — 《星羽幻穹》后端全流程冒烟测试 (~4751 tok)
- `sync-configs.ps1` — 同步配置表: server/configs → client/AetherwingGodot/configs (~133 tok)
- `tianji-quest-test.ps1` — 主线新章·天机（蚀影背后的混沌教派）任务链验证：q_tianji_01 ~ q_tianji_05 全流程走通 (~4253 tok)
- `wuxingmen-quest-test.ps1` — 《五行门》支线任务链验证：q_wx_01 ~ q_wx_08 全流程走通 (~5435 tok)

## server/Aetherwing.Api/

- `Aetherwing.Api.csproj` (~277 tok)
- `appsettings.json` (~116 tok)
- `Program.cs` — Class: Program (~794 tok)

## server/Aetherwing.Api/Controllers/

- `AccountController.cs` — Class: AccountController (~587 tok)
- `BaseApiController.cs` — 加载属于当前用户的角色，不存在或越权返回 null。 (~186 tok)
- `BattleController.cs` — 交互式明雷战斗：创建会话，返回初始单位 + 首段战报 + 待输入描述。 (~1173 tok)
- `CharacterController.cs` — Class: CharacterController (~1432 tok)
- `DungeonController.cs` — 秘境三接口：GET info / POST challenge / POST sweep，校验逻辑在 DungeonService。 (~550 tok)
- `EncounterController.cs` — 暗雷遇敌：POST /api/encounter/step。客户端按步距累积上报， 触发判定与战斗必须服务端原子完成（防"丢弃不利判定"）。 (~319 tok)
- `FashionController.cs` — Class: FashionController (~546 tok)
- `InventoryController.cs` — Class: InventoryController (~1784 tok)
- `MapController.cs` — Class: MapController (~567 tok)
- `MorphController.cs` — 当前变身状态 + 背包里持有变身卡可用的形态。 (~739 tok)
- `PetController.cs` — Class: PetController (~1318 tok)
- `QuestController.cs` — Class: QuestController (~1675 tok)
- `SkillController.cs` — Class: SkillController (~1198 tok)

## server/Aetherwing.Api/Middleware/

- `ExceptionMiddleware.cs` — 把未捕获异常包装为统一响应，避免泄露堆栈。 (~232 tok)

## server/Aetherwing.Api/Properties/

- `launchSettings.json` (~321 tok)

## server/Aetherwing.Api/Services/

- `BattleService.cs` — 战斗全流程：组队 → 模拟 → 奖励结算 → 任务钩子 → 落库。 (~5218 tok)
- `BattleSessionService.cs` — 一场进行中的交互式战斗（纯内存态）。只存纯数据与引擎， 不持有任何 EF 跟踪实体——结算时由当次请求的 DbContext 重新加载。 (~579 tok)
- `CharacterLogic.cs` — 角色属性重算、经验/升级、DTO 映射。 (~1327 tok)
- `DungeonService.cs` — 星穹秘境：章节线性推图 → 三星评价（胜利/无伤亡/回合数）→ 每日次数 → 三星解锁扫荡。 战斗复用 BattleService 组队 + BattleEngine 一次性结算，客户端照常回放战报。 (~3300 tok)
- `EncounterService.cs` — 暗雷遇敌：客户端上报坐标，触发判定/队伍组成/三型/宝宝/奇遇全部服务端裁决。 伪随机保底（miss 递增概率）+ 免战窗口 + 最小间隔节流 + 位置采样（防"原地/瞬移刷判定"）。 (~2040 tok)
- `FashionService.cs` — 时装系统：解锁（时装礼盒道具）/ 穿戴 / 卸下。 拥有记录在 FashionRecord，穿戴状态在 Character.EquippedFashionId； 属性加成由 CharacterLogi (~1071 tok)
- `InventoryLogic.cs` — 背包堆叠/槽位管理。所有方法只改跟踪实体，由调用方 SaveChanges。 (~803 tok)
- `JwtTokenService.cs` — Class: JwtTokenService (~305 tok)
- `PasswordHasher.cs` — PBKDF2 密码哈希，格式: {iterations}.{salt-base64}.{hash-base64} (~306 tok)
- `PetLogic.cs` — 宠物实例创建、属性计算、升级、DTO 映射。 (~1247 tok)
- `QuestLogic.cs` — 任务进度推进与状态计算。状态: 1进行中 2可提交 3已完成。 (~1299 tok)
- `SeedData.cs` — 演示账号种子：demo / demo123，带一个 5 级战士、出战飞宠和一包体验道具。 只在账号不存在时写入，不影响正常注册流程。 (~727 tok)

## server/Aetherwing.Core/Battle/

- `BattleAI.cs` — 自动战斗 AI（玩家自动战斗与怪物共用）：对每个当前可用的技能估算"这一次行动的期望收益"， 全部折算成 HP 当量（打出的有效伤害 / 挡下的伤害 / 回上的血），再减去 MP 机会成本，取最高分。 (~3339 tok)
- `BattleEngine.cs` — 服务端权威战斗模拟器。输入双方单位，输出完整战报（动作/事件序列）。 两种驱动方式： ① Simulate() 一次性跑完（秘境/扫荡/平衡模拟）——全员 AI，行为与旧版完全一致； ② RunUnt (~4047 tok)
- `BattleUnit.cs` — 战斗内单位运行时状态。角色/宠物/怪物/召唤物统一抽象。 (~910 tok)
- `DamageCalculator.cs` — Relation: 1=攻击方克制目标, -1=被克, 0=中性。 (~354 tok)
- `ElementSystem.cs` — 五行属性。None=无属性（天机门/蚀系），恒定不克不被克。 (~783 tok)
- `MonsterSpawner.cs` — 运行时生成的敌方单位：模板 × 等级 × 三型 × 宝宝 × 五行（变异可换）。 明雷（静态组）/暗雷（动态 roll）/秘境三入口统一折算成 SpawnedMonster 列表进结算管线。 (~1591 tok)
- `SkillExecutor.cs` — 技能效果管线：选目标 → 扣MP → 逐段结算 → 附加Buff/召唤/驱散。 (~2129 tok)

## server/Aetherwing.Core/Battle/Models/

- `BattleModels.cs` — null = 普通攻击 (~654 tok)

## server/Aetherwing.Core/Config/

- `ConfigDatabase.cs` — 启动时加载 configs/*.json 到内存的只读静态数据库。 (~3822 tok)

## server/Aetherwing.Core/Config/Defs/

- `ConfigDefs.cs` — 六大门派（逆命重构新增）。角色五行由所属门派推导。 (~4372 tok)

## server/Aetherwing.Core/Formulas/

- `GameFormulas.cs` — 所有数值公式集中地，方便调平衡。 (~1499 tok)

## server/Aetherwing.Data/

- `Aetherwing.Data.csproj` (~120 tok)
- `AetherwingDbContext.cs` — DbContext: User, Character, CharacterStats, Pet, CharacterSkill, InventoryItem, CharacterQuest, Batt (~584 tok)

## server/Aetherwing.Data/Entities/

- `Entities.cs` — 地图变身过期时间（UTC），请求时惰性检查。 (~1638 tok)

## server/Aetherwing.Data/Migrations/


## server/Aetherwing.Shared/Dtos/

- `AccountDtos.cs` — Class: RegisterRequest (~106 tok)
- `BattleDtos.cs` — 暗雷战斗胜利后的宝宝捕捉资格（弹窗【捕捉/放弃】）。 (~1586 tok)
- `CharacterDtos.cs` — 服务端解析后的当前显示外观：有效变身 > 时装 > 职业。 (~525 tok)
- `CommonDtos.cs` — 统一响应包。code=0 成功，非0为业务错误码。 (~396 tok)
- `DungeonDtos.cs` — 秘境奖励预览（信息接口自包含，客户端无需读配置表）。 (~650 tok)
- `FashionDtos.cs` — 时装条目（列表接口自包含，客户端无需读 fashions.json）。 (~328 tok)
- `GameDtos.cs` — Class: InventoryItemDto (~658 tok)
- `PetDtos.cs` — Class: PetDto (~375 tok)

## server/Aetherwing.Tests/

- `Aetherwing.Tests.csproj` (~151 tok)
- `BalanceSimTests.cs` — 阶段4.1 平衡模拟：12 角色 × 全部野外暗雷图，各跑 N 场纯 BattleEngine 模拟，统计胜率/回合数。 两种模式对照：①单人出战（隔离"角色自身技能/属性"这一个变量，但会系统性放大辅助向角色劣势）②带通用宠物。报告输出三张汇总表：按角色 / 按门派 / **按地图**（2026-07-30 新增，每图 12 角色均值+异常格数，用来区分"角色弱"和"这张图整体超模"），外加不截断的异常格明细。 (~2206 tok)
- `BattleAiTests.cs` — 自动战斗 AI 选技能策略：按"这次行动的期望 HP 收益 − MP 成本"取最优，普攻作为 0 成本保底选项参与比较。 重点锁定旧版贪心算法（只按 power×comboHits 排序）会做错的几类 (~1445 tok)
- `BattleEngineTests.cs` — Class: BattleEngineTests (~3516 tok)
- `BattleServiceTests.cs` — 结算管线纯逻辑（MonsterSpawner）：奖励=实际单位求和×倍率、三型/宝宝数值折算、 名字前缀、暗雷战斗回合数上限（风险5：等级缩放 × MaxTurns=30 超时判负）。 (~1223 tok)
- `DungeonTests.cs` — Class: DungeonTests (~394 tok)
- `ElementSystemTests.cs` — 五行克制矩阵全查：金→木→土→水→火→金，无属性恒中性。 (~603 tok)
- `EncounterTests.cs` — 暗雷组队 roll：队伍规模区间、宝宝≤1、变异换五行、等级带。 (~783 tok)
- `FashionTests.cs` — Class: FashionTests (~475 tok)
- `GameFormulasTests.cs` — 等级缩放公式：锚点恒等、单调、负Δ下限。 (~902 tok)
- `InteractiveBattleTests.cs` — 交互式战斗（逐回合指令）：暂停/恢复、手选目标、指令校验、AI 代打与一次性模拟的一致性。 (~4432 tok)
- `PetEvolutionTests.cs` — 阶段4.2c 宝宝进化：配置完整性（每条 evolvesToId 都能解析、终形态不可再进化、属性确实变强）。 PetLogic.Evolve 的门槛/切换/技能授予逻辑在 Aetherwing.Ap (~424 tok)
- `Program.cs` — Class: Program (~397 tok)
- `TempDiagTests.cs` — 临时诊断（用完即删）：统计指定角色在暗雷模拟中实际使用的技能分布与攻防收支。 (~1560 tok)
- `TestConfig.cs` — 定位仓库内 server/configs 目录并加载真实配置表（同时充当配置表冒烟测试）。 (~188 tok)
- `TestFramework.cs` — 迷你测试框架：兼容 xunit 的 [Fact] + Assert API 子集。 (~914 tok)

## server/configs/

- `buffs.json` (~1294 tok)
- `classes.json` (~2168 tok)
- `decor_templates.json` (~2353 tok)
- `dungeons.json` (~1185 tok)
- `encounters.json` (~621 tok)
- `fashions.json` (~196 tok)
- `items.json` (~1523 tok)
- `maps.json` (~5660 tok)
- `monsters.json` (~7240 tok)
- `morphs.json` (~322 tok)
- `npcs.json` (~1728 tok)
- `pets.json` (~1426 tok)
- `quests.json` (~12298 tok)
- `sects.json` (~324 tok)
- `skills.json` (~9084 tok)

## tools/anim/

- `README.md` — walk sheet 流水线说明：用法、模块分工、三个已修的坑、帧宽为什么是 768。 (~700 tok)
- `matting.py` — 抠图核心模块：四角中位数估底色 → 合成方程反解连续 alpha → 前景还原(去白边) → 填洞+腐蚀/膨胀轮廓约束(救白衣、清背景灰雾)；可选 rembg/BiRefNet 软掩码；`use_utf8_stdout()` 修 Windows cp1252 崩溃。 (~1400 tok)
- `gridsplit.py` — 投影直方图分格：找最宽的 cols-1 条空白沟当切分线，失败降级到"内容 bbox 内均分"，再降级整幅均分。不再盲信 W//4。 (~700 tok)
- `framesim.py` — 帧间质检：相邻帧平均像素差判死帧(<2)/动作弱(<8)，末→首判循环接缝；余弦相似度仅作参考量（阈值按本项目 12 张 sheet 标定）。 (~700 tok)
- `analyze_sheet.py` — staging 质检报告(只读)：底色、分格档位、逐帧 fg%/bbox/脚底 y、帧间质检。 (~800 tok)
- `finalize_sheet.py` — 主加工脚本：抠图→分格→逐帧归一化(等高+脚底对齐+contain 装帧)→重组→帧间质检。退出码 1 = 有硬问题。位置参与旧版兼容。 (~1200 tok)
- `contact_sheet_walk.py` — 把一批 walk sheet 拼成质检大图（中灰底，每行 8 帧带标签），源目录/输出可传参。 (~500 tok)
- `build_walk_prompts.py` — 按职业模板批量生成 walk sheet 提示词到 prompts/。 (~600 tok)
- `run_one.cmd` / `run_batch.ps1` / `run_remaining.ps1` / `launch_jobs.ps1` — 批量调 codex exec 出图（分波避限流）。

## tianshumijing/


## tianshumijing/doc/


## tianshumijing/src/client/


## tianshumijing/src/server/


## client/AetherwingGodot/art/_staging/Npcs/

- app_npc_qingwu_elder.png — Generated Qingwu Elder NPC staging image, 1024x1536 PNG.
- app_npc_sect_earth.png — Generated Sect Earth mountain-fortress lord NPC staging image, PNG.
- app_npc_sect_metal.png — Generated iron-key sect master NPC staging image, 1024x1536 PNG.
- client/AetherwingGodot/art/_staging/Npcs/app_npc_xuanshui_guard.png — imagegen 生成的玄水卫队长 Q 版 NPC 美术资源。
- app_npc_sect_wood.png — Generated spring-forest elder NPC staging image, 1024x1536 PNG.

## client/AetherwingGodot/art/_staging/

- app_class_yaoqingsuo_walk.png — Generated Yaoqingsuo 8-frame walk-cycle sprite sheet, 2048x1024 PNG.
- app_class_tiewufeng_walk.png — Generated Tiewufeng 8-frame walk-cycle sprite sheet, 2048x1024 PNG.

## Godot scene review (2026-12-17)

- client/AetherwingGodot/scripts/Data/SpriteAnimator.cs — shared distance and impact driven presentation for 2D world and battle units.
- client/AetherwingGodot/scripts/Data/SpriteFootprint.cs — shared cached visible texture bounds, ground pivot and soft shadows.
- client/AetherwingGodot/scripts/Tests/SceneCombatTest.cs — offline city and battle replay assertions and render captures.
- client/AetherwingGodot/scenes/SceneCombatTest.tscn — run with --fixed-fps 60, no server.
- docs/SceneCombatReview.md — scope, review instructions and asset format for the scene and combat sample.
- docs/scene-combat/city-pass1.jpg — Godot offline fixture capture.
- docs/scene-combat/contact-pass1.jpg — Godot offline fixture capture.
- docs/scene-combat/city.jpg — Godot offline fixture capture.
- docs/scene-combat/contact.jpg — Godot offline fixture capture.
- docs/scene-combat/stride.jpg — Godot offline fixture capture.
- docs/scene-combat/combo.jpg — Godot offline fixture capture.
- docs/scene-combat/scene.webp — Godot offline fixture capture.
- client/AetherwingGodot/shaders/chengtian_court.gdshader — world-space courtyard paving, inlays, grass and exit paths.
