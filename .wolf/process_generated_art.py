from __future__ import annotations

import argparse
from pathlib import Path
from typing import Iterable

from PIL import Image


def newest_generated_image(root: Path) -> Path:
    files = [
        p
        for p in root.rglob("*")
        if p.is_file() and p.suffix.lower() in {".png", ".jpg", ".jpeg", ".webp"}
    ]
    if not files:
        raise SystemExit(f"No generated images found under {root}")
    return max(files, key=lambda p: p.stat().st_mtime)


def parse_size(value: str) -> tuple[int, int]:
    width, height = value.lower().split("x", 1)
    return int(width), int(height)


def border_pixels(image: Image.Image) -> Iterable[tuple[int, int, int]]:
    rgb = image.convert("RGB")
    width, height = rgb.size
    px = rgb.load()
    for x in range(width):
        yield px[x, 0]
        yield px[x, height - 1]
    for y in range(height):
        yield px[0, y]
        yield px[width - 1, y]


def estimate_key(image: Image.Image) -> tuple[int, int, int]:
    pixels = list(border_pixels(image))
    return tuple(sorted(channel)[len(channel) // 2] for channel in zip(*pixels))


def chroma_to_alpha(image: Image.Image) -> Image.Image:
    rgba = image.convert("RGBA")
    key = estimate_key(rgba)
    px = rgba.load()
    width, height = rgba.size
    transparent_threshold = 36
    opaque_threshold = 170
    for y in range(height):
        for x in range(width):
            r, g, b, a = px[x, y]
            distance = ((r - key[0]) ** 2 + (g - key[1]) ** 2 + (b - key[2]) ** 2) ** 0.5
            if distance <= transparent_threshold:
                px[x, y] = (r, g, b, 0)
            elif distance < opaque_threshold:
                alpha = int(255 * (distance - transparent_threshold) / (opaque_threshold - transparent_threshold))
                px[x, y] = (r, g, b, min(a, max(0, alpha)))
    return rgba


def fit_canvas(image: Image.Image, size: tuple[int, int], background: tuple[int, ...]) -> Image.Image:
    mode = "RGBA" if len(background) == 4 else "RGB"
    image = image.convert(mode)
    fitted = image.copy()
    fitted.thumbnail(size, Image.Resampling.LANCZOS)
    canvas = Image.new(mode, size, background)
    x = (size[0] - fitted.width) // 2
    y = (size[1] - fitted.height) // 2
    if mode == "RGBA":
        canvas.alpha_composite(fitted, (x, y))
    else:
        canvas.paste(fitted, (x, y))
    return canvas


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--generated-root", required=True)
    parser.add_argument("--out", required=True)
    parser.add_argument("--size", required=True)
    parser.add_argument("--mode", choices=["transparent", "black", "jpg"], required=True)
    args = parser.parse_args()

    src = newest_generated_image(Path(args.generated_root))
    out = Path(args.out)
    out.parent.mkdir(parents=True, exist_ok=True)
    size = parse_size(args.size)
    image = Image.open(src)

    if args.mode == "transparent":
        final = fit_canvas(chroma_to_alpha(image), size, (0, 0, 0, 0))
        final.save(out)
    elif args.mode == "black":
        final = fit_canvas(image.convert("RGB"), size, (0, 0, 0))
        final.save(out)
    else:
        final = fit_canvas(image.convert("RGB"), size, (255, 255, 255))
        final.save(out, quality=92, optimize=True)

    print(f"{out} | {size[0]}x{size[1]} | {args.mode} | source={src}")


if __name__ == "__main__":
    main()
