"""Readable worn/item art for pumps, plugs, pads (512 RGBA). Skips wet stain and machine overlays."""
from __future__ import annotations

import math
import os
import random
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1] / "Textures"
SIZE = 512
ICON = 256
random.seed(61016)
BODIES = ["Female", "Thin", "Male", "Fat", "Hulk"]
SCALE = {"Female": 1.0, "Thin": 0.98, "Male": 0.96, "Fat": 1.06, "Hulk": 1.12}


def blank(w=SIZE, h=SIZE) -> Image.Image:
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def save(img: Image.Image, rel: str) -> None:
    p = ROOT / rel.replace("/", os.sep)
    p.parent.mkdir(parents=True, exist_ok=True)
    img.save(p, "PNG")
    dds = p.with_suffix(".dds")
    if dds.is_file():
        dds.unlink()


def shine_line(img: Image.Image, pts, width=4, alpha=80) -> Image.Image:
    layer = blank()
    ImageDraw.Draw(layer).line(pts, fill=(255, 255, 255, alpha), width=width)
    return Image.alpha_composite(img, layer)


def soft_ellipse(img: Image.Image, box, fill, blur=1.5) -> Image.Image:
    layer = blank()
    ImageDraw.Draw(layer).ellipse(box, fill=fill)
    if blur:
        layer = layer.filter(ImageFilter.GaussianBlur(radius=blur))
    return Image.alpha_composite(img, layer)


def draw_breast_cup(d: ImageDraw.ImageDraw, ox: int, oy: int, scale: float) -> None:
    rw, rh = int(30 * scale), int(26 * scale)
    d.ellipse([ox - rw, oy - rh, ox + rw, oy + rh], fill=(55, 58, 66, 195), outline=(130, 138, 152, 230), width=4)
    d.ellipse([ox - int(rw * 0.72), oy - int(rh * 0.72), ox + int(rw * 0.72), oy + int(rh * 0.72)],
              fill=(30, 32, 38, 120), outline=(200, 210, 225, 180), width=3)
    d.ellipse([ox - int(rw * 0.35), oy - int(rh * 0.2), ox + int(rw * 0.35), oy + int(rh * 0.55)],
              fill=(85, 88, 96, 160))


def draw_bottle(d: ImageDraw.ImageDraw, ox: int, top: int, h: int, level: int, scale: float) -> None:
    w = int(26 * scale)
    bot = top + h
    d.rounded_rectangle([ox - w, top, ox + w, bot], radius=8, fill=(235, 238, 245, 220), outline=(110, 118, 132, 240), width=3)
    d.rectangle([ox - w + 4, top + 6, ox + w - 4, top + 14], fill=(178, 52, 58, 230))
    cap_h = int(h - 12)
    fill_h = int(cap_h * (level / 6.0))
    if fill_h > 2:
        d.rectangle([ox - w + 5, bot - 6 - fill_h, ox + w - 5, bot - 6],
                    fill=(248, 250, 255, 215))
        d.line([(ox - w + 7, bot - 8 - fill_h), (ox + w - 7, bot - 8 - int(fill_h * 0.7))],
               fill=(255, 255, 255, 90), width=2)
    d.line([(ox - 4, top - 8), (ox + 4, top - 8)], fill=(140, 148, 160, 220), width=4)


def draw_pump_south(level: int, scale: float) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx, cy = 256, 268
    d.line([(cx, cy - int(58 * scale)), (cx, cy - int(12 * scale))], fill=(78, 82, 92, 210), width=int(7 * scale))
    d.rounded_rectangle([cx - int(22 * scale), cy - int(70 * scale), cx + int(22 * scale), cy - int(52 * scale)],
                        radius=6, fill=(96, 102, 112, 220), outline=(60, 64, 72, 240), width=2)
    for side in (-1, 1):
        ox = cx + side * int(54 * scale)
        draw_breast_cup(d, ox, cy - int(8 * scale), scale)
        draw_bottle(d, ox, cy + int(14 * scale), int(48 * scale), level, scale)
        d.line([(ox, cy + int(8 * scale)), (ox, cy + int(14 * scale))], fill=(170, 178, 192, 200), width=int(5 * scale))
    d.line([(cx - int(30 * scale), cy + int(38 * scale)), (cx + int(30 * scale), cy + int(38 * scale))],
           fill=(90, 95, 105, 180), width=int(4 * scale))
    if level == 0:
        d.ellipse([cx - 5, cy - 2, cx + 5, cy + 8], fill=(52, 168, 88, 200))
    img = shine_line(img, [(cx - 40, cy - 20), (cx + 36, cy - 28)], 3, 70)
    return img.filter(ImageFilter.GaussianBlur(radius=0.4))


