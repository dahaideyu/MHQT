#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""contact_sheet_walk.py — 把 12 个职业的 walk sheet 拼成一张质检大图。
每个职业一行 8 帧（缩到 96x144），左侧贴文件名标签。
"""
import os, glob
from PIL import Image, ImageDraw

CLASSES = r"D:\Projects\MHQT\client\AetherwingGodot\art\Classes"
OUT = r"D:\Projects\MHQT\tools\anim\prompts\_contact_sheet.png"

HF, VF = 4, 2
CW, CH = 96, 144            # 缩略帧
LABEL_W = 150
GAP = 4
BG = (90, 90, 90)           # 中灰底凸显透明区

stems = ["app_class_" + s + "_walk.png" for s in
         ["tiewufeng","chunzhique","fentianjin","haiguanlan","luochaoyin","muxingge",
          "panlingyu","suanjiuzhang","tianxuanji","yanbudong","yanxiaoli","yaoqingsuo"]]
stems = [s for s in stems if os.path.exists(os.path.join(CLASSES, s))]

W = LABEL_W + HF*CW + GAP*(HF+1)
H = len(stems)*(CH+GAP) + GAP
sheet = Image.new("RGB", (W, H), BG)
d = ImageDraw.Draw(sheet)
for ri, s in enumerate(stems):
    img = Image.open(os.path.join(CLASSES, s)).convert("RGBA")
    iw, ih = img.size
    fw, fh = iw//HF, ih//VF
    y0 = GAP + ri*(CH+GAP)
    d.text((6, y0+CH//2-6), s.replace("app_class_","").replace("_walk.png",""), fill=(255,255,255))
    for fi in range(HF*VF):
        cx, cy = fi % HF, fi // HF
        frame = img.crop((cx*fw, cy*fh, (cx+1)*fw, (cy+1)*fh))
        frame = frame.resize((CW, CH), Image.LANCZOS)
        # 贴到中灰底（透明区显灰）
        x0 = LABEL_W + GAP + cx*(CW+GAP)
        bg_cell = Image.new("RGB", (CW, CH), BG)
        bg_cell.paste(frame, (0,0), frame)
        sheet.paste(bg_cell, (x0, y0))
sheet.save(OUT)
print(f"WROTE {OUT} {sheet.size}  ({len(stems)} classes)")
