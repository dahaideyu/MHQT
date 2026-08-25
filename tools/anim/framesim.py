#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""framesim.py — 帧间差异质检：查死帧、动作幅度、循环接缝。

思路来自 godogen 的 find_loop_frame.py（32×32 缩略图 + 余弦相似度找循环点），
但**阈值不能照抄**：那边是从视频连续帧里挑循环点，我们的 walk sheet 是一次性
出的 8 帧且角色居中占比稳定，32×32 余弦相似度永远 >0.94，用 0.995 当"死帧"
线会把"动作幅度小"误判成"复制帧"——本项目 12 张 sheet 实测有 3 张被误报。

所以主判据换成**归一化后帧间平均像素差**（0-255 灰度），余弦相似度只作参考量。
**"动作弱"必须用相对判据，不能钉死绝对值**：第一版把线定在 8.0，那是在"无掩码"抠图的
数据上标的；换成 BiRefNet 掩码后整体像素差下移（tiewufeng min 10.9→7.8），84 个相邻帧里
13% 落到线下，而 p10 恰好就是 7.8——阈值卡在分布的 10 分位上，等于保证永远报 10%。
现在分成两个独立信号：
  ① 帧内不均（相对）：某一步 < 本 sheet 中位数 × 0.55 —— "这一步比其它步明显小"
  ② 整体幅度弱：本 sheet 中位数 < 9.0 —— 按本项目 12 张的中位数分布取下四分位(≈8.75)。
     这是**排序信号不是缺陷线**：它按定义就会点名本批里幅度最小的约 1/4，用来决定
     "重出图先重哪几张"，不置 bad 标志、不影响退出码。
"""
from __future__ import annotations

import numpy as np
from PIL import Image

EMBED = 32
DUP_DIFF = 2.0       # 平均像素差低于此 = 复制帧（绝对判据，几乎逐像素相同）
WEAK_RATIO = 0.55    # 某一步 < 本 sheet 中位数 × 此值 = 这一步明显比别的小（相对判据）
WEAK_SHEET = 9.0     # 整张 sheet 的中位数低于此 = 整体动作幅度偏小
SEAM_JUMP = 2.0      # 接缝差 > 中位数的这个倍数 = 循环处会跳


def _flatten(img, grey=(128, 128, 128)):
    """带 alpha 的合成到中灰再比——不然透明区当黑块会盖过真实差异。"""
    if img.mode == "RGBA":
        base = Image.new("RGB", img.size, grey)
        base.paste(img, (0, 0), img)
        return base
    return img.convert("RGB")


def embed(img):
    """32×32 归一化特征向量（余弦相似度用，参考量）。"""
    v = np.asarray(_flatten(img).resize((EMBED, EMBED), Image.LANCZOS),
                   dtype=np.float32).flatten()
    return v / (np.linalg.norm(v) + 1e-8)


def similarity_matrix(frames):
    e = np.stack([embed(f) for f in frames])
    return e @ e.T


def _luma(img):
    return np.asarray(_flatten(img).convert("L"), dtype=np.float64)


def _lumas(frames):
    """统一到首帧尺寸的灰度数组——gutter 分格出的格子宽度可能差几像素，
    直接相减会 broadcast 报错。"""
    size = frames[0].size
    return [_luma(f if f.size == size else f.resize(size, Image.LANCZOS)) for f in frames]


def frame_diffs(frames):
    """相邻帧（含末→首）平均像素差，长度 = 帧数。"""
    lum = _lumas(frames)
    n = len(lum)
    return [float(np.abs(lum[i] - lum[(i + 1) % n]).mean()) for i in range(n)]


def check(frames, dup_diff=DUP_DIFF, weak_ratio=WEAK_RATIO, weak_sheet=WEAK_SHEET,
          seam_jump=SEAM_JUMP):
    """→ (报告行列表, 是否有硬问题)。frames 按播放顺序，最后一帧循环回第一帧。"""
    n = len(frames)
    if n < 3:
        return ["  帧数不足，跳过帧间质检"], False
    lum = _lumas(frames)
    d = [float(np.abs(lum[i] - lum[(i + 1) % n]).mean()) for i in range(n)]
    adj, seam = d[:-1], d[-1]
    sim = similarity_matrix(frames)
    lines, bad = [], False

    med = float(np.median(adj))

    dups = [(i, i + 1, v) for i, v in enumerate(adj) if v < dup_diff]
    if dups:
        bad = True
        for a, b, v in dups:
            lines.append(f"  死帧: 第{a+1}帧 ≈ 第{b+1}帧 (像素差 {v:.2f} < {dup_diff}) —— 模型复制了一帧")

    floor = med * weak_ratio
    uneven = [(i, i + 1, v) for i, v in enumerate(adj) if dup_diff <= v < floor]
    for a, b, v in uneven:
        lines.append(f"  帧内不均: 第{a+1}→{b+1}帧 像素差 {v:.1f} < 本图中位数 {med:.1f}×{weak_ratio}"
                     f"={floor:.1f} —— 这一步比其它步明显小")
    if med < weak_sheet:
        lines.append(f"  整体幅度弱: 本图中位数 {med:.1f} < {weak_sheet} —— 整张走路幅度偏小，"
                     f"10fps 下像在原地抖")

    lines.append(f"  相邻帧像素差 min={min(adj):.1f} 中位={med:.1f} max={max(adj):.1f}"
                 f"  (余弦 min={min(sim[i, i+1] for i in range(n-1)):.4f})")
    if seam < dup_diff:
        bad = True
        lines.append(f"  循环接缝: 末帧 ≈ 首帧 (像素差 {seam:.2f}) —— 末帧是浪费的重复帧")
    elif seam > med * seam_jump:
        bad = True
        lines.append(f"  循环接缝: 末→首 像素差 {seam:.1f} > 中位数 {med:.1f} 的 {seam_jump}倍 —— 循环处会跳")
    else:
        lines.append(f"  循环接缝: 末→首 像素差 {seam:.1f} (中位数 {med:.1f}) —— 正常")

    far = int(np.argmax([np.abs(f - lum[0]).mean() for f in lum]))
    lines.append(f"  与首帧差异最大: 第{far+1}帧 —— 走路循环里它应落在中段(第{n//2}~{n//2+2}帧)")
    return lines, bad