def draw_pump_east(level: int, scale: float) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx, cy = 262, 274
    d.rounded_rectangle([cx - int(20 * scale), cy - int(48 * scale), cx + int(26 * scale), cy + int(54 * scale)],
                        radius=10, fill=(88, 94, 104, 200), outline=(120, 128, 140, 230), width=3)
    draw_breast_cup(d, cx + int(4 * scale), cy - int(10 * scale), scale * 1.05)
    draw_bottle(d, cx - int(6 * scale), cy + int(10 * scale), int(46 * scale), level, scale)
    d.line([(cx + int(2 * scale), cy + int(6 * scale)), (cx - int(2 * scale), cy + int(10 * scale))],
           fill=(165, 172, 186, 190), width=4)
    return img


def draw_pump_north(scale: float) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx, cy = 256, 252
    d.line([(cx, cy - int(36 * scale)), (cx, cy + int(4 * scale))], fill=(82, 86, 96, 190), width=int(8 * scale))
    for side in (-1, 1):
        ox = cx + side * int(42 * scale)
        d.arc([ox - int(22 * scale), cy - int(12 * scale), ox + int(22 * scale), cy + int(28 * scale)],
              200, 340, fill=(100, 108, 120, 210), width=int(5 * scale))
        d.rounded_rectangle([ox - int(10 * scale), cy + int(22 * scale), ox + int(10 * scale), cy + int(40 * scale)],
                            radius=4, fill=(220, 225, 235, 200), outline=(120, 128, 140, 220), width=2)
    return img


def draw_genital_south(fluid: str, scale: float) -> Image.Image:
    """fluid: cum | girl"""
    img = blank()
    d = ImageDraw.Draw(img)
    cx, cy = 256, 332
    cup = (228, 188, 198, 150) if fluid == "girl" else (210, 212, 220, 155)
    fluid_col = (235, 170, 195, 220) if fluid == "girl" else (245, 242, 238, 225)
    d.line([(cx - int(70 * scale), cy - int(8 * scale)), (cx + int(70 * scale), cy - int(8 * scale))],
           fill=(70, 74, 84, 210), width=int(6 * scale))
    d.rounded_rectangle([cx - int(38 * scale), cy - int(6 * scale), cx + int(38 * scale), cy + int(18 * scale)],
                        radius=8, fill=(52, 56, 64, 200), outline=(96, 102, 112, 230), width=3)
    # sleeve
    d.ellipse([cx - int(22 * scale), cy + int(6 * scale), cx + int(22 * scale), cy + int(34 * scale)],
              fill=cup, outline=(140, 148, 158, 230), width=3)
    d.ellipse([cx - int(12 * scale), cy + int(14 * scale), cx + int(12 * scale), cy + int(26 * scale)],
              fill=(40, 42, 48, 80))
    bx = cx + int(48 * scale)
    draw_bottle(d, bx, cy - int(10 * scale), int(52 * scale), 4, scale)
    d.line([(cx + int(18 * scale), cy + int(18 * scale)), (bx - int(20 * scale), cy + int(8 * scale))],
           fill=(175, 182, 195, 200), width=int(5 * scale))
    d.rounded_rectangle([cx - int(52 * scale), cy - int(32 * scale), cx - int(26 * scale), cy - int(8 * scale)],
                        radius=5, fill=(92, 98, 108, 220), outline=(62, 66, 74, 240), width=2)
    d.rectangle([cx - int(50 * scale), cy - int(22 * scale), cx - int(28 * scale), cy - int(14 * scale)],
                fill=fluid_col)
    return img.filter(ImageFilter.GaussianBlur(radius=0.35))


def draw_genital_east(fluid: str, scale: float) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx, cy = 270, 328
    cup = (228, 188, 198, 150) if fluid == "girl" else (210, 212, 220, 155)
    d.pieslice([cx - int(10 * scale), cy + int(2 * scale), cx + int(34 * scale), cy + int(38 * scale)],
               90, 270, fill=cup, outline=(130, 138, 148, 230), width=3)
    d.pieslice([cx + int(6 * scale), cy + int(12 * scale), cx + int(26 * scale), cy + int(30 * scale)],
               90, 270, fill=(48, 50, 56, 90))
    draw_bottle(d, cx - int(28 * scale), cy - int(6 * scale), int(48 * scale), 3, scale)
    d.line([(cx, cy + int(16 * scale)), (cx - int(18 * scale), cy + int(6 * scale))], fill=(170, 178, 190, 200), width=4)
    return img


