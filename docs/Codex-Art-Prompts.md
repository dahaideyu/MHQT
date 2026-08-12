# 《星羽幻穹·逆命篇》美术资源生成执行指南（Codex · manifest v2）

本文件只描述执行流程。所有图片提示词、负面词、尺寸、分类和输出路径都以
[`docs/art-manifest.json`](art-manifest.json)（**version: 2**）为唯一真源，不在第二份文档里重复维护。
风格依据：`docs/art-style-bible.md`（Q 版统一，提示词已按其拼好，执行时不要再改）。

## 目标

Codex 按 manifest v2 批量生成 Q 版美术资源，并把文件落到 **Godot 工程**内。
每个条目都带显式 `output` 字段（`client/AetherwingGodot/art/{dir}/{file}`），**以 `output` 为准落盘**，
不要落到旧的 Unity 路径 `client/AetherwingClient/Assets/Art/`。

## 输入

- Manifest: `docs/art-manifest.json`（version 2，共 **118** 条）
- 资源数组: `assets`
- 每个资源条目必须读取这些字段：
  - `output`: 完整输出路径（相对仓库根），**唯一落盘依据**
  - `size`: 目标尺寸
  - `prompt`: 正向提示词，已完整自包含
  - `negative`: 负面提示词
  - `label`: 人类可读说明，仅用于日志
  - `regen`: 可选。`false` = 现图已是 Q 版（仅 Pets 5 张），先复检现图风格，合格则跳过不重生成，不合格才按本条 prompt 重生成

不要从本文档拼接提示词。不要在执行时追加新的画风词、主体描述或负面词。

## 执行步骤

1. 读取并解析 `docs/art-manifest.json`，确认 `version == 2`。
2. 遍历 `assets`，跳过复检合格的 `regen: false` 条目，其余逐个调用生图工具：
   - 正向提示词 = `prompt`；负面提示词 = `negative`；目标尺寸 = `size`
3. 生成结果保存到条目的 `output` 路径；目录不存在先创建。
4. 如果生图工具不支持精确尺寸，选最接近的可用尺寸生成，再裁切或缩放到 `size`。
5. 每个文件保存后记录一行日志：`output | label | size | ok`。
6. 全部完成后跑校验脚本：`pwsh .wolf/check-art-manifest.ps1`（schema + 落盘文件核对，要求 missing=0）。

## 后处理规则（重要）

- 普通透明底 `.png`：用 `.wolf/process_generated_art.py` 透明模式抠底。
- **半透明纱/发丝类**（`Fashions/` 全部 3 张 + 角色立绘中带薄纱者）：必须用 imagegen 的
  `remove_chroma_key.py --despill --edge-contract 1 --force`，普通透明模式会残留绿边。
- `Vfx/*.png`：黑底光效图，**保留纯黑背景不抠透明**（客户端 additive 混合）。
- `Scenes/*.jpg`：不透明场景概念图，不抠透明。
- `ground/*.png`：无缝平铺贴图，**完全不透明**，不抠透明。
- `ui_skin/` 九宫格件（panel/button/tab）：圆角外必须 alpha 透明（StyleBoxTexture 拉伸白角）。

## 数量核对

manifest v2 共 **118** 个资源，分类数量必须为：

| 目录 | 数量 | 说明 |
|---|---:|---|
| Classes | 12 | 12 角色立绘（新） |
| Pets | 5 | regen=false，复检保留 |
| Monsters | 23 | 11 重生成 + 12 新怪 |
| Morphs | 3 | 重生成 |
| Npcs | 7 | 重生成（半身） |
| Scenes | 10 | 4 重生成 + 6 新城/新野外 |
| UI | 2 | logo + 技能框 |
| Items | 21 | 15 重生成 + 3 时装礼盒 + 3 新材料 |
| Vfx | 6 | 重生成（黑底） |
| Fashions | 3 | 重生成（despill 后处理） |
| Sects | 6 | 门派徽记（新） |
| ui_skin | 14 | 6 皮肤件重生成 + 6 五行图标 + 2 三型角标（新） |
| ground | 6 | 3 重生成 + 3 新生态（雪/洞窟/沙漠） |

最终核对要求：

- 全部 `output` 路径文件存在（`regen:false` 且复检合格的以现图计入）。
- 每个分类数量与上表一致；无大小写/扩展名/目录拼写重复。
- 如有失败项，只重试失败项，不改 manifest，不改客户端代码。

## 完成回报

1. 已生成并保存到 `client/AetherwingGodot/art/`（按 `output`）。
2. 总数核对结果：`118/118`（含复检保留数）。
3. 分类核对结果 + 失败/尺寸调整清单（如有）。

## 客户端接入（不在 Codex 范围，生成完成后由主线会话执行）

- 12 新怪图落盘后：按 manifest `new_monster_wiring` 更新 `server/configs/monsters.json` 的 appearanceId，跑 `server/sync-configs.ps1`。
- `app_sect_` 新前缀：SpriteLoader 加 Sects 目录路由；五行图标/三型角标由 BattleUnitView/UiFactory 接入替换文本徽标。
- 新场景图：更新客户端 mapId→scene 映射；新地面贴图：BiomeLibrary 挂图替换纯色。
