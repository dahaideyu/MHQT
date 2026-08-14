#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""finalize_sheet.py — 把 codex 生成的 sprite sheet 加工成引擎可用的干净逐帧 sheet。

流程：
  1. 读 staging，丢弃模型不可靠的 alpha，flatten 到纯 RGB。
  2. 从四角自动检测背景色（gpt-image-2 通常出白底），硬抠（容差可调）→ alpha。
  3. 按 4×2 拆 8 帧；每帧裁到角色 bbox。
  4. 归一化：把每帧角色等比缩放到统一高度 NORM_H，贴到 FRAME_W×FRAME_H 透明画布，
     水平居中、脚底对齐——消除帧间大小/位置抖动，保证循环流畅。
  5. 重组成 4×2 大图（=4*FRAME_W × 2*FRAME_H），保存到 out。

用法：python finalize_sheet.py <staging.png> <out.png> [tolerance] [frame_w] [frame_h] [norm_h]
默认 tolerance=16 frame=512x768 norm_h=700（2:3 帧匹配立绘比例）。
"""
import sys
from PIL import Image
import numpy as np

STAGING = sys.argv[1]
OUT = sys.argv[2]
TOL = int(sys.argv[3]) if len(sys.argv) > 3 else 16
FRAME_W = int(sys.argv[4]) if len(sys.argv) > 4 else 512
FRAME_H = int(sys.argv[5]) if len(sys.argv) > 5 else 768
NORM_H = int(sys.argv[6]) if len(sys.argv) > 6 else 700
HF, VF = 4, 2

# 1) flatten → RGB
src = Image.open(STAGING)
if src.mode == "RGBA":
    bg = Image.new("RGB", src.size, (255, 255, 255))
    bg.paste(src, (0, 0), src)
    flat = bg
else:
    flat = src.convert("RGB")
arr = np.array(flat).astype(int)
W, Hh = flat.size

# 2) 自动检测背景色（四角中位数）+ 硬抠
patch = 12
corners = np.concatenate([
    arr[:patch, :patch].reshape(-1, 3), arr[:patch, -patch:].reshape(-1, 3),
    arr[-patch:, :patch].reshape(-1, 3), arr[-patch:, -patch:].reshape(-1, 3)])
bgc = tuple(int(np.median(corners[:, c])) for c in range(3))
dist = np.abs(arr - np.array(bgc)).max(axis=2)
is_bg = dist <= TOL
fg = ~is_bg
print(f"bg={bgc} tol={TOL}  bg%={is_bg.mean()*100:.1f}  fg%={fg.mean()*100:.1f}")

# 给 flat 上 alpha（硬抠）
rgba = flat.convert("RGBA")
alpha = np.where(is_bg, 0, 255).astype("uint8")
rgba.putalpha(Image.fromarray(alpha, "L"))

# 3) 4×2 拆帧
cw, ch = W // HF, Hh // VF
frames = []
stats = []
for vy in range(VF):
    for vx in range(HF):
        cell = rgba.crop((vx*cw, vy*ch, (vx+1)*cw, (vy+1)*ch))
        a = np.array(cell)[..., 3]
        ys, xs = np.where(a > 0)
        if len(xs) == 0:
            print(f"  警告: 帧({vx},{vy}) 无角色像素（全被当背景抠掉）")
            frames.append(Image.new("RGBA", (FRAME_W, FRAME_H), (0, 0, 0, 0)))
            stats.append((0, 0)); continue
        x0, x1, y0, y1 = xs.min(), xs.max(), ys.min(), ys.max()
        char = cell.crop((x0, y0, x1+1, y1+1))
        stats.append((int(x1-x0+1), int(y1-y0+1)))
        # 4) 归一化：缩放到 NORM_H 高，贴到 FRAME_W×FRAME_H 画布，居中+脚底对齐
        cw2, ch2 = char.size
        scale = NORM_H / ch2
        nw = max(1, int(round(cw2 * scale)))
        nh = NORM_H
        char_r = char.resize((nw, nh), Image.LANCZOS)
        canvas = Image.new("RGBA", (FRAME_W, FRAME_H), (0, 0, 0, 0))
        ox = (FRAME_W - nw) // 2
        oy = FRAME_H - nh  # 脚底对齐
        canvas.paste(char_r, (ox, oy), char_r)
        frames.append(canvas)

ws = [s[0] for s in stats]; hs_ = [s[1] for s in stats]
nz = [s for s in stats if s != (0, 0)]
if nz:
    mw = np.mean([s[0] for s in nz]); mh = np.mean([s[1] for s in nz])
    print(f"原始角色 bbox 宽 mean={mw:.0f} 变异={np.std([s[0] for s in nz])/mw*100:.1f}%  "
          f"高 mean={mh:.0f} 变异={np.std([s[1] for s in nz])/mh*100:.1f}%")
print(f"归一化后每帧 {FRAME_W}x{FRAME_H} 角色~{NORM_H}px高  -> sheet {HF*FRAME_W}x{VF*FRAME_H}")

# 5) 重组成 4×2
sheet = Image.new("RGBA", (HF*FRAME_W, VF*FRAME_H), (0, 0, 0, 0))
for i, f in enumerate(frames):
    vx, vy = i % HF, i // HF
    sheet.paste(f, (vx*FRAME_W, vy*FRAME_H), f)
sheet.save(OUT)
print(f"WROTE {OUT}  {sheet.size}")
