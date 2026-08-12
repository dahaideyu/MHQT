# 星羽幻穹 (Aetherwing)

原创 2.5D 回合制 MMORPG Demo。飞宠 + 变身 + 华丽回合制战斗 + 职业搭配。

> 设计文档: [docs/GDD-TechnicalDesign.md](docs/GDD-TechnicalDesign.md)

## 目录结构

```
server/                  # .NET 8 Web API 后端
├── Aetherwing.Api       # 控制器 / JWT / 中间件
├── Aetherwing.Core      # 战斗引擎 + 配置加载（纯C#，无Web依赖）
├── Aetherwing.Data      # EF Core + SQLite
├── Aetherwing.Shared    # 共享 DTO
├── Aetherwing.Tests     # 战斗引擎单元测试 (xUnit)
└── configs/             # 全部静态数值配置表 (JSON)

client/AetherwingClient/ # Unity 6 客户端
└── Assets/Scripts/      # 全部程序化UI/场景，占位模型，零美术依赖
```

## 启动后端

```bash
cd server
dotnet run --project Aetherwing.Api
# Swagger: http://localhost:5000/swagger（端口以控制台输出为准）
```

首次启动自动创建 `aetherwing.db`（SQLite），并写入演示账号
**demo / demo123**（5级战士「演示行者」+ 出战飞宠 + 体验道具包），
客户端可跳过注册直接登录体验。改用 MySQL 时替换
`Aetherwing.Data` 的 provider 并把 `EnsureCreated` 换成 Migration。

## 启动客户端

1. 用 **Unity 6** 打开 `client/AetherwingClient`（首次打开会自动还原 Packages）。
2. 菜单栏 **Aetherwing → Build All Scenes**（一键生成 5 个场景并加入 Build Settings）。
3. 确认 `GameManager.apiBaseUrl` 指向后端地址（默认 `http://localhost:5000`）。
4. 打开 `Assets/Scenes/Login.unity`，点 **Play**。

## Demo 流程

注册 → 建角(5职业) → 进入初羽村 → 找村长接任务 → 缔约获得飞宠 →
点怪战斗（服务端结算+客户端回放：连击/暴击/飘字）→ 交任务升级 →
使用变身卡 → 骑乘飞宠 → 穿过传送门去风语原野/霄垠城。

## 运行测试

```bash
cd server
dotnet run --project Aetherwing.Tests   # 战斗引擎单测（自带迷你测试框架，零NuGet依赖）
.\smoke-test.ps1                        # 全流程冒烟测试（需后端已启动）
```

验收清单见 [docs/Demo-AcceptanceChecklist.md](docs/Demo-AcceptanceChecklist.md)。

## 技术要点

- **战斗**：服务端权威，输出 BattleReport 事件流由客户端 BattleDirector 回放；野外战斗走逐回合交互
  （`start-session` / `act`，本体与出战宠均可操控，指令=普攻/技能/道具/逃跑/自动），秘境与平衡模拟走一次性 `Simulate()`
- **配置驱动**：技能/怪物/任务/地图全在 `server/configs/*.json`，客户端 StreamingAssets 持同一份
- **变身**：复用 Buff 系统（属性修正 + 外观替换 + 技能集变更）
- **网络**：第一阶段 HTTP API，`INetworkChannel` 抽象预留 SignalR 升级

所有名称、世界观、数值、代码均为原创。