def draw_genital_north(scale: float) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx, cy = 256, 310
    d.line([(cx - int(50 * scale), cy), (cx + int(50 * scale), cy)], fill=(74, 78, 88, 200), width=int(5 * scale))
    d.ellipse([cx - int(16 * scale), cy + int(4 * scale), cx + int(16 * scale), cy + int(20 * scale)],
              fill=(200, 205, 215, 180), outline=(110, 118, 128, 220), width=2)
    return img


def draw_vag_plug_south(scale: float) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx, cy = 256, 322
    d.pieslice([cx - int(24 * scale), cy - int(8 * scale), cx + int(24 * scale), cy + int(30 * scale)],
               195, 345, fill=(192, 196, 206, 235), outline=(118, 124, 136, 240), width=3)
    d.ellipse([cx - int(32 * scale), cy + int(10 * scale), cx + int(32 * scale), cy + int(26 * scale)],
              fill=(168, 172, 182, 245), outline=(100, 106, 116, 240), width=3)
    d.rectangle([cx - int(5 * scale), cy - int(32 * scale), cx + int(5 * scale), cy - int(8 * scale)],
                fill=(184, 188, 198, 220))
    d.ellipse([cx - int(10 * scale), cy - int(38 * scale), cx + int(10 * scale), cy - int(20 * scale)],
              fill=(210, 180, 120, 230), outline=(150, 120, 72, 240), width=2)
    d.ellipse([cx - 4, cy - 32, cx + 4, cy - 26], fill=(255, 240, 200, 180))
    return img


def draw_vag_plug_east(scale: float) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx, cy = 274, 318
    d.pieslice([cx - int(14 * scale), cy - int(24 * scale), cx + int(14 * scale), cy + int(14 * scale)],
               90, 270, fill=(190, 194, 204, 230), outline=(115, 122, 132, 240), width=3)
    d.ellipse([cx - int(22 * scale), cy - int(4 * scale), cx - int(2 * scale), cy + int(16 * scale)],
              fill=(165, 170, 180, 240), outline=(100, 106, 116, 230), width=2)
    d.line([(cx - int(4 * scale), cy - int(26 * scale)), (cx - int(4 * scale), cy - int(8 * scale))],
           fill=(180, 184, 194, 220), width=int(6 * scale))
    return img


def draw_vag_plug_north(scale: float) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx, cy = 256, 308
    d.ellipse([cx - int(26 * scale), cy + int(2 * scale), cx + int(26 * scale), cy + int(16 * scale)],
              fill=(160, 166, 176, 200), outline=(95, 102, 112, 220), width=2)
    d.ellipse([cx - int(8 * scale), cy - int(10 * scale), cx + int(8 * scale), cy + int(4 * scale)],
              fill=(205, 175, 115, 210))
    return img


def draw_pad_south(saturated: bool) -> Image.Image:
    img = blank()
    for ox in (214, 298):
        fill = (108, 102, 98, 235) if saturated else (244, 240, 232, 215)
        edge = (62, 58, 54, 240) if saturated else (186, 178, 168, 225)
        img = soft_ellipse(img, (ox - 42, 224, ox + 42, 298), fill, 1.2)
        d = ImageDraw.Draw(img)
        d.rounded_rectangle([ox - 40, 226, ox + 40, 296], radius=16, outline=edge, width=3)
        d.ellipse([ox - 28, 242, ox + 28, 284], outline=(255, 255, 255, 40 if not saturated else 18), width=2)
        if saturated:
            img = soft_ellipse(img, (ox - 22, 250, ox + 22, 278), (78, 72, 82, 200), 1.6)
            d = ImageDraw.Draw(img)
            d.ellipse([ox - 8, 258, ox + 8, 272], fill=(58, 54, 62, 220))
    return img


def draw_pad_east(saturated: bool) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx = 272
    fill = (108, 102, 98, 225) if saturated else (240, 234, 226, 205)
    d.ellipse([cx - 26, 226, cx + 32, 298], fill=fill, outline=(72, 68, 64, 230), width=3)
    if saturated:
        d.pieslice([cx - 4, 246, cx + 20, 284], 250, 360, fill=(74, 68, 78, 210))
    else:
        d.arc([cx - 16, 236, cx + 20, 292], 300, 60, fill=(198, 192, 182, 140), width=2)
    return img


