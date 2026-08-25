#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""matting.py — 立绘/精灵图去底与前景还原的公共模块。

替代原来"硬阈值二值抠图"的做法。核心三步：

  1. 四角中位数估背景色（比均值抗角落噪点/水印）。
  2. 由合成方程反解**连续** alpha：pixel = a*fg + (1-a)*bg，fg∈[0,1]
     → 每个通道给出 a 的物理下界，取三通道最大值。边缘天然抗锯齿，
     不再是 0/255 二值台阶。
  3. **前景还原**（un-composite）：fg = (pixel - (1-a)*bg) / a
     —— 半透明边缘像素里混着底色，不还原就是肉眼可见的白边/毛边。
     旧的硬抠没有这一步，这是白底立绘"描边发白"的真正原因。

可选第四步：装了 rembg 时用 BiRefNet 软掩码兜底，解决"角色本身就是背景色"
（白袍白底、黑甲黑底）被误抠成空洞的问题。没装 rembg 自动退化为纯颜色抠图，
只依赖 PIL + numpy，不影响现有流程。

    pip install rembg onnxruntime        # CPU
    pip install rembg onnxruntime-gpu    # 有 N 卡时

三种 regime（按掩码覆盖率自动选）：
  trust — 掩码可信：掩码内像素永不被抠掉，掩码外激进去底
  adapt — 掩码偏大（背景泄漏）：阈值按掩码强度插值，前景里的底色像素仍可被抠
  color — 掩码失效（<5% 或 >阈值）：只用颜色抠图

