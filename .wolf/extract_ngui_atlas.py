# -*- coding: utf-8 -*-
"""
NGUI 图集拆分：解析 UIAtlas prefab(YAML 文本) 的 mSprites 精灵矩形，
用 Pillow 从同名 PNG 上裁切出单个精灵，另存 manifest.json 记录九宫格边距。

用法: python extract_ngui_atlas.py <atlas目录1> [atlas目录2 ...] <输出根目录>
NGUI 3.x 的 x/y 以图集"左上角"为原点，与 PIL 一致，直接裁切。
"""
import json
import os
import re
import sys

from PIL import Image

INT_KEYS = ("x", "y", "width", "height",
            "borderLeft", "borderRight", "borderTop", "borderBottom")


def parse_sprites(prefab_path):
    """从 prefab YAML 文本里抠出 mSprites 列表（不依赖 yaml 库，Unity 自定义 tag 太多）。"""
    sprites, cur, in_block = [], None, False
    indent = None
    with open(prefab_path, encoding="utf-8", errors="ignore") as f:
        for line in f:
            if "mSprites:" in line:
                in_block = True
                continue
            if not in_block:
                continue
            m = re.match(r"^(\s*)- name:\s*(.+?)\s*$", line)
            if m:
                indent = len(m.group(1))
                cur = {"name": m.group(2)}
                sprites.append(cur)
                continue
            m = re.match(r"^\s+(\w+):\s*(-?\d+)\s*$", line)
            if m and cur is not None and m.group(1) in INT_KEYS:
                cur[m.group(1)] = int(m.group(2))
                continue
            # 缩进回退到 mSprites 同级或更浅 → 列表结束
            if cur is not None and line.strip() and indent is not None \
                    and (len(line) - len(line.lstrip())) < indent:
                break
    return [s for s in sprites if all(k in s for k in ("x", "y", "width", "height"))]


def safe_name(name):
    return re.sub(r'[<>:"/\\|?*]', "_", name).strip() or "unnamed"


def extract_atlas(prefab_path, out_root):
    atlas = os.path.splitext(os.path.basename(prefab_path))[0]
    png_path = os.path.splitext(prefab_path)[0] + ".png"
    if not os.path.exists(png_path):
        return atlas, 0, "无PNG"
    sprites = parse_sprites(prefab_path)
    if not sprites:
        return atlas, 0, "无精灵数据"

    img = Image.open(png_path).convert("RGBA")
    out_dir = os.path.join(out_root, atlas)
    os.makedirs(out_dir, exist_ok=True)

    manifest = {}
    n = 0
    for s in sprites:
        x, y, w, h = s["x"], s["y"], s["width"], s["height"]
        if w <= 0 or h <= 0 or x + w > img.width or y + h > img.height:
            continue
        crop = img.crop((x, y, x + w, y + h))
        fname = safe_name(s["name"]) + ".png"
        crop.save(os.path.join(out_dir, fname))
        manifest[s["name"]] = {
            "file": fname, "w": w, "h": h,
            "border": [s.get("borderLeft", 0), s.get("borderTop", 0),
                       s.get("borderRight", 0), s.get("borderBottom", 0)],
        }
        n += 1

    with open(os.path.join(out_dir, "manifest.json"), "w", encoding="utf-8") as f:
        json.dump(manifest, f, ensure_ascii=False, indent=1)
    return atlas, n, "ok"


def main():
    *atlas_dirs, out_root = sys.argv[1:]
    total = 0
    for d in atlas_dirs:
        for fn in sorted(os.listdir(d)):
            if not fn.endswith(".prefab"):
                continue
            atlas, n, status = extract_atlas(os.path.join(d, fn), out_root)
            total += n
            print(f"{atlas}: {n} ({status})")
    print(f"共导出 {total} 个精灵 → {out_root}")


if __name__ == "__main__":
    main()
