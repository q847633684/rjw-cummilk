"""BodyFluid overflow wet-shirt stains + fuck-machine map overlays (512 RGBA)."""
from __future__ import annotations

import math
import os
import random
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1] / "Textures"
SIZE = 512
random.seed(8806)


def blank() -> Image.Image:
    return Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))


def save(img: Image.Image, rel: str) -> None:
    p = ROOT / rel.replace("/", os.sep)
    p.parent.mkdir(parents=True, exist_ok=True)
    img.save(p, "PNG")


def _noise_blob(d: ImageDraw.ImageDraw, cx: int, cy: int, rx: int, ry: int, rgba: tuple[int, int, int, int], rings: int = 4):
    for i in range(rings):
        t = i / max(1, rings - 1)
        a = int(rgba[3] * (1.0 - t * 0.55))
        col = (rgba[0], rgba[1], rgba[2], max(0, a))
        d.ellipse(
            [cx - int(rx * (1 - t * 0.2)), cy - int(ry * (1 - t * 0.2)), cx + int(rx * (1 - t * 0.2)), cy + int(ry * (1 - t * 0.2))],
            fill=col,
        )


def draw_wet_stain() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (208, 304):
        _noise_blob(d, ox, 268, 44, 52, (42, 46, 58, 175))
        _noise_blob(d, ox, 262, 22, 20, (28, 30, 38, 200))
        d.ellipse([ox - 10, 256, ox + 10, 274], fill=(22, 24, 30, 210))
        for drop in range(3):
            dx = ox + random.randint(-8, 8)
            dy = 288 + drop * 14
            d.line([(ox, 278), (dx, dy + 10)], fill=(50, 54, 68, 140), width=3)
            d.ellipse([dx - 4, dy + 8, dx + 4, dy + 16], fill=(48, 52, 64, 160))
    for i in range(18):
        x = random.randint(160, 352)
        y = random.randint(230, 320)
        r = random.randint(2, 5)
        d.ellipse([x - r, y - r, x + r, y + r], fill=(55, 58, 70, random.randint(30, 90)))
    stain = img.filter(ImageFilter.GaussianBlur(radius=2.2))
    return stain


def draw_wet_stain_side() -> Image.Image:
    """East/west: one breast profile + underarm drip."""
    img = blank()
    d = ImageDraw.Draw(img)
    cx = 268 if True else 244
    _noise_blob(d, cx, 272, 38, 58, (40, 44, 56, 168))
    _noise_blob(d, cx - 6, 266, 18, 18, (26, 28, 36, 195))
    d.line([(cx, 300), (cx + 18, 340)], fill=(48, 52, 64, 150), width=4)
    d.ellipse([cx + 14, 336, cx + 22, 348], fill=(45, 48, 60, 170))
    return img.filter(ImageFilter.GaussianBlur(radius=2))


def draw_hose_segment() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    y0, y1 = 228, 284
    d.rounded_rectangle([36, y0, 476, y1], radius=28, fill=(32, 34, 40, 40), outline=(0, 0, 0, 0))
    for x in range(50, 460, 26):
        d.rounded_rectangle([x, y0 + 6, x + 20, y1 - 6], radius=10, fill=(175, 182, 195, 35))
    d.rounded_rectangle([44, y0 + 4, 468, y1 - 4], radius=24, fill=(210, 218, 230, 200), outline=(110, 118, 132, 240), width=5)
    for x in range(70, 450, 34):
        d.arc([x, y0 + 8, x + 18, y1 - 8], 270, 90, fill=(140, 148, 162, 120), width=3)
    for x in (52, 448):
        d.rounded_rectangle([x, y0 + 10, x + 14, y1 - 10], radius=6, fill=(95, 100, 110, 230), outline=(60, 64, 72, 255), width=2)
    shine = Image.new("RGBA", img.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(shine)
    sd.line([(80, y0 + 14), (420, y0 + 14)], fill=(255, 255, 255, 70), width=5)
    img = Image.alpha_composite(img, shine)
    return img


def draw_piston_rod() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx = 256
    d.rounded_rectangle([cx - 28, 178, cx + 28, 226], radius=10, fill=(120, 124, 132, 255), outline=(70, 72, 78, 255), width=4)
    d.rectangle([cx - 6, 160, cx + 6, 182], fill=(90, 92, 98, 255))
    for y in range(228, 334, 14):
        shade = 148 + (y % 28)
        d.rounded_rectangle([cx - 20, y, cx + 20, y + 12], radius=6, fill=(shade, int(shade * 0.72), int(shade * 0.58), 255))
    d.ellipse([cx - 24, 318, cx + 24, 366], fill=(195, 145, 125, 255), outline=(110, 72, 62, 255), width=4)
    d.ellipse([cx - 16, 326, cx + 8, 350], fill=(220, 175, 158, 180))
    d.ellipse([cx - 8, 332, cx + 2, 342], fill=(255, 240, 230, 120))
    return img


def draw_tank_frame() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    x0, x1 = 214, 298
    y0, y1 = 108, 404
    d.rounded_rectangle([x0 - 8, y0 - 6, x1 + 8, y1 + 6], radius=14, outline=(100, 108, 120, 240), width=6)
    d.rounded_rectangle([x0, y0, x1, y1], radius=10, fill=(180, 190, 205, 55), outline=(150, 158, 172, 200), width=3)
    for mark in range(6):
        ty = y1 - 28 - mark * 48
        d.line([(x0 - 4, ty), (x0 + 12, ty)], fill=(130, 138, 150, 220), width=3)
        d.line([(x1 - 12, ty), (x1 + 4, ty)], fill=(130, 138, 150, 220), width=3)
    d.rounded_rectangle([x0 + 6, y0 + 6, x1 - 6, y0 + 36], radius=8, fill=(110, 118, 130, 230))
    d.ellipse([236, 88, 276, 128], fill=(95, 102, 112, 255), outline=(60, 64, 72, 255), width=3)
    return img


def draw_tank_fill() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    x0, x1 = 220, 292
    y0, y1 = 118, 394
    d.rounded_rectangle([x0, y0, x1, y1], radius=8, fill=(235, 232, 220, 200))
    for y in range(y0 + 10, y1 - 10, 16):
        d.line([(x0 + 8, y), (x1 - 8, y)], fill=(220, 215, 200, 60), width=2)
    d.ellipse([x0 + 10, y0 + 40, x1 - 10, y0 + 90], fill=(255, 250, 240, 80))
    return img


def main() -> None:
    for suffix in ("_south", "_north"):
        save(draw_wet_stain(), f"Things/Pawn/Humanlike/Apparel/WetStain/WetStain{suffix}.png")
    save(draw_wet_stain_side(), "Things/Pawn/Humanlike/Apparel/WetStain/WetStain_east.png")
    save(draw_wet_stain_side().transpose(Image.Transpose.FLIP_LEFT_RIGHT), "Things/Pawn/Humanlike/Apparel/WetStain/WetStain_west.png")

    save(draw_hose_segment(), "Things/Misc/BodyFluidVisual/HoseSegment.png")
    save(draw_piston_rod(), "Things/Misc/BodyFluidVisual/PistonRod.png")
    save(draw_tank_frame(), "Things/Misc/BodyFluidVisual/TankGaugeEmpty.png")
    save(draw_tank_fill(), "Things/Misc/BodyFluidVisual/TankGaugeFill.png")
    # legacy name used as combined preview icon
    comb = draw_tank_frame()
    comb.alpha_composite(draw_tank_fill())
    save(comb, "Things/Misc/BodyFluidVisual/TankGauge.png")
    print("wrote textures under", ROOT)


if __name__ == "__main__":
    main()