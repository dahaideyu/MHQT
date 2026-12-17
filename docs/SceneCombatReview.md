# 主城与战斗验收

承天城沿用现有地图与交互点。出生点两侧的墙廊、花木和摊位与地面投影共用同一套场景坐标。战斗以合成战报验证铁无锋的重剑、钥青锁的链刃和翼滑螟的受击。两人接力出手仅用于演示动作，服务器的组队规则、伤害和存档保持原样。

## 实际渲染

![主城与战斗连续回放](scene-combat/scene.webp)

[上一版回放](https://github.com/dahaideyu/MHQT/blob/8d70c51c416d74fb772493eaf40d39bcfc88699b/docs/scene-combat/scene.webp) · 当前回放由 Godot 实际渲染，共 244 帧，12.25 秒，640 × 360，无声。下方第一轮截图来自本分支的 `adbeff1`，近战特写沿用上一轮的动作测试截图。

| 第一轮 | 本轮 |
| --- | --- |
| ![第一轮主城](scene-combat/city-pass1.jpg) | ![承天城](scene-combat/city.jpg) |
| ![第一轮近战](scene-combat/contact-pass1.jpg) | ![近战](scene-combat/contact.jpg) |

[Godot 运行记录](https://github.com/dahaideyu/MHQT/actions/runs/50020651167/job/154192960621) · Godot 4.7.2 .NET / Linux / OpenGL Compatibility / 固定 60 fps。截图使用离线合成战报和仓库实际资源。测试机用无损纹理导入以缩短执行时间，未载入未使用的 3D 资源目录。Windows Forward+ 渲染和线上交互尚未验证。

[移动截图](scene-combat/stride.jpg) · [连击截图](scene-combat/combo.jpg)

## 主城和战斗界面

| 市集入口 | 任务日志 |
| --- | --- |
| ![市集入口](scene-combat/market.jpg) | ![任务日志](scene-combat/journal.jpg) |

左上角显示人物、等级、生命、法力和金币，右上角显示地名、取整后的世界坐标及任务进度。点击任务追踪的标题收起列表，点击左下角的任务图标查看日志。底部菜单分列两侧，给中间街道留出视野。背包、技能、宠物等入口沿用已有功能，其他子窗口没有在本轮统一改版。

![战斗指令](scene-combat/commands.jpg)

战斗指令上方分别列出行动者、攻击目标和治疗或使用道具的对象。点击场上的敌方或己方角色切换对应目标。技能每页四个，冷却中的技能标明剩余回合。先选好己方目标再打开道具列表，可以返回重选。

| 选择道具 | 战斗结算 |
| --- | --- |
| ![选择道具](scene-combat/items.jpg) | ![战斗结算](scene-combat/result.jpg) |

测试开场使用模拟的待选指令，通过按钮的 `Pressed` 信号检查翻页、冷却禁用、选药、返回、普攻、逃跑和自动/手动切换的回调。此处只检查界面与回调传值。其后独立播放预设战报，演示出招和结算。指令展示期间仅测试场景临时调慢游戏时间，战报出招前恢复原速。

## 动作检查

![队伍站位](scene-combat/formation.jpg)

| 蓄力 | 接触 |
| --- | --- |
| ![铁无锋举剑](scene-combat/raise.jpg) | ![剑尖接触](scene-combat/contact.jpg) |
| ![钥青锁甩链](scene-combat/chain-raise.jpg) | ![链刃接触](scene-combat/chain-contact.jpg) |

[下劈](scene-combat/swing.jpg) · [收招](scene-combat/follow.jpg)

美术以项目原有角色为参考生成。每套序列分两行，每行四格。重剑和链刃各有自己的脚底、身体支点及武器尖端坐标。攻击从第 1 格开始，在第 5 格结算画面上的命中。此时翼滑螟的受击动画应从第 1 格开始。设定的攻击距离系数分别为 0.435 和 0.47，乘以双方身高之和。未适配的其他角色沿用原来的表现路径。

固定 60 帧回放时，测试逐帧记录三套动作的格号。三个掩码均为 `FF` 才表示每套 8 格都出现过。同时检查两次接触时武器末端投影是否进入目标躯干附近、伤害时点、连击和归位。这个检查不替代逐像素碰撞检测。武器坐标来自当前图集，替换美术时请同步检查 `SpriteAnimator.cs` 中的支点和 `BladePoint`。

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
| 03_market | 停止行走后立绘与地面相接，在出生点和市集都检查附近可见 NPC 的身体中心未被两侧菜单挡住 |
| 04_approach | 持续伤害先扣，角色还在路上时对方血量不变 |
| 05_contact | 对方首次掉血，轨迹到达受击目标 |
| 06_combo | 第二次伤害前攻击者仍在近处 |
| 07_cast | 远程技能从本方站位释放 |
| 08_home | 道具治疗后角色回到原点 |
| 09_raise、10_swing、11_follow | 举剑、挥下及收招 |
| 12_chain_raise、13_chain_contact | 链刃蓄力、命中 |
| 14_formation | 后排和中排的中心水平间距应大于一条生命值条的投影宽度 |
| 15_journal | 任务可收起、展开，日志可打开和关闭，底栏和任务图标都在控件边界内 |
| 16_commands | 行动者和两类目标分开显示，第二个技能处于冷却，第五个技能需要翻页 |
| 17_items | 显示用药对象、物品数量和恢复数值，可返回或选用 |
| 18_result | 战报结束后显示奖励与确认按钮 |

如果需要录制动作，请将环境变量 `MHQT_REVIEW_DIR` 指向一个新的空目录。图形模式下测试会每三帧写一张 JPEG，固定 60 帧运行对应每秒 20 张。请勿指向已存有同名序列的目录。常规游戏不读取此变量。

## 美术接入约定

- 本轮新增的城墙 `art/environment_q/chengtian_gallery.png` 和图标来自生成美术，沿用原有角色、场景物件和任务配置。
- `art/ui_skin/menu_icons.png` 按四列两行依次放置背包、技能、宠物、任务、变身、时装、秘境、骑乘。图集切片的原始尺寸大于按钮，`HudStyle.Picture` 先设置 `IgnoreSize` 再赋贴图和显示尺寸。
- 角色图使用同一外观 ID。静态图与行走图都以可见底边为锚点，动画各帧共享一组边界，禁止逐帧裁切造成角色缩放。
- 铁无锋行走图先左后右，钥青锁和磐灵玉先右后左，各方向四帧。其他九个职业按正面八帧循环处理。
- 专属动作可按 `<appearanceId>_attack.png`、`_cast.png`、`_hit.png` 放到对应立绘所在目录。每张 4 列 2 行，攻击与施法第 5 格为命中，按从左到右、从上到下顺序绘制。默认朝右。导入后用测试场景核对。
- 没有专属动作图的角色仍用已有资源配合移动、轨迹及受击反馈，没有生成新的骨骼动作。美术风格差异、动画连贯性和实际交互仍需在目标设备回看。
