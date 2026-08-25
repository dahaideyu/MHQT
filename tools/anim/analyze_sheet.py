#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""analyze_sheet.py — sprite sheet 质检（不产出文件，只报告）。

比旧版多三件事：
  1. 分格用投影直方图（gridsplit），并打印用的是哪一档（gutter/bbox/even）——
     旧版写死 W//4 均分，sheet 留白不对称时报出来的 bbox 是错的。
  2. 帧间相似度（framesim）：查死帧和循环接缝——旧版只看 bbox 尺寸一致性，
     模型复制了一帧照样"变异 0.2%"一片绿。
  3. 前景判定用 matting 的连续 alpha 下界，跟 finalize_sheet 同一套口径，
     两个脚本的 fg% 可以直接对得上。

用法: python analyze_sheet.py <sheet.png> [--grid 4x2] [--core-thresh 0.10] [--even-split]
"""
from __future__ import annotations

import argparse
import sys

import numpy as np
from PIL import Image

import framesim
import gridsplit
import matting

matting.use_utf8_stdout()


def main(argv=None):
    p = argparse.ArgumentParser()
    p.add_argument("sheet")
    p.add_argument("--grid", default="4x2")
    p.add_argument("--core-thresh", type=float, default=matting.CORE_THRESH)
    p.add_argument("--even-split", action="store_true", help="退回整幅均分，对拍旧行为")
    a = p.parse_args(argv)
    cols, rows = (int(v) for v in a.grid.lower().split("x"))

    img01, flat = matting.load_rgb01(a.sheet)
    H, W = img01.shape[:2]
    bg = matting.sample_bg_color(img01)
    alpha = matting.alpha_from_bg(img01, bg)
    fg = alpha >= a.core_thresh
    print(f"sheet {W}x{H}  bg(四角中位)={tuple(int(round(v*255)) for v in bg)}  grid {cols}x{rows}")
    print(f"背景占比: {(~fg).mean()*100:.1f}%  (core_thresh={a.core_thresh})")

    if a.even_split:
        xb = [(W * i // cols, W * (i + 1) // cols) for i in range(cols)]
        yb = [(H * i // rows, H * (i + 1) // rows) for i in range(rows)]
        method = "even(强制)"
        print(f"[grid] {method} cell={W//cols}x{H//rows}")
    else:
        xb, yb, method = gridsplit.detect_grid(fg, cols, rows)

    print(f"\n{'cell':>8} {'fg%':>6} {'bbox wxh':>12} {'center':>11} {'foot_y':>7}")
    fg_pcts, bws, bhs, footys, frames = [], [], [], [], []
    for idx, cx, cy, (x0, y0, x1, y1) in gridsplit.cells(xb, yb):
        sub = fg[y0:y1, x0:x1]
        cw, ch = x1 - x0, y1 - y0
        n = int(sub.sum())
        if n == 0:
            print(f"  {idx+1}({cx},{cy})  EMPTY")
            frames.append(Image.new("RGBA", (cw, ch), (0, 0, 0, 0)))
            continue
        ys, xs = np.where(sub)
        bw, bh = int(xs.max() - xs.min() + 1), int(ys.max() - ys.min() + 1)
        fg_pcts.append(n * 100.0 / (cw * ch)); bws.append(bw); bhs.append(bh)
        footys.append(int(ys.max()))
        print(f"  {idx+1}({cx},{cy}) {n*100.0/(cw*ch):6.1f} {bw}x{bh:<8} "
              f"{int(xs.mean())},{int(ys.mean())}   {int(ys.max()):>5}")
        frames.append(flat.crop((x0, y0, x1, y1)))

    if fg_pcts:
        print(f"\n角色占比 mean={np.mean(fg_pcts):.1f}% std={np.std(fg_pcts):.1f}%")
        print(f"bbox宽 变异={np.std(bws)/np.mean(bws)*100:.1f}%  "
              f"高 变异={np.std(bhs)/np.mean(bhs)*100:.1f}%")
        spread = max(footys) - min(footys)
        print(f"脚底y: {footys}  极差={spread}px "
              f"({'对齐良好' if spread <= 12 else '偏移明显，finalize 会按脚底重对齐'})")

    print(f"\n帧间质检 (分格={method}):")
    lines, bad = framesim.check(frames)
    for ln in lines:
        print(ln)
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
