# tools/anim — walk sprite sheet 流水线

模型出 4×2 的 walk sheet（staging）→ 本目录加工成引擎可用的干净逐帧 sheet
→ 放进 `client/AetherwingGodot/art/Classes/`，由 `SpriteAnimator.cs` 10fps 循环播放。

## 用法

```bash
# 质检 staging（不产出文件）
python analyze_sheet.py <staging.png>

# 加工：默认 contain 装帧 + 软抠图，帧 768x768、角色高 700
python finalize_sheet.py <staging.png> <out.png> --frame 768x768 --norm-h 700

# 一批做完拼质检大图
python contact_sheet_walk.py <目录> <out.png>
```

`finalize_sheet.py` 退出码 1 = 帧间质检有硬问题（死帧 / 循环接缝跳变），可直接用于批处理把关。

## 模块

| 文件 | 职责 |
|---|---|
| `matting.py` | 抠图核心：连续 alpha + 前景还原 + 填洞 + 可选 BiRefNet 掩码；`use_utf8_stdout()` |
| `gridsplit.py` | 投影直方图分格（gutter → bbox → even 三档降级） |
| `framesim.py` | 帧间质检：死帧 / 动作幅度 / 循环接缝 |
| `analyze_sheet.py` | staging 质检报告（只读） |
| `finalize_sheet.py` | 主加工脚本 |
| `contact_sheet_walk.py` | 拼质检大图 |
| `build_walk_prompts.py` / `run_*.ps1` / `run_one.cmd` | 生成提示词 + 批量调 codex 出图 |

## 三个已修的坑（2026-08-25，见 buglog bug-227/228/229）

1. **白毛边**：硬阈值二值抠图没有前景还原，边缘像素混着白底。改成由合成方程
   反解连续 alpha 再 un-composite，边缘亮度差从 +80.6 回到 -41.2（线稿本来的深色）。
2. **左右切边**：只按高度归一化，chibi 角色 bbox 近正方，放到 700 高要 680+ 宽，
   而帧宽只有 512 → 12 张 sheet 无一幸免（yanbudong 左边 478 行被切、
   yaoqingsuo 整条链镰没了）。**帧宽必须 ≥768**；`--fit contain` 再兜一道。
3. **白色衣物被抠出洞**：白内衬/白花/眼睛高光和白底同色，硬抠一并删掉
   （shipped chunzhique 帧内 25218 个透明洞）。填洞 + 腐蚀/膨胀轮廓约束解决。

## 为什么帧宽是 768 而不是把角色缩小

`SpriteAnimator.ApplyPixelSize` 是 `PixelSize = _height * vframes / texH`——
**按帧高**换算世界尺寸。所以：
- 缩小角色（contain 到 512 宽）→ 各职业角色高 463~623px 不等 → 游戏里各职业大小不一致，错。
- 加宽帧到 768（sheet 3072x1536，texH 仍是 1536）→ 角色仍是 ~698px 高，
  游戏里大小分毫不变，只是左右多了透明留白，切掉的手臂/法器回来了。对。

## 依赖

纯 `PIL + numpy` 能跑，但**强烈建议装 rembg**——没有语义掩码时 `fill_holes`
分不清"白衣服"和"被轮廓围住的背景"（树枝与脸之间、两腿之间），会把后者也填成不透明。

```bash
# 本机走公司代理
export HTTPS_PROXY=http://10.8.136.209:3128
pip install rembg onnxruntime          # 有 N 卡换 onnxruntime-gpu
```

首次运行自动下载 BiRefNet 模型（973MB），CPU 推理约 **30s/帧**，一张 8 帧 sheet 约 4 分钟。

掩码的用法是**限制**而不是补充：`sil = core | (sil & (mask > 0.5))`——填洞只允许
发生在掩码认为是前景的地方。只做并集（`core |= mask`）等于没接，实测背景误填仍是 100%。
接上后：背景误填 100% → 21.5%/28.2%，浅色美术保住 98.5%/100%。

抠图/分格/帧间质检的思路借鉴 [htdt/godogen](https://github.com/htdt/godogen)
的 `asset-gen`（MIT），阈值按本项目 12 张 sheet 实测重新标定过——
原版的余弦 0.995 死帧线在我们的数据上误报 3/12。