def draw_pad_north(saturated: bool) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (226, 286):
        y0, y1 = 236, 268
        fill = (112, 106, 100, 195) if saturated else (228, 222, 214, 165)
        d.pieslice([ox - 28, y0, ox + 28, y1 + 34], 200, 340, fill=fill, outline=(84, 78, 72, 200), width=2)
    return img


def draw_briefs_south(saturated: bool) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    base = (244, 238, 230, 205) if not saturated else (118, 112, 106, 225)
    d.pieslice([198, 302, 314, 402], 195, 345, fill=base, outline=(92, 86, 80, 220), width=3)
    if saturated:
        img = soft_ellipse(img, (228, 332, 284, 378), (82, 76, 88, 210), 2.0)
        d = ImageDraw.Draw(img)
        d.pieslice([236, 338, 276, 372], 210, 330, fill=(62, 58, 68, 225))
    else:
        d.pieslice([232, 328, 280, 368], 205, 335, fill=(250, 246, 240, 175), outline=(200, 194, 186, 130), width=2)
    return img


def draw_briefs_east(saturated: bool) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    fill = (118, 112, 106, 215) if saturated else (236, 232, 226, 195)
    d.pieslice([248, 318, 292, 388], 90, 270, fill=fill, outline=(88, 82, 76, 210), width=3)
    if saturated:
        d.ellipse([262, 342, 286, 368], fill=(70, 64, 74, 220))
    return img


def draw_briefs_north(saturated: bool) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    fill = (116, 110, 104, 185) if saturated else (226, 220, 214, 155)
    d.ellipse([228, 332, 284, 356], fill=fill, outline=(86, 80, 74, 175), width=2)
    return img


def draw_nipple_ring_south() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (216, 296):
        d.ellipse([ox - 5, 260, ox + 5, 270], fill=(188, 150, 138, 210))
        d.ellipse([ox - 17, 252, ox + 17, 284], outline=(218, 224, 236, 245), width=5)
        d.arc([ox - 14, 250, ox + 14, 278], 40, 140, fill=(255, 255, 255, 100), width=3)
        d.ellipse([ox + 9, 254, ox + 13, 258], fill=(255, 255, 255, 210))
    return img


def draw_nipple_ring_east() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx = 270
    d.ellipse([cx - 18, 252, cx + 16, 284], outline=(215, 222, 234, 240), width=5)
    d.ellipse([cx - 4, 262, cx + 4, 272], fill=(185, 148, 136, 210))
    return img


def draw_nipple_ring_north() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (228, 284):
        d.arc([ox - 14, 246, ox + 14, 262], 200, 340, fill=(210, 216, 228, 200), width=4)
    return img


def icon_breast_pump() -> Image.Image:
    img = blank(ICON, ICON)
    d = ImageDraw.Draw(img)
    cx, cy = 128, 138
    for side in (-1, 1):
        ox = cx + side * 36
        d.ellipse([ox - 22, cy - 20, ox + 22, cy + 18], outline=(120, 128, 140, 255), width=3, fill=(68, 72, 80, 230))
        d.rounded_rectangle([ox - 12, cy + 22, ox + 12, cy + 58], radius=5, outline=(110, 118, 130, 255), width=2,
                            fill=(230, 234, 242, 240))
        d.rectangle([ox - 8, cy + 36, ox + 8, cy + 52], fill=(248, 250, 255, 230))
    return img


def icon_genital_pump(fluid: str) -> Image.Image:
    img = blank(ICON, ICON)
    d = ImageDraw.Draw(img)
    col = (228, 170, 190, 230) if fluid == "girl" else (220, 222, 230, 230)
    d.rounded_rectangle([88, 108, 168, 148], radius=10, fill=(78, 82, 92, 240), outline=(52, 56, 64, 255), width=2)
    d.ellipse([104, 118, 152, 142], fill=col, outline=(130, 138, 148, 255), width=2)
    draw_bottle(d, 176, 96, 56, 4, 0.85)
    return img


def icon_vag_plug() -> Image.Image:
    img = blank(ICON, ICON)
    d = ImageDraw.Draw(img)
    cx, cy = 128, 142
    d.pieslice([cx - 28, cy - 10, cx + 28, cy + 36], 200, 340, fill=(188, 192, 202, 250), outline=(110, 116, 128, 255), width=3)
    d.ellipse([cx - 36, cy + 20, cx + 36, cy + 40], fill=(160, 166, 176, 250), outline=(96, 102, 112, 255), width=2)
    d.ellipse([cx - 12, cy - 38, cx + 12, cy - 14], fill=(210, 175, 110, 255), outline=(140, 108, 64, 255), width=2)
    return img


