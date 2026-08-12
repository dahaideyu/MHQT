# Q 版风格圣经（art-style-bible）

> 《星羽幻穹·逆命篇》全量美术的**统一规范**。art-manifest.json v2 重写（阶段3）以本文档为唯一依据；
> 所有提示词 = 全局前缀基因 + 类别模板 + 条目主体差异词。
> 定稿日期：2026-07-10（阶段1）。

## 1. 全局风格核心（所有提示词共用前缀基因）

**【2026-07-20 chibi2 升级（用户定调）】人物类（Classes/Npcs/Morphs）改用更 Q 的吉祥物级前缀**——
用户反馈旧版"太一般、像几年前的手游"，要求：更 Q、人物简单、不要太多流苏、更卡通亲民。

```
super-deformed chibi mascot game art, 2-head proportions, huge round head on a tiny simple body,
big sparkling round eyes, tiny mouth, cheerful friendly expression, bold clean uniform outlines,
flat cel shading, soft candy pastel colors, minimal simple costume with large flat color blocks,
kawaii sticker-like character, subtle Chinese xianxia accents
```

怪物/图标/场景等非人物类暂沿用旧前缀（2.5-head 版），后续视风格协调度决定是否跟进：

```
chibi cartoon game art, 2.5-head proportions, big expressive eyes, thick clean line art,
soft cel shading, bright candy-like colors, rounded cute shapes,
Chinese xianxia fantasy (东方仙侠) motifs
```

**统一约束**：
- 视角：统一 3/4 正面视角；光照：统一顶光；描边：统一粗细（bold clean uniform outlines）。
- negative 统一含：`realistic proportions, photorealistic, 3d render, western cartoon, text, watermark`；
  **人物类追加**：`tassels, ribbons, sashes, fringe, ornate embroidery, intricate patterns, excessive accessories,
  overdesigned costume, complex armor details, mature anime proportions, dated mobile game art style`（封杀流苏/繁复）。
- 人物主体描述末尾统一带 `simplified costume, very few accessories`。
- 2.5D 已转正：角色/NPC/变身以 Q 版立绘为主渲染形态；NPC 一律**全身站姿 1024×1536**
  （方形半身像在偏轴视角下公告板畸变，见 bug-160）。

## 2. 五行色板（贯穿角色/怪物/UI/特效）

| 五行 | 主色 | 辅色 | 客户端色值（BattleUnitView.ElementColor） |
|---|---|---|---|
| 金 | 鎏金 | 银白 | (0.92, 0.82, 0.45) |
| 木 | 青翠 | 嫩芽黄 | (0.45, 0.85, 0.45) |
| 水 | 靛蓝 | 冰青 | (0.45, 0.65, 0.95) |
| 火 | 赤红 | 琥珀橙 | (0.95, 0.45, 0.30) |
| 土 | 赭黄 | 岩褐 | (0.80, 0.65, 0.40) |
| 无 | 玄紫 | 星银 | (0.48, 0.38, 0.65)（UI 用） |

## 3. 类别模板（写死在 art-manifest defaults，条目只填主体差异词）

| 类别 | 模板要点 | 尺寸 | 输出目录 |
|---|---|---|---|
| 角色立绘 | Q版全身站姿 + 门派武器 + 五行光效 + 命途气质词 | 1024×1536 | art/Classes/ |
| 萌系小怪 | 圆润大眼二头身、无威胁感、软色 | 1024×1024 | art/Monsters/ |
| 威武头目 | Q 头身比 + 甲胄/鬃毛/火焰等霸气元素 | 1024×1280 | art/Monsters/ |
| NPC 半身 | Q版半身像、职业道具入镜 | 1024×1024 | art/Npcs/ |
| 场景概念图 | 手绘卡通俯视概念图、中式建筑、生态主题色 | 1600×900 JPG | art/Scenes/ |
| 图标（道具/技能） | Q版厚涂 + 描边 + 圆角底 | 512×512 | art/Items/ |
| UI 件 | 中式卷轴木纹 + 五行玉饰；九宫格件注明"圆角外 alpha 透明" | 按件 | art/ui_skin/ |
| 门派徽记 | 圆形玉璧底 + 五行主色 + 门派意象（钥/林/浪/焰/山/星盘） | 512×512 | art/Sects/ |
| 五行/三型标记 | 元素图标×6（五行字+色板玉珠底）、精英/变异角标×2 | 256×256 | art/ui_skin/ |
| 地面贴图 | 无缝平铺、完全不透明 | 512×512 | art/ground/ |

## 4. 出图流水线约定（沿用既有）

- 机器可读清单：`docs/art-manifest.json`（v2 重写在阶段3），每条 = 完整自包含提示词（前缀基因+类别模板+主体词+negative+尺寸）+ **显式 `output` 字段**（Godot 工程路径）。
- Codex 分批执行 → `.wolf/process_generated_art.py` 后处理；半透明纱/发丝类用 imagegen `remove_chroma_key.py --despill --edge-contract 1 --force`（防绿边）。
- 文件名 = 配置表 appearanceId；SpriteLoader 按前缀路由：`app_class_→Classes / app_pet_→Pets / app_mob_·app_sum_→Monsters / app_morph_→Morphs / app_npc_→Npcs / app_fashion_→Fashions / app_sect_→Sects(新增时同步 SpriteLoader 映射)`。

## 5. 重生成范围（阶段3 执行清单）

1. 旧 70 条全部换 Q 版模板前缀重生成（宠物 5 张已是 Q 版可复检保留）；
2. 新增：12 角色立绘（app_class_tiewufeng 等）、首批新怪（§GDD-NiMing-Design 6.4）、门派徽记×6、五行图标×6、精英/变异角标、新场景概念图（城南郊外/落霞坡/五城）、biome 地面贴图；
3. 同步更新 `Codex-Art-Prompts.md` 核对表（旧"58条"作废）；
4. 三型**不需要**单独出图（运行时缩放/染色）。

## 6. 怪物外观关键词库（拼提示词用）

每只怪入库 3-5 个外观关键词，格式：`主体生物 + 五行材质 + 萌点/威点`。
示例：灵尾竹鼠(木)=`bamboo mouse, leaf-sprout tail, chubby cheeks`；滚玉团子(土)=`round pebble spirit, jade belly, tiny stub arms`；蚀·迷雾残影(无)=`mist wraith, hollow star eyes, tattered fate-thread cloak, menacing`。