借鉴 htdt/godogen 的 asset-gen/rembg_matting.py (MIT)，按本项目流程改写。
"""
from __future__ import annotations

import sys

import numpy as np
from PIL import Image, ImageFilter

# 掩码覆盖率 → regime 判定
MASK_MIN_PCT = 5.0     # 低于此比例视为掩码失效
MASK_MAX_PCT = 70.0    # 高于此比例视为掩码吃进了背景
MASK_MIN_PX = 100      # 前景像素绝对下限

DEFAULTS = {
    "trust": {"bg": 0.05, "fg": 1.00},
    "adapt": {"bg": 0.05, "fg": 0.20},
    "color": {"bg": 0.10, "fg": 0.10},
}

_SESSION = None
_SESSION_TRIED = False


# ---------------------------------------------------------------- 读图

def load_rgb01(path, flatten_to=(255, 255, 255)):
    """读图 → (float01 的 RGB array, 已 flatten 的 PIL RGB 图)。

    模型（gpt-image / imagegen）返回的 alpha 不可靠，一律丢弃：
    RGBA 先合成到 flatten_to（默认白），再当作纯 RGB 处理。
    """
    src = Image.open(path)
    if src.mode == "RGBA":
        base = Image.new("RGB", src.size, flatten_to)
        base.paste(src, (0, 0), src)
        flat = base
    else:
        flat = src.convert("RGB")
    arr = np.asarray(flat, dtype=np.float64) / 255.0
    return arr, flat


def sample_bg_color(img01, patch=12):
    """四角 patch×patch 的**中位数**作为背景色（0-1）。

    godogen 用均值，这里沿用本项目原有的中位数——角落偶有噪点/压缩块时更稳。
    """
    c = np.concatenate([
        img01[:patch, :patch].reshape(-1, 3),
        img01[:patch, -patch:].reshape(-1, 3),
        img01[-patch:, :patch].reshape(-1, 3),
        img01[-patch:, -patch:].reshape(-1, 3),
    ])
    return np.median(c, axis=0)


# ---------------------------------------------------------------- 抠图核心

def alpha_from_bg(img01, bg01):
    """由合成方程反解 alpha 的物理下界（连续值，非二值）。

    pixel = a*fg + (1-a)*bg，fg∈[0,1]：
      fg=1 → a >= (pixel - bg) / (1 - bg)
      fg=0 → a >= (bg - pixel) / bg
    三通道取最大 = 最紧的下界。
    """
    diff = img01 - bg01[None, None, :]
    alpha = np.zeros(img01.shape[:2], dtype=np.float64)
    for c in range(3):
        if 1.0 - bg01[c] > 0.05:
            alpha = np.maximum(alpha, np.maximum(diff[:, :, c], 0.0) / (1.0 - bg01[c]))
        if bg01[c] > 0.05:
            alpha = np.maximum(alpha, np.maximum(-diff[:, :, c], 0.0) / bg01[c])
    return np.clip(alpha, 0.0, 1.0)


def recover_foreground(img01, alpha, bg01):
    """反解前景色：fg = (pixel - (1-a)*bg) / a —— 去掉边缘残留底色。"""
    a = alpha[:, :, None]
    bg = bg01[None, None, :]
    safe = np.where(a > 0.02, a, 1.0)
    fg = np.clip((img01 - (1.0 - a) * bg) / safe, 0.0, 1.0)
    fg[alpha < 0.02] = 0.0
    return fg


# ---------------------------------------------------------------- 可选软掩码

def get_session(model="birefnet-general"):
    """惰性创建 rembg session；未安装则返回 None（只打印一次提示）。"""
    global _SESSION, _SESSION_TRIED
    if _SESSION_TRIED:
        return _SESSION
    _SESSION_TRIED = True
    try:
        from rembg import new_session
        import onnxruntime as ort
    except ImportError:
        print("[matting] 未装 rembg，退化为纯颜色抠图"
              "（pip install rembg onnxruntime 可启用软掩码）", file=sys.stderr)
        return None
    avail = ort.get_available_providers()
    providers = (["CUDAExecutionProvider", "CPUExecutionProvider"]
                 if "CUDAExecutionProvider" in avail else ["CPUExecutionProvider"])
    _SESSION = new_session(model, providers=providers)
    # get_available_providers() 只说明"编译进去了"，不代表能初始化——装了 onnxruntime-gpu
    # 但缺 CUDA 运行时 DLL 时它照样列出 CUDAExecutionProvider，然后**静默退回 CPU**。
    # 必须问已建好的 session 用的到底是什么，否则会误以为在跑 GPU（实测同一张图 132s vs 130s）。
    inner = getattr(_SESSION, "inner_session", None) or getattr(_SESSION, "session", None)
    actual = inner.get_providers() if inner is not None else providers
    if "CUDAExecutionProvider" in providers and "CUDAExecutionProvider" not in actual:
        print("[matting] 警告: onnxruntime-gpu 已装但 CUDA 初始化失败，实际在跑 CPU。"
              "多半缺 CUDA 运行时 DLL：pip install nvidia-cudnn-cu13 nvidia-cublas-cu13",
              file=sys.stderr)
    print(f"[matting] rembg {model} 实际 provider={actual[0]}", file=sys.stderr)
    return _SESSION


def soft_mask(img_pil):
    """BiRefNet 软掩码（0-1 float）；未装 rembg 返回 None。"""
    sess = get_session()
    if sess is None:
        return None
    from rembg import remove
    m = remove(img_pil, session=sess, only_mask=True, post_process_mask=False)
    return np.asarray(m, dtype=np.float64) / 255.0


def detect_regime(mask):
    if mask is None:
        return "color"
    fg_px = int((mask > 0.5).sum())
    pct = fg_px / mask.size * 100
    if fg_px < MASK_MIN_PX or pct < MASK_MIN_PCT:
        return "color"
    if pct > MASK_MAX_PCT:
        return "adapt"
    return "trust"


# ---------------------------------------------------------------- 形态学

CORE_THRESH = 0.10   # 二值轮廓阈值：alpha 下界高于它才算"确定是角色"
MIN_BLOB = 64        # 小于这个像素数的孤立块当噪点丢掉


def _morph(mask, radius, kind):
    """PIL 的 Min/MaxFilter 当腐蚀/膨胀用（3x3 = 1px）。"""
    im = Image.fromarray((mask * 255).astype(np.uint8), "L")
    size = 2 * radius + 1
    f = ImageFilter.MinFilter(size) if kind == "erode" else ImageFilter.MaxFilter(size)
    return np.asarray(im.filter(f)) > 127


def erode(mask, radius=1):
    return _morph(mask, radius, "erode")


def dilate(mask, radius=1):
    return _morph(mask, radius, "dilate")


def fill_holes(mask):
    """填内部空洞：救回"和背景同色"的角色内部（白袍白底、浅甲白底）。

    有 scipy 用 binary_fill_holes；没有就从四周边界对背景做 flood fill，
    没被填到的背景块即空洞。
    """
    try:
        from scipy import ndimage
        return ndimage.binary_fill_holes(mask)
    except ImportError:
        pass
    from PIL import ImageDraw
    h, w = mask.shape
    bgm = Image.fromarray((~mask).astype(np.uint8) * 255, "L")
    border = [(x, 0) for x in range(w)] + [(x, h - 1) for x in range(w)] +              [(0, y) for y in range(h)] + [(w - 1, y) for y in range(h)]
    for pt in border:
        if bgm.getpixel(pt) == 255:
            ImageDraw.floodfill(bgm, pt, 128)
    reached = np.asarray(bgm) == 128
    return ~reached


def despeckle(mask, min_area=MIN_BLOB):
    """丢掉面积过小的孤立连通块（JPEG 噪点、水印残渣）。无 scipy 则原样返回。"""
    try:
        from scipy import ndimage
    except ImportError:
        return mask
    lab, n = ndimage.label(mask)
    if n == 0:
        return mask
    areas = ndimage.sum(mask, lab, range(1, n + 1))
    keep = np.zeros(n + 1, dtype=bool)
    keep[1:] = areas >= min_area
    return keep[lab]


# ---------------------------------------------------------------- 主入口

def cutout(img01, img_pil=None, regime="auto", bg_thresh=None, fg_thresh=None,
           bg_color=None, use_mask=True, silhouette=True, core_thresh=CORE_THRESH,
           verbose=True):
    """去底 → (RGBA uint8 array, info dict)。

    img01     : float01 RGB array
    img_pil   : 对应的 PIL 图（给 rembg 用；None 则不取掩码）
    bg_color  : 指定背景色（0-1）。整批处理时传同一个值，避免逐帧漂移。
    use_mask  : False 强制纯颜色抠图（快，无需 rembg）
    silhouette: 轮廓约束（见下），关掉就是 godogen 原版行为
    """
    h, w = img01.shape[:2]
    bg = sample_bg_color(img01) if bg_color is None else np.asarray(bg_color, dtype=np.float64)

    alpha_color = alpha_from_bg(img01, bg)

    mask = None
    if use_mask and img_pil is not None:
        mask = soft_mask(img_pil)

    if regime == "auto":
        regime = detect_regime(mask)
    elif regime != "color" and mask is None:
        regime = "color"  # 指定了 trust/adapt 但没掩码可用

    bt = DEFAULTS[regime]["bg"] if bg_thresh is None else bg_thresh
    ft = DEFAULTS[regime]["fg"] if fg_thresh is None else fg_thresh

    if regime == "color":
        alpha = alpha_color
    elif regime == "trust":
        # 掩码内像素永不误杀；掩码外（<0.05）无条件按颜色 alpha 走
        is_bg = (alpha_color < bt) | (mask < 0.05)
        alpha = np.where(is_bg, alpha_color, np.maximum(alpha_color, mask))
    else:  # adapt
        thresh = bt + mask * (ft - bt)
        is_bg = alpha_color < thresh
        alpha = np.where(is_bg, alpha_color, np.maximum(alpha_color, mask))

    # 轮廓约束——纯颜色 alpha 只是"物理下界"，两头都不好看：
    #   浅色角色在白底上内部会被算成半透明（实测铁武锋 walk：硬抠前景 39.1%，
    #   但 alpha>=0.9 只有 4.7%，等于把人抠成了鬼影）；
    #   背景侧又留着 0<alpha<阈值 的灰雾（背景像素 5.8% 非零）。
    # 做法：二值 core → 填洞（救"和底同色"的内部）→ 去噪点 →
    #   腐蚀 1px 的内部强制不透明，膨胀 1px 之外一律清零，
    #   只有边界那一环保留连续 alpha，抗锯齿和干净背景两头都要。
    if silhouette:
        core = alpha_color >= core_thresh
        if mask is not None and regime != "color":
            core = core | (mask > 0.5)
        sil = despeckle(fill_holes(core))
        # fill_holes 会把**所有**封闭区域填掉，分不清"白衣服"和"被轮廓围住的背景"
        # （树枝与脸之间、两腿之间）——几何上一模一样，颜色/面积也分不开。
        # 有掩码时就交给语义判断：填洞只允许发生在掩码认为是前景的地方，
        # 掩码说是背景的封闭区域保持透明。没掩码时只能全填（会多填一点背景）。
        if mask is not None and regime != "color":
            sil = core | (sil & (mask > 0.5))
        alpha = np.maximum(alpha, erode(sil, 1).astype(np.float64))
        alpha = np.where(dilate(sil, 1), alpha, 0.0)

    alpha = np.where(alpha < 0.01, 0.0, alpha)
    fg = recover_foreground(img01, alpha, bg)

    out = np.zeros((h, w, 4), dtype=np.uint8)
    out[:, :, :3] = (fg * 255).clip(0, 255).astype(np.uint8)
    out[:, :, 3] = (alpha * 255).clip(0, 255).astype(np.uint8)

    a8 = out[:, :, 3]
    info = {
        "size": (w, h),
        "bg_rgb": tuple(int(round(v * 255)) for v in bg),
        "bg_color01": bg,
        "regime": regime,
        "silhouette": silhouette,
        "bg_thresh": bt,
        "fg_thresh": ft,
        "mask_pct": None if mask is None else float((mask > 0.5).sum()) / mask.size * 100,
        "opaque": int((a8 == 255).sum()),
        "transparent": int((a8 == 0).sum()),
        "semi": int(((a8 > 0) & (a8 < 255)).sum()),
    }
    if verbose:
        mp = "无" if info["mask_pct"] is None else f"{info['mask_pct']:.1f}%"
        print(f"[matting] {w}x{h} bg={info['bg_rgb']} regime={regime} "
              f"(bg_thresh={bt} fg_thresh={ft}) 掩码前景={mp} "
              f"不透明={info['opaque']} 半透明={info['semi']} 透明={info['transparent']}")
    return out, info


def qa_preview(rgba, out_path, bg_color01):
    """合成到反差色底上存一张 _qa 图——透明区肉眼可查（不然只能看见白底看不出有没有抠干净）。"""
    lum = 0.299 * bg_color01[0] + 0.587 * bg_color01[1] + 0.114 * bg_color01[2]
    solid = (0, 0, 0) if lum > 0.5 else (255, 255, 255)
    im = Image.fromarray(rgba)
    layer = Image.new("RGBA", im.size, solid + (255,))
    layer.paste(im, (0, 0), im)
    p = out_path.with_stem(out_path.stem + "_qa") if hasattr(out_path, "with_stem") else out_path
    layer.convert("RGB").save(p)
    return p


def use_utf8_stdout():
    """把 stdout/stderr 强制成 UTF-8。

    Git Bash / 老 cmd 下 Python 默认拿 cp1252，脚本里的中文一打印就
    UnicodeEncodeError（连 --help 都会崩）。所有入口脚本开头调一次。
    """
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            try:
                stream.reconfigure(encoding="utf-8", errors="replace")
            except Exception:
                pass
