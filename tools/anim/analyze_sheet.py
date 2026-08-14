#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""分析 sprite sheet：从四角自动检测背景色，逐帧报告角色 bbox 一致性。
忽略模型返回的不可靠 alpha，只用 RGB。"""
import sys
from PIL import Image
import numpy as np

STAGING = sys.argv[1] if len(sys.argv) > 1 else r"D:\Projects\MHQT\client\AetherwingGodot\art\_staging\app_class_tiewufeng_walk.png"
HF, VF = 4, 2

im = Image.open(STAGING).convert("RGB")
W, H = im.size
arr = np.array(im).astype(int)
# 四角采样背景色
patch = 12
corners = np.concatenate([
    arr[:patch,:patch].reshape(-1,3), arr[:patch,-patch:].reshape(-1,3),
    arr[-patch:,:patch].reshape(-1,3), arr[-patch:,-patch:].reshape(-1,3)])
bg = tuple(int(np.median(corners[:,c])) for c in range(3))
print(f"sheet {W}x{H}  bg(corners median)={bg}  grid {HF}x{VF} cell {W//HF}x{H//VF}")

dist = np.abs(arr - np.array(bg)).max(axis=2)  # 到背景色的最大通道差
TOL = int(sys.argv[2]) if len(sys.argv) > 2 else 28
is_bg = dist <= TOL
print(f"背景(容差{TOL})占比: {is_bg.mean()*100:.1f}%")

cw, ch = W // HF, H // VF
print(f"\n{'cell':>6} {'fg%':>6} {'bbox wxh':>10} {'center':>10} {'foot_y':>7}")
fg_pcts=[]; bws=[]; bhs=[]; footys=[]
for vy in range(VF):
    for vx in range(HF):
        x0,y0 = vx*cw, vy*ch
        fg = ~is_bg[y0:y0+ch, x0:x0+cw]
        n = int(fg.sum())
        if n==0:
            print(f"  ({vx},{vy})  EMPTY"); continue
        ys,xs = np.where(fg)
        bw=int(xs.max()-xs.min()+1); bh=int(ys.max()-ys.min()+1)
        fg_pcts.append(n*100.0/(cw*ch)); bws.append(bw); bhs.append(bh)
        footys.append(int(ys.max()))
        print(f"  ({vx},{vy}) {n*100.0/(cw*ch):6.1f} {bw}x{bh:<5} {int(xs.mean())},{int(ys.mean())}  {int(ys.max())}")

if fg_pcts:
    import numpy as _np
    print(f"\n角色占比 mean={_np.mean(fg_pcts):.1f}% std={_np.std(fg_pcts):.1f}%")
    print(f"bbox宽 变异={_np.std(bws)/_np.mean(bws)*100:.1f}%  高 变异={_np.std(bhs)/_np.mean(bhs)*100:.1f}%")
    print(f"脚底y: {footys}  (越接近越对齐)")
