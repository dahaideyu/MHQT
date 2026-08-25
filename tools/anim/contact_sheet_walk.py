#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""contact_sheet_walk.py — 把一批 walk sheet 拼成一张质检大图。
每个 sheet 一行 8 帧（缩到 96x144），左侧贴文件名标签，中灰底凸显透明区。

用法: python contact_sheet_walk.py [源目录] [输出png] [--grid 4x2] [--bg 90]
默认源目录 = art/Classes，输出 = tools/anim/prompts/_contact_sheet.png
"""
from __future__ import annotations

import argparse
import glob
import os

from PIL import Image, ImageDraw

import matting

matting.use_utf8_stdout()

DEFAULT_SRC = r"D:\Projects\MHQT\client\AetherwingGodot\art\Classes"
DEFAULT_OUT = r"D:\Projects\MHQT\tools\anim\prompts\_contact_sheet.png"
CW, CH, LABEL_W, GAP = 96, 144, 150, 4


def main():
    p = argparse.ArgumentParser()
    p.add_argument("src", nargs="?", default=DEFAULT_SRC)
    p.add_argument("out", nargs="?", default=DEFAULT_OUT)
    p.add_argument("--grid", default="4x2")
    p.add_argument("--pattern", default="*_walk.png")
    p.add_argument("--bg", type=int, default=90, help="底色灰度")
    a = p.parse_args()
    HF, VF = (int(v) for v in a.grid.lower().split("x"))
    BG = (a.bg, a.bg, a.bg)

    files = sorted(glob.glob(os.path.join(a.src, a.pattern)))
    if not files:
        raise SystemExit(f"没有匹配 {a.pattern} 的文件: {a.src}")

    W = LABEL_W + HF * CW + GAP * (HF + 1)
    H = len(files) * (CH + GAP) + GAP
    sheet = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(sheet)
    for ri, path in enumerate(files):
        img = Image.open(path).convert("RGBA")
        iw, ih = img.size
        fw, fh = iw // HF, ih // VF
        y0 = GAP + ri * (CH + GAP)
        name = os.path.basename(path).replace("app_class_", "").replace("_walk.png", "")
        d.text((6, y0 + CH // 2 - 6), name, fill=(255, 255, 255))
        for fi in range(HF * VF):
            cx, cy = fi % HF, fi // HF
            frame = img.crop((cx * fw, cy * fh, (cx + 1) * fw, (cy + 1) * fh)) \
                       .resize((CW, CH), Image.LANCZOS)
            cell = Image.new("RGB", (CW, CH), BG)
            cell.paste(frame, (0, 0), frame)
            sheet.paste(cell, (LABEL_W + GAP + cx * (CW + GAP), y0))
    sheet.save(a.out)
    print(f"WROTE {a.out} {sheet.size}  ({len(files)} 张)")


if __name__ == "__main__":
    main()