def gen_breast_pumps() -> None:
    for body in BODIES:
        sc = SCALE[body]
        for level in range(7):
            base = f"Things/Pawn/Humanlike/Apparel/PortableBreastPump/PortableBreastPump_{body}_{level}"
            save(draw_pump_south(level, sc), f"{base}_south.png")
            save(draw_pump_east(level, sc), f"{base}_east.png")
            save(draw_pump_north(sc), f"{base}_north.png")
        base = f"Things/Pawn/Humanlike/Apparel/PortableBreastPump/PortableBreastPump_{body}"
        save(draw_pump_south(3, sc), f"{base}_south.png")
        save(draw_pump_east(3, sc), f"{base}_east.png")
        save(draw_pump_north(sc), f"{base}_north.png")
    save(icon_breast_pump(), "Things/Item/Apparel/PortableBreastPump.png")


def gen_genital_pumps(folder: str, fluid: str, icon_path: str) -> None:
    for body in BODIES:
        sc = SCALE[body]
        base = f"Things/Pawn/Humanlike/Apparel/{folder}/{folder}_{body}"
        save(draw_genital_south(fluid, sc), f"{base}_south.png")
        save(draw_genital_east(fluid, sc), f"{base}_east.png")
        save(draw_genital_north(sc), f"{base}_north.png")
    save(icon_genital_pump(fluid), icon_path)


def gen_plugs() -> None:
    for body in BODIES:
        sc = SCALE[body]
        base = f"Things/Pawn/Humanlike/Apparel/VagPlug/VagPlug_{body}"
        save(draw_vag_plug_south(sc), f"{base}_south.png")
        save(draw_vag_plug_east(sc), f"{base}_east.png")
        save(draw_vag_plug_north(sc), f"{base}_north.png")
    base = "Things/Pawn/Humanlike/Apparel/VagPlug/VagPlug"
    sc = 1.0
    save(draw_vag_plug_south(sc), f"{base}_south.png")
    save(draw_vag_plug_east(sc), f"{base}_east.png")
    save(draw_vag_plug_north(sc), f"{base}_north.png")
    save(icon_vag_plug(), "Things/Item/VagPlugLarge.png")


def gen_fluid_wear() -> None:
    for sat, tag in ((False, "Dry"), (True, "Wet")):
        save(draw_pad_south(sat), f"Things/Pawn/Humanlike/Apparel/NursingPad/NursingPad_{tag}_south.png")
        save(draw_pad_east(sat), f"Things/Pawn/Humanlike/Apparel/NursingPad/NursingPad_{tag}_east.png")
        save(draw_pad_north(sat), f"Things/Pawn/Humanlike/Apparel/NursingPad/NursingPad_{tag}_north.png")
    for sat, tag in ((False, "Dry"), (True, "Wet")):
        save(draw_briefs_south(sat), f"Things/Pawn/Humanlike/Apparel/AbsorbentBriefs/AbsorbentBriefs_{tag}_south.png")
        save(draw_briefs_east(sat), f"Things/Pawn/Humanlike/Apparel/AbsorbentBriefs/AbsorbentBriefs_{tag}_east.png")
        save(draw_briefs_north(sat), f"Things/Pawn/Humanlike/Apparel/AbsorbentBriefs/AbsorbentBriefs_{tag}_north.png")
    save(draw_nipple_ring_south(), "Things/Pawn/Humanlike/Apparel/NippleRing/NippleRing_south.png")
    save(draw_nipple_ring_east(), "Things/Pawn/Humanlike/Apparel/NippleRing/NippleRing_east.png")
    save(draw_nipple_ring_north(), "Things/Pawn/Humanlike/Apparel/NippleRing/NippleRing_north.png")


def main() -> None:
    if "--force-legacy" not in __import__("sys").argv:
        raise SystemExit("Refusing to overwrite formal pump art. Pass --force-legacy to run this legacy script.")
    gen_breast_pumps()
    gen_genital_pumps("PortableCumPump", "cum", "Things/Item/Apparel/PortableCumPump.png")
    gen_genital_pumps("PortableVaginaPump", "girl", "Things/Item/Apparel/PortableVaginaPump.png")
    gen_plugs()
    gen_fluid_wear()
    print("Wrote adult wear art under Textures/")


if __name__ == "__main__":
    main()