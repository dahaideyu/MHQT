#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""finalize_sheet.py — 把模型生成的 sprite sheet 加工成引擎可用的干净逐帧 sheet。

流程：
  1. 读 staging，丢弃模型不可靠的 alpha，flatten 到纯 RGB。
  2. 全图四角检测背景色，**整张 sheet 共用一个背景色**（逐帧各测会漂移，
     导致 8 帧抠图强度不一致）。
  3. 投影直方图分格（gridsplit）——不再盲信 W//4 均分，见 gridsplit.py 抬头说明。
  4. 逐帧软抠图（matting）：连续 alpha + 前景还原，边缘不再有白毛边；
     装了 rembg 时叠 BiRefNet 掩码，救回"角色本身是背景色"的部位。
  5. 归一化：每帧角色等比缩放到统一高度 NORM_H，贴到 FRAME_W×FRAME_H 透明画布，
     水平居中、脚底对齐——消除帧间大小/位置抖动，保证循环流畅。
  6. 重组成 cols×rows 大图并做帧间相似度质检（framesim：死帧 / 循环接缝）。

用法（位置参与旧版兼容）：
  python finalize_sheet.py <staging.png> <out.png> [tol] [frame_w] [frame_h] [norm_h]

  [tol] 是旧版 0-255 的硬抠容差，仍然接受：会换算成 bg_thresh=tol/255。
  不传则用 regime 默认阈值（推荐）。

常用开关：
  --grid 4x2        帧网格（默认 4x2）
  --regime auto|trust|adapt|color   抠图档位（默认 auto）
  --no-mask         强制纯颜色抠图（不调用 rembg，快）
  --even-split      关掉投影直方图，退回整幅均分（对拍旧行为用）
  --bg-thresh / --fg-thresh   手调阈值：残留底色→调小 bg-thresh(0.03)；
                              角色被抠掉→ --regime trust 或调大 fg-thresh(0.30)
  --preview         另存 <out>_qa.png（合成到反差色底，肉眼查透明区）
