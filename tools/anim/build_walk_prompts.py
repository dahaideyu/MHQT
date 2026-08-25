#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""build_walk_prompts.py

注意：image_gen 是纯 text-to-image，没有参考图约束——**重掷必然带来形象漂移**。
manifest 里的立绘 prompt 常常没写发型（tiewufeng 就没写），模型就会自由发挥，
重出 walk sheet 时会换发型/头饰。要重掷某个角色前，先在它的 prompt 文件里补一段
"IDENTITY LOCK — 必须保持不变: <发型/头饰/武器轮廓>"，并在 NEG 里堵掉具体的漂移方向
（如 ponytail, long hair, changed hairstyle）。见 buglog bug-235。 — 从 art-manifest.json 读取 12 个职业的描述，
为每个生成 walk sprite sheet 的 codex 提示词文件（tiewufeng 默认跳过，已完成）。

每个提示词：风格前缀（与立绘一致）+ 4×2 走路循环指令 + 角色主体（白底）。
输出到 tools/anim/prompts/<filestem>_walk.txt。
"""
import json, os, re

MANIFEST = r"D:\Projects\MHQT\docs\art-manifest.json"
OUTDIR = r"D:\Projects\MHQT\tools\anim\prompts"
SKIP = set()  # 2026-08-25: 全部重新生成（ANIMATION 段换成 8 关键姿势大幅度版）

STYLE = ("super-deformed chibi mascot game art, 2-head proportions, huge round head on a tiny "
         "simple body, big sparkling round eyes, tiny mouth, cheerful friendly expression, bold "
         "clean uniform outlines, flat cel shading, soft candy pastel colors, minimal simple "
         "costume with large flat color blocks, kawaii sticker-like character, subtle Chinese "
         "xianxia accents.")

SHEET = ("SPRITE SHEET layout: exactly 8 frames arranged in a strict 4-columns by 2-rows grid "
         "(4 across, 2 down), every cell an identical square, evenly spaced with a tiny gap, "
         "clear separation between cells. " + 'ANIMATION: a front-facing full-body WALK cycle across the 8 frames in reading order (left-to-right, top-to-bottom). Use the 8 classic walk-cycle keyposes in this EXACT order: 1 CONTACT (left leg far forward, right leg far back, WIDE stride, arms swung to opposite extremes), 2 DOWN (body at its lowest point, both knees clearly bent), 3 PASSING (legs together, right knee lifted high in front), 4 UP (body at its highest point, pushing off the back toe), 5 CONTACT MIRRORED (right leg far forward, left leg far back, arms swapped), 6 DOWN, 7 PASSING MIRRORED (left knee lifted high), 8 UP. Make the motion LARGE and clearly readable at small size: wide leg strides, arms swinging in big opposing arcs, a pronounced up-and-down body bob of at least 8% of body height, visible knee bend, feet clearly leaving the ground. Every consecutive frame must look CLEARLY DIFFERENT from the one before it; never repeat or nearly repeat a pose. The SAME single character appears in every frame at IDENTICAL scale and horizontal center position, feet aligned to the bottom edge of every cell, so the 8 frames loop seamlessly.')

BG = ("Background: plain solid white #ffffff everywhere outside the character (will be keyed "
      "out later). No ground shadow, no scenery, no horizon, no camera angle change, no motion "
      "blur, no text.")

NEG = ("Avoid: realistic proportions, photorealistic, 3d render, western cartoon, text, "
       "watermark, signature, blurry, multiple different characters, inconsistent scale between "
       "frames, character drifting position, background scenery, landscape, ground shadow, "
       "motion blur, tassels, ribbons, ornate embroidery, excessive accessories, complex armor "
       "details, mature anime proportions.")


def clean_subject(prompt):
    """从立绘 prompt 抠出角色主体描述：取 'transparent background.' 之后的部分，
    去掉静态姿势短语（standing pose / planting / holding pose 等），保留身份与服饰。"""
    parts = prompt.split("transparent background.")
    subj = parts[-1].strip() if len(parts) > 1 else prompt
    # 去掉明显的静态站姿词（走路时不再适用）
    subj = re.sub(r",?\s*(full body standing pose|centered composition|planting[^,]*|holding pose|welcoming gesture|raised finger|perched on[^,]*)",
                  "", subj, flags=re.I)
    # 武器从"插地/举起"改为"扛在肩上/持于身侧"更贴合走路
    subj = re.sub(r"\b(planting|raising|thrusting)\b", "carrying", subj, flags=re.I)
    return subj.strip(" ,.")


def main():
    os.makedirs(OUTDIR, exist_ok=True)
    m = json.load(open(MANIFEST, encoding="utf-8"))
    classes = [e for e in m["assets"] if e.get("dir") == "Classes"]
    print(f"Classes: {len(classes)}")
    todo = []
    for e in classes:
        f = e["file"]
        if f in SKIP:
            print(f"  skip {f} (done)"); continue
        subj = clean_subject(e["prompt"])
        stem = f.replace(".png", "")
        out_png = f"{stem}_walk.png"
        prompt = (f"Use the image_gen tool to generate EXACTLY ONE image and save it to this exact "
                  f"path (Windows):\nD:\\Projects\\MHQT\\client\\AetherwingGodot\\art\\_staging\\{out_png}\n\n"
                  f"Request output size 2048x1024. Generate only that one image. After saving reply "
                  f"with one line: DONE <path>.\n\n"
                  f"Pass the text between BEGIN/END as the prompt; append NEG as 'Avoid: '.\n\n"
                  f"BEGIN_PROMPT\n{STYLE} {SHEET} The character: {subj}. {BG}\nEND_PROMPT\n\n"
                  f"BEGIN_NEG\n{NEG}\nEND_NEG\n")
        pf = os.path.join(OUTDIR, f"{stem}_walk.txt")
        open(pf, "w", encoding="utf-8").write(prompt)
        todo.append((stem, pf, out_png))
        print(f"  wrote {pf}")
    # 汇总清单给 runner
    listf = os.path.join(OUTDIR, "_jobs.txt")
    open(listf, "w", encoding="utf-8").write("\n".join(f"{s}|{p}|{o}" for s, p, o in todo))
    print(f"\n{len(todo)} jobs -> {listf}")


if __name__ == "__main__":
    main()
