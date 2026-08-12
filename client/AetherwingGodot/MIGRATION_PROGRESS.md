# Unity → Godot 迁移进度

> 本文件供 Claude / OpenCode / Codex 任意一方接力时快速了解状态。
> 最后更新：2026-06-18（**阶段 0-6 全部完成，独立 .exe 已成功打包** — 迁移彻底收官）

## 目标

把 Unity 客户端 `client/AetherwingClient`（31 脚本 / ~2647 行，纯程序化 UI）迁移到
**Godot 4.6.3 mono（.NET 版 / C#）**，新工程在 `client/AetherwingGodot`，与 Unity 工程并列。

- **决策**：全功能对等迁移 / 复用现有 58 张美术 / 后端零改动 / Unity 工程保留不动。
- **后端**：`server/`（.NET 8），跑在 `http://localhost:5000`，演示账号 `demo / demo123`。已实测 19/19 冒烟通过。

## 环境（已验证可用）

- Godot：`D:\tools\Godot\Godot_v4.6.3\Godot_v4.6.3-stable_mono_win64_console.exe`（console 版同步输出）
- .NET 10 SDK + MSBuild 18.6；Newtonsoft.Json 13.0.3 在本机 NuGet 缓存
- Godot 自带本地包源：`D:\tools\Godot\Godot_v4.6.3\GodotSharp\Tools\nupkgs`（已在 nuget.config 引用）
- **离线可编译**，无需联网/代理。若 restore 仍联网，按 bug-001 设代理兜底。

## 常用命令（在 `client/AetherwingGodot` 下）

```pwsh
# 编译 C#（最快最可控，优先用这个而非 --build-solutions）
dotnet build .\AetherwingGodot.csproj -c Debug

# 导入资源（改了美术后）
& "D:\tools\Godot\Godot_v4.6.3\Godot_v4.6.3-stable_mono_win64_console.exe" --headless --path . --import

# headless 跑阶段1自验脚本（需后端先启动）
& "D:\tools\Godot\Godot_v4.6.3\Godot_v4.6.3-stable_mono_win64_console.exe" --headless --path . -s scripts/Tests/SmokeTest.cs

# 窗口运行（肉眼看画面）
& "D:\tools\Godot\Godot_v4.6.3\Godot_v4.6.3-stable_mono_win64.exe" --path .
```

后端启动（在 `server/` 下）：`dotnet run --project Aetherwing.Api`

## 进度清单

- [x] **阶段 0** 工程骨架：project.godot / csproj / nuget.config / GameManager(autoload) / Main.tscn / MainBootstrap；复制 58 美术 + 10 配置；`--import` OK；`dotnet build` 0 错误；headless 运行日志正常
- [x] **阶段 1（代码）** 网络与数据层
  - 平移（纯 C#，改命名空间 `Aetherwing.Godot.*`）：`scripts/Network/Dtos.cs`、`scripts/Network/GameApi.cs`、`scripts/Core/EventBus.cs`、`scripts/Data/PlayerSession.cs`
  - 重写：`scripts/Network/ApiClient.cs`（UnityWebRequest → System.Net.Http.HttpClient）、`scripts/Data/ConfigLoader.cs`（streamingAssetsPath → Godot.FileAccess `res://`）
  - `dotnet build` 0 错误
- [x] **阶段 1（自验）** `scripts/Tests/SmokeTest.cs`（SceneTree，headless 真连后端）— **9/9 通过**：配置加载(职业5/技能33/任务10/地图3) + 登录 + 角色列表 + 选角 + 飞宠 + 背包
- [x] **阶段 2** GameManager(状态机+Session+autoload) + UiFactory(Control版) + LoginPanel + CharacterSelectPanel + SpriteLoader(Godot load版) 全部写完；ScreenshotTest 窗口渲染登录界面**截图验收通过**（logo/中文字体/输入框/双按钮 OK，见 .wolf 截图）
- [x] **阶段 3** 地图场景 — **截图验收通过**（map_starter 初羽村：草绿地面+蓝天幕布+玩家立绘+3NPC+怪点+传送门+HUD+Toast 全部渲染正确，见 user://map_shot.png）
  - 已迁移：MapBootstrap / PlayerController / NpcInteractable / MonsterSpawnPoint / PortalPoint / CameraRig / WorldHud / DialoguePanel / ToastPanel；SpriteLoader 补 CreateWorldSprite + CreateCameraBackdrop
  - Godot 方案落地：3D 俯视；地面 StaticBody3D + 点击射线(camera.ProjectRay + DirectSpaceState.IntersectRay)；世界立绘 Sprite3D(FixedY billboard)；标签 Label3D(Enabled billboard+描边)；**直线移动替代 NavMesh**(平坦无障碍，省运行时烘焙)；远景幕布=相机子 Sprite3D
  - GameManager.EnterMap 真正切场景(SwapScene 销毁旧 CurrentScene→建 Map 根)；EnterBattle 改收 BattleResult(阶段4用)，当前占位即时结束
  - WorldHud 骑乘按钮可用；背包/宠物/任务/变身按钮 Toast 占位，阶段5 接面板
