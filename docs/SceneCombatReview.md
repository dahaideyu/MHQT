# 主城与战斗验收

以铁无锋从主城门口走向集市、进入单人对战为样板。代码基线为 `9c9d81d`。游戏逻辑部分只改客户端表现，不改变服务器的技能结算、战报次序和玩家存档。

## 实际渲染

![主城与战斗连续回放](scene-combat/scene.webp)

两列均来自本分支。第一列已完成贴地和出手时序修正，第二列进一步调整了场景和接触距离。第一轮截图来自 adbeff1，非原 main 版本截图。

| 第一轮 | 本轮 |
| --- | --- |
| ![第一轮主城](scene-combat/city-pass1.jpg) | ![承天城](scene-combat/city.jpg) |
| ![第一轮近战](scene-combat/contact-pass1.jpg) | ![近战](scene-combat/contact.jpg) |

[Godot 运行记录](https://github.com/dahaideyu/MHQT/actions/runs/49946885538/job/153948712200) · Godot 4.7.2 .NET / Linux / OpenGL Compatibility / 固定 60 fps。截图使用离线合成战报和仓库实际资源。测试机用无损纹理导入以缩短执行时间，未载入未使用的 3D 资源目录。Windows Forward+ 渲染和线上交互尚未验证。

[移动截图](scene-combat/stride.jpg) · [连击截图](scene-combat/combo.jpg)

## 离线复现

在装有 Godot 4.7.2 .NET 和 .NET 8 SDK 的机器上运行。若引擎装在不同目录，请先检查项目内的 `nuget.config`，确保 GodotLocal 指向本机的 `GodotSharp/Tools/nupkgs`。

```powershell
Set-Location client/AetherwingGodot
dotnet build AetherwingGodot.csproj
godot --headless --import
godot --fixed-fps 60 scenes/SceneCombatTest.tscn
```

上面的 `godot` 代表本机的 .NET 版可执行文件。请保留固定帧率选项。使用内置测试角色（id 为 0）和合成战报，无须数据库或登录。完成标志为 `[SceneCombat] PASS`。有图形环境时，输出目录为 Godot 的 `user://`，控制台会打印每张图的完整路径。

| 截图 | 观察要点 |
| --- | --- |
| 01_city | 出生点人物、双柱、城门及下方接触阴影 |
| 02_stride | 左移时铁无锋使用第一排，脚底位移与步幅一致 |
| 03_market | 停止行走后立绘与地面相接，前景遮挡时检查可读性 |
| 04_approach | 持续伤害先扣，角色还在路上时对方血量不变 |
| 05_contact | 对方首次掉血，轨迹到达受击目标 |
| 06_combo | 第二次伤害前攻击者仍在近处 |
| 07_cast | 远程技能从本方站位释放 |
| 08_home | 道具治疗后角色回到原点 |

如果需要录制动作，请将环境变量 `MHQT_REVIEW_DIR` 指向一个新的空目录。图形模式下测试会每三帧写一张 JPEG，固定 60 帧运行对应每秒 20 张。请勿指向已存有同名序列的目录。常规游戏不读取此变量。

## 美术接入约定

- 角色图使用同一外观 ID。静态图与行走图都以可见底边为锚点，动画各帧共享一组边界，禁止逐帧裁切造成角色缩放。
- 铁无锋行走图先左后右，钥青锁和磐灵玉先右后左，各方向四帧。其他九个职业按正面八帧循环处理。
- 专属动作可按 `<appearanceId>_attack.png`、`_cast.png`、`_hit.png` 放到对应立绘所在目录。每张 4 列 2 行，攻击与施法第 5 格为命中，按从左到右、从上到下顺序绘制。默认朝右。导入后用测试场景核对。
- 没有专属动作图的角色仍用已有资源配合移动、轨迹及受击反馈，没有生成新的骨骼动作。美术风格差异、动画连贯性和实际交互仍需在目标设备回看。