"""
from __future__ import annotations

import argparse
import sys
from pathlib import Path

import numpy as np
from PIL import Image

import framesim
import gridsplit
import matting

matting.use_utf8_stdout()

ALPHA_BBOX = 16  # 算角色 bbox 的 alpha 下限：软抠图有极淡的边缘，>0 会把 bbox 撑大


def parse_args(argv):
    p = argparse.ArgumentParser(add_help=True)
    p.add_argument("staging")
    p.add_argument("out")
    p.add_argument("tol", nargs="?", type=int, default=None,
                   help="旧版 0-255 硬抠容差；换算为 bg_thresh=tol/255")
    p.add_argument("frame_w", nargs="?", type=int, default=512)
    p.add_argument("frame_h", nargs="?", type=int, default=768)
    p.add_argument("norm_h", nargs="?", type=int, default=700)
    p.add_argument("--grid", default="4x2")
    p.add_argument("--frame", default=None, help="帧尺寸 WxH，等价于位置参 frame_w frame_h（避免被 tol 挤位）")
    p.add_argument("--norm-h", dest="norm_h_opt", type=int, default=None,
                   help="角色归一化高度，等价于位置参 norm_h")
    p.add_argument("--regime", default="auto", choices=["auto", "trust", "adapt", "color"])
    p.add_argument("--no-mask", action="store_true")
    p.add_argument("--even-split", action="store_true")
    p.add_argument("--bg-thresh", type=float, default=None)
    p.add_argument("--fg-thresh", type=float, default=None)
    p.add_argument("--fit", choices=["contain", "height"], default="contain",
                   help="contain=整个角色装进帧内（默认）；height=旧行为，只按高度归一，"
                        "宽的角色左右会被切掉")
    p.add_argument("--pad", type=int, default=8, help="contain 模式左右留白像素")
    p.add_argument("--no-silhouette", action="store_true",
                   help="关掉轮廓约束（只留物理下界 alpha），白底浅色角色会变半透明，仅对拍用")
    p.add_argument("--core-thresh", type=float, default=matting.CORE_THRESH)
    p.add_argument("--preview", action="store_true")
    return p.parse_args(argv)


def main(argv=None):
    a = parse_args(argv)
    if a.frame:
        a.frame_w, a.frame_h = (int(v) for v in a.frame.lower().split("x"))
    if getattr(a, "norm_h_opt", None):
        a.norm_h = a.norm_h_opt
    cols, rows = (int(v) for v in a.grid.lower().split("x"))
    bg_thresh = a.bg_thresh
    if bg_thresh is None and a.tol is not None:
        bg_thresh = a.tol / 255.0
        print(f"[compat] 旧版 tol={a.tol} → bg_thresh={bg_thresh:.3f}")

    # 1-2) 读图 + 全图统一背景色
    img01, flat = matting.load_rgb01(a.staging)
    H, W = img01.shape[:2]
    bg = matting.sample_bg_color(img01)
    print(f"sheet {W}x{H}  bg={tuple(int(round(v*255)) for v in bg)}  grid {cols}x{rows}")

    # 3) 分格：先用便宜的颜色 alpha 当前景掩码跑投影直方图
    coarse = matting.alpha_from_bg(img01, bg) > (bg_thresh if bg_thresh is not None else 0.10)
    if a.even_split:
        xb = [(W * i // cols, W * (i + 1) // cols) for i in range(cols)]
        yb = [(H * i // rows, H * (i + 1) // rows) for i in range(rows)]
        method = "even(强制)"
        print(f"[grid] {method} cell={W//cols}x{H//rows}")
    else:
        xb, yb, method = gridsplit.detect_grid(coarse, cols, rows)

    # 4-5) 逐帧抠图 + 归一化
    frames, stats, heights = [], [], []
    clipped_px = 0
    for idx, cx, cy, (x0, y0, x1, y1) in gridsplit.cells(xb, yb):
        cell01 = img01[y0:y1, x0:x1]
        cell_pil = flat.crop((x0, y0, x1, y1))
        rgba, info = matting.cutout(cell01, cell_pil, regime=a.regime,
                                    bg_thresh=bg_thresh, fg_thresh=a.fg_thresh,
                                    bg_color=bg, use_mask=not a.no_mask,
                                    silhouette=not a.no_silhouette,
                                    core_thresh=a.core_thresh, verbose=False)
        alpha = rgba[:, :, 3]
        ys, xs = np.where(alpha >= ALPHA_BBOX)
        if len(xs) == 0:
            print(f"  警告: 帧{idx+1}({cx},{cy}) 无角色像素（全被当背景抠掉）")
            frames.append(Image.new("RGBA", (a.frame_w, a.frame_h), (0, 0, 0, 0)))
            stats.append(None)
            continue
        bx0, bx1, by0, by1 = int(xs.min()), int(xs.max()), int(ys.min()), int(ys.max())
        char = Image.fromarray(rgba).crop((bx0, by0, bx1 + 1, by1 + 1))
        bw, bh = char.size
        stats.append((bw, bh, info["regime"], info["semi"]))

        # 等高归一化会把宽角色切掉：bh→norm_h 的放大倍数同样作用在宽上，
        # 512 宽的帧里 bw*scale 经常超过 512（12 张 sheet 无一幸免，yanbudong
        # 左边缘 478 行被切）。contain 模式再受一道宽度约束。
        scale_h = a.norm_h / bh
        scale = min(scale_h, (a.frame_w - 2 * a.pad) / bw) if a.fit == "contain" else scale_h
        nw, nh = max(1, int(round(bw * scale))), max(1, int(round(bh * scale)))
        if nw > a.frame_w:
            clipped_px = nw - a.frame_w
        char_r = char.resize((nw, nh), Image.LANCZOS)
        canvas = Image.new("RGBA", (a.frame_w, a.frame_h), (0, 0, 0, 0))
        canvas.paste(char_r, ((a.frame_w - nw) // 2, a.frame_h - nh), char_r)
        frames.append(canvas)
        heights.append(nh)

    ok = [s for s in stats if s]
    if ok:
        ws = np.array([s[0] for s in ok], dtype=float)
        hs = np.array([s[1] for s in ok], dtype=float)
        regimes = {}
        for s in ok:
            regimes[s[2]] = regimes.get(s[2], 0) + 1
        print(f"原始角色 bbox 宽 mean={ws.mean():.0f} 变异={ws.std()/ws.mean()*100:.1f}%  "
              f"高 mean={hs.mean():.0f} 变异={hs.std()/hs.mean()*100:.1f}%")
        print(f"抠图档位: {regimes}  半透明像素/帧 mean={np.mean([s[3] for s in ok]):.0f}")
    if heights:
        avg_h = sum(heights) / len(heights)
        if a.fit == "contain" and avg_h < a.norm_h - 2:
            print(f"[fit] contain: 受帧宽 {a.frame_w} 限制，角色实际高 ~{avg_h:.0f}px "
                  f"(<norm_h {a.norm_h})，但左右不再被切")
    if clipped_px:
        print(f"[fit] 警告: height 模式下角色宽超出帧 {clipped_px}px，左右各切 {clipped_px//2}px")
    print(f"归一化后每帧 {a.frame_w}x{a.frame_h} 角色~{int(sum(heights)/len(heights)) if heights else a.norm_h}px高"
          f"  -> sheet {cols*a.frame_w}x{rows*a.frame_h}  (分格={method})")

    # 6) 重组 + 质检
    sheet = Image.new("RGBA", (cols * a.frame_w, rows * a.frame_h), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.paste(f, ((i % cols) * a.frame_w, (i // cols) * a.frame_h), f)
    out_path = Path(a.out)
    sheet.save(out_path)
    print(f"WROTE {out_path}  {sheet.size}")

    print("帧间质检:")
    lines, bad = framesim.check(frames)
    for ln in lines:
        print(ln)

    if a.preview:
        p = matting.qa_preview(np.asarray(sheet), out_path, bg)
        print(f"QA 预览: {p}")
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
