#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""gridsplit.py — sprite sheet 分格：投影直方图找真实的帧边界，而不是整幅均分。

为什么不用 W//4：模型出的 sheet 四周留白往往不对称，或整体内容偏移几十像素；
按整幅均分会**系统性地**把边上那一列的角色切掉一条。这个坑本项目在截图质检里
已经踩过两次（见 cerebrum 2026-08-17 续4/续5：世界空间网格 ≠ 屏幕均匀格子，
"永远先算内容 bbox 再在 bbox 内分格"）。godogen 的 grid_slice.py 就是直接
`w // cols`，这里反过来把我们自己的教训做成默认行为。

三档策略，逐级降级：
  gutter — 列/行投影直方图找"空白沟"，取最宽的 cols-1 条沟的中点当切分线（最准）
  bbox   — 沟数不足/切出的格子宽度悬殊：先算整体内容 bbox，在 bbox 内均分
  even   — 内容铺满整幅：退回整幅均分（等价于旧行为）
"""
from __future__ import annotations

import numpy as np


def _runs(empty):
    """把布尔数组里连续 True 的段落切出来 → [(start, end_exclusive), ...]"""
    out = []
    i, n = 0, len(empty)
    while i < n:
        if empty[i]:
            j = i
            while j < n and empty[j]:
                j += 1
            out.append((i, j))
            i = j
        else:
            i += 1
    return out


def _cuts_1d(proj, count, noise, verbose_name=""):
    """一维投影 → count 段的切分点列表（长度 count-1）。失败返回 None。"""
    if count <= 1:
        return []
    empty = proj <= noise
    gutters = [(a, b) for a, b in _runs(empty) if a > 0 and b < len(proj)]  # 去掉首尾外边距
    if len(gutters) < count - 1:
        return None
    gutters.sort(key=lambda g: g[1] - g[0], reverse=True)
    picked = sorted(gutters[:count - 1])
    return [(a + b) // 2 for a, b in picked]


def _bounds_from_cuts(lo, hi, cuts):
    edges = [lo] + list(cuts) + [hi]
    return [(edges[i], edges[i + 1]) for i in range(len(edges) - 1)]


def detect_grid(fg, cols, rows, noise_frac=0.002, max_skew=2.0, verbose=True):
    """fg: bool array (H, W)，True=前景。返回 (xbounds, ybounds, method)。

    xbounds/ybounds 为 [(start, end_exclusive), ...]，长度分别是 cols / rows。
    """
    h, w = fg.shape
    if not fg.any():
        return (_bounds_from_cuts(0, w, [w * i // cols for i in range(1, cols)]),
                _bounds_from_cuts(0, h, [h * i // rows for i in range(1, rows)]),
                "even(空图)")

    col_proj = fg.sum(axis=0)
    row_proj = fg.sum(axis=1)
    xc = _cuts_1d(col_proj, cols, max(1, int(h * noise_frac)))
    yc = _cuts_1d(row_proj, rows, max(1, int(w * noise_frac)))

    if xc is not None and yc is not None:
        xb = _bounds_from_cuts(0, w, xc)
        yb = _bounds_from_cuts(0, h, yc)
        cw = [b - a for a, b in xb]
        ch = [b - a for a, b in yb]
        skew = max(max(cw) / max(1, min(cw)), max(ch) / max(1, min(ch)))
        if skew <= max_skew:
            if verbose:
                print(f"[grid] gutter 分格 cols={cw} rows={ch} (skew={skew:.2f})")
            return xb, yb, "gutter"
        if verbose:
            print(f"[grid] gutter 切出的格子宽度悬殊 skew={skew:.2f} > {max_skew}，降级 bbox 均分")

    ys, xs = np.where(fg)
    x0, x1 = int(xs.min()), int(xs.max()) + 1
    y0, y1 = int(ys.min()), int(ys.max()) + 1
    full = (x0 == 0 and y0 == 0 and x1 == w and y1 == h)
    method = "even" if full else "bbox"
    xb = _bounds_from_cuts(x0, x1, [x0 + (x1 - x0) * i // cols for i in range(1, cols)])
    yb = _bounds_from_cuts(y0, y1, [y0 + (y1 - y0) * i // rows for i in range(1, rows)])
    if verbose:
        print(f"[grid] {method} 分格 内容bbox=({x0},{y0})-({x1},{y1}) "
              f"cell≈{(x1-x0)//cols}x{(y1-y0)//rows}")
    return xb, yb, method


def cells(xb, yb):
    """按阅读顺序（先左右后上下）产出 (idx, col, row, (x0,y0,x1,y1))。"""
    for r, (y0, y1) in enumerate(yb):
        for c, (x0, x1) in enumerate(xb):
            yield r * len(xb) + c, c, r, (x0, y0, x1, y1)