- [x] **阶段 4** 战斗回放 — **截图验收通过**（grp_starter_slime 真战报 result=1：竞技场幕布+地台+我方战士绿血条/敌方史莱姆橙血条+回合横幅+技能横幅 全部渲染正确，见 user://battle_shot.png）
  - 已迁移：BattleModels(信箱+战报模型) / BattleUnitView(Sprite3D立绘+Sprite3D血条+Label3D名字+Tween受击/死亡) / DamagePopup(Label3D上飘渐隐) / VfxPlayer(QuadMesh+StandardMaterial3D BlendMode.Add 加法混合) / BattleHud(CanvasLayer 回合/技能/连击/暴击闪屏/结算面板) / BattleDirector(async+CreateTimer 替代协程) / BattleSceneBootstrap(战斗相机+地台+背景)
  - GameManager.EnterBattle 真正切 Battle 场景→回放→结束 onFinished 刷新+EnterMap 重建地图；MonsterSpawnPoint.Engage 完整闭环
  - VFX 加法混合：StandardMaterial3D{BlendMode=Add, ShadingMode=Unshaded} 贴 QuadMesh(黑底贴图黑色不叠加=透明)，省掉 Unity 那套 Always Included Shaders
- [x] **阶段 5** 功能面板 — **截图验收通过**（背包面板：5 物品带 art 图标+名字×数量+描述+使用/丢弃按钮，HUD 任务追踪/金币/HP-MP 同屏，见 user://panels_shot.png）
  - 已迁移：InventoryPanel(使用/丢弃,morph/capture/teleport 效果分支) / PetPanel(出战切换/喂养/资质成长) / QuestPanel(进行中/可提交/已完成) / MorphPanel(状态+已解锁+解除,激活仍走背包变身卡)
  - 面板模式：每个 `: CanvasLayer` + 静态 `_active` Toggle，自挂 `GetTree().CurrentScene`；UiFactory 加 `Reposition()` 把居中面板移到行偏移（+Y 上，贴 Unity）
  - WorldHud 接线：背包/宠物/任务/变身→各 Panel.Toggle；骑乘→SetMounted；补任务追踪面板 + 顶部变身状态显示（订阅 CharacterChanged/QuestsChanged/MorphChanged）
- [x] **阶段 6** 整体串联 + 打包 — **完成**（独立 .exe 待导出模板）
  - 主入口 Main.tscn **headless 干净启动**：ConfigLoader(33技能/10任务/3地图) + GameManager autoload 就绪 + MainBootstrap→登录，0 异常 exit 0
  - 主流程全程打通并逐一验收：登录→选角→地图(走动/NPC对话/接交任务/传送)→点怪战斗回放→面板(背包/宠物/任务/变身)
  - `export_presets.cfg`(Windows Desktop, embed_pck + dotnet/embed_build_outputs) + `run-demo.ps1` + `export-demo.ps1` 已提供
  - ✅ **独立 .exe 已成功打包**(2026-06-18)：经代理 10.8.136.209:3128 下载 4.6.3 mono 导出模板(1.18GB tpz)，解压 windows_*_x86_64.exe 到 `%APPDATA%\Godot\export_templates\4.6.3.stable.mono\`；补 `AetherwingGodot.sln`(bug-034：Godot mono 导出 C# 必须有 .sln，否则 exe 不含程序集)；导出 `build/Aetherwing.exe`(210MB，C#+。NET 运行时已嵌入)。验证：headless 跑独立 exe 打印 [GameManager]/[Main]/[Config] = C# 确实执行。
  - 运行方式二选一：① 开发期 `run-demo.ps1`(Godot 可执行跑工程) ② 独立分发 `build/Aetherwing.exe`(双击即玩，仍需后端在 localhost:5000)

## 迁移完成总结

**Unity 客户端 → Godot 4.6.3 mono 全功能对等迁移已收官**（阶段0-6）。31 个 Unity 脚本 → 30+ Godot 脚本，复用全部 58 美术与 10 配置表，后端零改动。
- 网络/数据层 9/9 headless 自验通过；登录/地图/战斗/面板 4 张窗口截图逐一验收。
- Godot 化关键决策：3D 俯视 + Sprite3D(FixedY)公告板 + Label3D 标签；直线移动替代 NavMesh；协程→async+CreateTimer；VFX 用 StandardMaterial3D BlendMode.Add；UGUI→Control/CanvasLayer；场景切换走 GameManager.SwapScene。
- 独立包已出：`build/Aetherwing.exe`(210MB，C# 嵌入，双击即玩，需后端在 localhost:5000)。
- 待办（非迁移范围，二期打磨）：面板分页/滚动、buff 图标、真人手感微调；如需 release 包跑 `--export-release`(模板已含 release)。

## 已记录的坑（详见 .wolf/buglog.json）

- **bug-021**：Godot mono `--build-solutions` 缺 nuget.config 会联网卡死 → 加 GodotLocal 本地源，restore 288ms。
- **bug-022**：`HttpClient` 命名冲突（`Godot.HttpClient` vs `System.Net.Http`）→ 用 `using` 别名。

## 迁移分类参考（Unity 文件 → Godot 处理）

| Unity 文件 | 性质 | Godot 处理 |
|---|---|---|
| Dtos / GameApi / EventBus / PlayerSession | 纯 C# | 平移（改命名空间） |
| ConfigLoader 模型 | 纯 C# | 平移 |
| ApiClient | UnityWebRequest | 重写 HttpClient |
| ConfigLoader IO | streamingAssetsPath | 重写 Godot.FileAccess |
| SpriteLoader | Texture2D/AssetDatabase | 重写 `load()` + 公告板 |
| UiFactory + 9 面板 | UGUI Canvas/Image/Text | 重写 Control/Panel/Label |
| Map* / Battle* Bootstrap | GameObject/NavMesh | 重写 Node/Node2D/NavigationServer |
| BattleDirector | MonoBehaviour/Coroutine | 逻辑平移 + 表现重写 |

## 约定

- 全程中文汇报。
- 不动 `client/AetherwingClient`（Unity）与 `server/`（后端）。
- 完成动作后更新 `.wolf/memory.md`，遇错记 `.wolf/buglog.json`，学到东西更新 `.wolf/cerebrum.md`。
