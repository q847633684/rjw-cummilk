# -*- coding: utf-8 -*-
"""Generate unified portable pump art.

Vagina mode rebuilds SAR cups and no-SAR worn art. Breast and cum modes
redraw only no-SAR worn art from accepted SAR cups, mapped onto official
vanilla torsos. Missing source masks abort before write.
"""
from __future__ import annotations

import argparse
import sys
import time
import xml.etree.ElementTree as ET
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

from extract_vanilla_bodies import ensure_vanilla_bodies

ROOT = Path(__file__).resolve().parents[1]
TEX = ROOT / "Textures"
BODY_REF = ROOT / "协同工作" / "纳米衣贴图" / "身形"
VANILLA_REF = ROOT / "tools" / "_cache" / "vanilla_bodies"
SAR_ROOT = ROOT.parent / "sized-apparel-zero"
SAR_VAGINA = SAR_ROOT / "Textures" / "SizedApparel" / "BodyParts" / "Human" / "Vagina"
SAR_SKELETON = SAR_ROOT / "1.7" / "Defs" / "SkeletonDef" / "_HumanSkeletonDef.xml"
SAR_OUT = TEX / "SizedApparel" / "ApparelBodyParts" / "BodyFluid_PortableVaginaPump"
WORN_OUT = TEX / "Things" / "Pawn" / "Humanlike" / "Apparel" / "PortableVaginaPump"
ICON_OUT = TEX / "Things" / "Item" / "Apparel" / "PortableVaginaPump.png"
PREVIEW_OUT = ROOT / "协同工作" / "吸阴泵统一验收对照.png"
SAR_BM = TEX / "SizedApparel" / "ApparelBodyParts" / "BodyFluid_PortableBreastPump"
SAR_PM = TEX / "SizedApparel" / "ApparelBodyParts" / "BodyFluid_PortableCumPump"
WORN_BM = TEX / "Things" / "Pawn" / "Humanlike" / "Apparel" / "PortableBreastPump"
WORN_PM = TEX / "Things" / "Pawn" / "Humanlike" / "Apparel" / "PortableCumPump"
ICON_BM = TEX / "Things" / "Item" / "Apparel" / "PortableBreastPump.png"
ICON_PM = TEX / "Things" / "Item" / "Apparel" / "PortableCumPump.png"

BODIES = ["Female", "Thin", "Fat", "Male", "Hulk"]
DIRS = ["south", "east", "north"]
SIZES = list(range(6))
BREAST_SIZES = list(range(7))
TIER_SCALE = {0: 0.82, 1: 0.90, 2: 0.96, 3: 1.00, 4: 1.10, 5: 1.20}
MALE_BREAST_SCALE = {0: 1.00, 1: 1.12, 2: 1.24, 3: 1.38, 4: 1.54, 5: 1.72, 6: 1.92}
DIR_CN = {"south": "南", "east": "东", "north": "北"}

FILL = (205, 214, 232, 96)
FILL_ICON = (205, 214, 232, 110)
PINK = (218, 206, 222, 70)
STROKE = (58, 70, 86, 232)
HIGHLIGHT = (255, 255, 255, 200)
VALVE = (58, 70, 86, 220)


def die(msg: str) -> None:
    raise SystemExit(msg)


def load_rgba(path: Path) -> Image.Image:
    if not path.is_file():
        die(f"missing source: {path}")
    im = Image.open(path).convert("RGBA")
    if im.size[0] < 8 or im.size[1] < 8:
        return Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    if im.size != (512, 512):
        im = im.resize((512, 512), Image.Resampling.NEAREST)
    return im


def alpha_mask(im: Image.Image, thresh: int = 16) -> Image.Image:
    a = im.split()[-1]
    return a.point(lambda v: 255 if v > thresh else 0)


def mask_bbox(mask: Image.Image):
    return mask.getbbox()


def mask_centroid(mask: Image.Image):
    px = mask.load()
    sx = sy = n = 0
    w, h = mask.size
    for y in range(h):
        for x in range(w):
            if px[x, y]:
                sx += x
                sy += y
                n += 1
    if n == 0:
        return None
    return sx / n, sy / n


def save_png(im: Image.Image, path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    last_err = None
    for _ in range(6):
        try:
            im.save(path, "PNG")
            last_err = None
            break
        except OSError as err:
            last_err = err
            time.sleep(0.25)
    if last_err is not None:
        raise last_err
    dds = path.with_suffix(".dds")
    if dds.is_file():
        dds.unlink()


def require_bodies() -> None:
    for body in BODIES:
        for d in DIRS:
            p = BODY_REF / f"Naked_{body}_BaseBody_{d}.png"
            if not p.is_file():
                die(f"missing body ref: {p}")
    ensure_vanilla_bodies()
    for body in BODIES:
        for d in DIRS:
            p = VANILLA_REF / f"Naked_{body}_{d}.png"
            if not p.is_file():
                die(f"missing vanilla body: {p}")


def require_sources() -> None:
    if not SAR_VAGINA.is_dir():
        die(f"SAR vagina folder missing: {SAR_VAGINA}")
    south = SAR_VAGINA / "Vagina_3_south.png"
    north = SAR_VAGINA / "Vagina_3_north.png"
    if not south.is_file() or not north.is_file():
        die("SAR vagina south/north masks missing")
    if mask_bbox(alpha_mask(load_rgba(south))) is None:
        die("SAR vagina south mask is empty")
    if not SAR_SKELETON.is_file():
        die(f"SAR skeleton missing: {SAR_SKELETON}")
    require_bodies()


def require_breast_sources() -> None:
    probe = SAR_BM / "Breasts_Female_3_south.png"
    if not probe.is_file() or mask_bbox(alpha_mask(load_rgba(probe))) is None:
        die(f"accepted SAR breast cup missing: {probe}")
    require_bodies()


def require_cum_sources() -> None:
    for name in ("Penis_Male_3_south.png", "Balls_Male_3_south.png"):
        probe = SAR_PM / name
        if not probe.is_file() or mask_bbox(alpha_mask(load_rgba(probe))) is None:
            die(f"accepted SAR cum cup missing: {probe}")
    require_bodies()


def scale_mask(mask: Image.Image, scale: float) -> Image.Image:
    c = mask_centroid(mask)
    if c is None:
        die("cannot scale empty mask")
    cx, cy = c
    w, h = mask.size
    nw, nh = max(1, int(round(w * scale))), max(1, int(round(h * scale)))
    scaled = mask.resize((nw, nh), Image.Resampling.NEAREST)
    canvas = Image.new("L", (w, h), 0)
    ox = int(round(cx - cx * scale))
    oy = int(round(cy - cy * scale))
    canvas.paste(scaled, (ox, oy))
    return canvas


def dilate(mask: Image.Image, radius: int) -> Image.Image:
    k = radius * 2 + 1
    return mask.filter(ImageFilter.MaxFilter(k))


def erode(mask: Image.Image, radius: int) -> Image.Image:
    k = radius * 2 + 1
    return mask.filter(ImageFilter.MinFilter(k))


def glass_from_mask(mask: Image.Image, facing: str, faint: bool = False) -> Image.Image:
    if mask_bbox(mask) is None:
        die("refusing to write empty pump art")
    cup = dilate(mask, 3)
    inner = erode(cup, 2)
    outline = Image.new("L", cup.size, 0)
    cup_px, inner_px, outline_px = cup.load(), inner.load(), outline.load()
    w, h = cup.size
    for y in range(h):
        for x in range(w):
            if cup_px[x, y] and not inner_px[x, y]:
                outline_px[x, y] = 255

    fill_a = 48 if faint else FILL[3]
    stroke_a = 140 if faint else STROKE[3]
    img = Image.new("RGBA", cup.size, (0, 0, 0, 0))
    px = img.load()
    for y in range(h):
        for x in range(w):
            if cup_px[x, y]:
                px[x, y] = (FILL[0], FILL[1], FILL[2], fill_a)
            if inner_px[x, y] and facing == "south":
                # faint ice-pink refraction inside the cup
                r, g, b, a = px[x, y]
                px[x, y] = (
                    min(255, (r + PINK[0]) // 2),
                    min(255, (g + PINK[1]) // 2),
                    min(255, (b + PINK[2]) // 2),
                    a,
                )
            if outline_px[x, y]:
                px[x, y] = (STROKE[0], STROKE[1], STROKE[2], stroke_a)

    box = cup.getbbox()
    if box is None:
        die("cup bbox missing")
    x0, y0, x1, y1 = box
    draw = ImageDraw.Draw(img)
    # upper-left arc highlight
    hx0 = x0 + 2
    hy0 = y0 + 2
    hx1 = x0 + max(6, (x1 - x0) // 2)
    hy1 = y0 + max(6, (y1 - y0) // 2)
    draw.arc((hx0, hy0, hx1, hy1), 200, 320, fill=HIGHLIGHT, width=2)
    # compact bottom valve, distinct from the cum-pump sleeve
    vx = (x0 + x1) // 2
    vy = y1 - 1
    draw.ellipse((vx - 3, vy - 2, vx + 3, vy + 4), outline=VALVE, width=1)
    draw.rectangle((vx - 1, vy + 3, vx + 1, vy + 6), fill=VALVE)
    if mask_bbox(alpha_mask(img)) is None:
        die("generated cup is empty")
    return img


def vagina_mask_for(size: int, facing: str) -> Image.Image:
    south = alpha_mask(load_rgba(SAR_VAGINA / "Vagina_3_south.png"))
    if facing == "south":
        src = SAR_VAGINA / f"Vagina_{size}_south.png"
        mask = alpha_mask(load_rgba(src)) if src.is_file() else south
        if mask_bbox(mask) is None:
            mask = south
        return scale_mask(mask, TIER_SCALE[size])
    if facing == "north":
        src = SAR_VAGINA / f"Vagina_{size}_north.png"
        mask = alpha_mask(load_rgba(src)) if src.is_file() else south
        if mask_bbox(mask) is None:
            mask = south
        return scale_mask(mask, TIER_SCALE[size])
    # SAR east vagina sources are 4x4 empty placeholders.
    scaled = scale_mask(south, TIER_SCALE[size])
    box = scaled.getbbox()
    cx = (box[0] + box[2]) / 2
    cy = (box[1] + box[3]) / 2
    side = Image.new("L", (512, 512), 0)
    draw = ImageDraw.Draw(side)
    rw = max(5, int((box[2] - box[0]) * 0.38))
    rh = max(8, int((box[3] - box[1]) * 0.92))
    draw.ellipse((cx - rw, cy - rh, cx + rw, cy + rh), fill=255)
    return side


def parse_vec3(text: str):
    raw = text.strip().strip("()")
    parts = [p.strip() for p in raw.split(",")]
    if len(parts) != 3:
        die(f"bad skeleton vector: {text}")
    return float(parts[0]), float(parts[1]), float(parts[2])


def vagina_bone_uv(body: str, facing: str):
    tree = ET.parse(SAR_SKELETON)
    for skeleton in tree.findall(".//skeletons/li"):
        body_type = skeleton.findtext("bodyType")
        if body_type != body:
            continue
        for bone in skeleton.findall("./Bones/li"):
            if bone.findtext("name") != "Vagina":
                continue
            pos = bone.findtext(f"{facing}/InitialPosition")
            if not pos:
                die(f"missing Vagina {facing} bone for {body}")
            return parse_vec3(pos)
    die(f"SAR skeleton has no Vagina bone for {body}")


def vagina_source_centroid(facing: str):
    # SAR east vagina textures are 4x4 empty; east uses the south organ pixel.
    src_facing = "south" if facing == "east" else facing
    src = SAR_VAGINA / f"Vagina_3_{src_facing}.png"
    c = mask_centroid(alpha_mask(load_rgba(src)))
    if c is None:
        die(f"SAR vagina {src_facing} centroid missing")
    return c


def sar_overlay_anchor(body: str, facing: str):
    # SAR draws Vagina_* near canvas center, then shifts by skeleton UV * 512.
    cx, cy = vagina_source_centroid(facing)
    bx, _by, bz = vagina_bone_uv(body, facing)
    return cx + bx * 512.0, cy - bz * 512.0


def load_vanilla(body: str, facing: str) -> Image.Image:
    im = Image.open(VANILLA_REF / f"Naked_{body}_{facing}.png").convert("RGBA")
    if im.size != (512, 512):
        im = im.resize((512, 512), Image.Resampling.NEAREST)
    return im


def load_sar_body(body: str, facing: str) -> Image.Image:
    return load_rgba(BODY_REF / f"Naked_{body}_BaseBody_{facing}.png")


def sar_genital_centroid(body: str, facing: str):
    # Inner dark marks on SAR bodies are the drawn crotch, not the outer outline.
    im = load_sar_body(body, facing)
    px = im.load()
    w, h = im.size
    body_pts = []
    dark = []
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a > 16:
                body_pts.append((x, y))
                if r < 90 and g < 90 and b < 90:
                    dark.append((x, y))
    if not body_pts or not dark:
        die(f"SAR body {body} {facing} has no anatomy marks")
    xs = [p[0] for p in body_pts]
    ys = [p[1] for p in body_pts]
    x0, y0, x1, y1 = min(xs), min(ys), max(xs) + 1, max(ys) + 1
    trans = {(x, y) for y in range(h) for x in range(w) if px[x, y][3] <= 16}
    inner = []
    for x, y in dark:
        outline = False
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if nx < 0 or ny < 0 or nx >= w or ny >= h or (nx, ny) in trans:
                outline = True
                break
        if not outline:
            inner.append((x, y))
    band_y = y0 + int((y1 - y0) * 0.55)
    cand = [(x, y) for x, y in inner if y >= band_y]
    if facing == "east":
        mid = (x0 + x1) // 2
        cand = [(x, y) for x, y in cand if x >= mid]
    else:
        third = (x1 - x0) // 3
        cand = [(x, y) for x, y in cand if x0 + third <= x < x0 + 2 * third]
    if not cand:
        cand = [(x, y) for x, y in inner if y >= band_y]
    if not cand:
        die(f"SAR genital mark missing for {body} {facing}")
    cx = sum(p[0] for p in cand) / len(cand)
    cy = sum(p[1] for p in cand) / len(cand)
    fx = (cx - x0) / max(1, x1 - x0)
    fy = (cy - y0) / max(1, y1 - y0)
    return fx, fy


def body_anchor(body: str, facing: str):
    # Map SAR drawn crotch ratios onto the vanilla torso of the same body type.
    fx, fy = sar_genital_centroid(body, facing)
    van = load_vanilla(body, facing)
    box = mask_bbox(alpha_mask(van))
    if box is None:
        die(f"vanilla body empty: {body} {facing}")
    x0, y0, x1, y1 = box
    return x0 + fx * (x1 - x0), y0 + fy * (y1 - y0)


def mask_array(im: Image.Image) -> np.ndarray:
    return np.array(alpha_mask(im), dtype=np.uint8) > 0


def cup_overflow(cup: Image.Image, body: Image.Image) -> int:
    return int(np.logical_and(mask_array(cup), np.logical_not(mask_array(body))).sum())


def snap_inside_body(body: Image.Image, x: float, y: float):
    px = alpha_mask(body).load()
    w, h = body.size
    ix, iy = int(round(x)), int(round(y))
    if 0 <= ix < w and 0 <= iy < h and px[ix, iy]:
        return float(ix), float(iy)
    best = None
    best_d = None
    box = mask_bbox(alpha_mask(body))
    if box is None:
        die("cannot snap onto empty body")
    for yy in range(box[1], box[3]):
        for xx in range(box[0], box[2]):
            if not px[xx, yy]:
                continue
            d = (xx - x) * (xx - x) + (yy - y) * (yy - y)
            if best_d is None or d < best_d:
                best_d = d
                best = (float(xx), float(yy))
    if best is None:
        die("cannot snap onto body")
    return best


def shift_rgba(im: Image.Image, dx: int, dy: int) -> Image.Image:
    canvas = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    canvas.paste(im, (dx, dy))
    return canvas


def clamp_cup(cup: Image.Image, body: Image.Image) -> Image.Image:
    cup_m = mask_array(cup)
    body_m = mask_array(body)
    if not np.logical_and(cup_m, np.logical_not(body_m)).any():
        return cup
    h, w = cup_m.shape
    for rad in range(1, 81):
        for dy in range(-rad, rad + 1):
            for dx in range(-rad, rad + 1):
                if max(abs(dx), abs(dy)) != rad:
                    continue
                shifted = np.zeros_like(cup_m)
                y0, y1 = max(0, dy), min(h, h + dy)
                x0, x1 = max(0, dx), min(w, w + dx)
                shifted[y0:y1, x0:x1] = cup_m[y0 - dy : y1 - dy, x0 - dx : x1 - dx]
                if not np.logical_and(shifted, np.logical_not(body_m)).any():
                    return shift_rgba(cup, dx, dy)
    die("cannot keep worn cup inside vanilla body")


def place_mask(mask: Image.Image, cx: float, cy: float) -> Image.Image:
    c = mask_centroid(mask)
    if c is None:
        die("cannot place empty mask")
    dx = int(round(cx - c[0]))
    dy = int(round(cy - c[1]))
    canvas = Image.new("L", (512, 512), 0)
    canvas.paste(mask, (dx, dy))
    return canvas


def generate_sar() -> int:
    n = 0
    for size in SIZES:
        for facing in DIRS:
            cup = glass_from_mask(vagina_mask_for(size, facing), facing)
            save_png(cup, SAR_OUT / f"Vagina_{size}_{facing}.png")
            n += 1
            for body in BODIES:
                # SAR body-part art stays in vagina pixel space; body variants share the cup.
                save_png(cup, SAR_OUT / f"Vagina_{body}_{size}_{facing}.png")
                n += 1
    return n


def generate_worn() -> int:
    n = 0
    for body in BODIES:
        for facing in DIRS:
            cx, cy = body_anchor(body, facing)
            vanilla = load_vanilla(body, facing)
            default = None
            for size in SIZES:
                placed = place_mask(vagina_mask_for(size, facing), cx, cy)
                cup = clamp_cup(glass_from_mask(placed, facing, faint=(facing == "north")), vanilla)
                save_png(cup, WORN_OUT / f"PortableVaginaPump_{body}_{size}_{facing}.png")
                n += 1
                if size == 3:
                    default = cup
            save_png(default, WORN_OUT / f"PortableVaginaPump_{body}_{facing}.png")
            n += 1
    return n


def generate_icon() -> None:
    img = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    # inverted egg / heart cup, centered with ~10% margin
    cup = [(78, 58), (128, 42), (178, 58), (196, 108), (176, 168), (128, 196), (80, 168), (60, 108)]
    draw.polygon(cup, fill=FILL_ICON)
    draw.line(cup + [cup[0]], fill=STROKE, width=4)
    draw.arc((86, 58, 150, 120), 200, 330, fill=HIGHLIGHT, width=3)
    draw.ellipse((116, 188, 140, 210), outline=STROKE, width=3)
    draw.rectangle((124, 208, 132, 220), fill=STROKE)
    save_png(img, ICON_OUT)


def overlay(body: Image.Image, layer: Image.Image) -> Image.Image:
    canvas = body.copy()
    canvas.alpha_composite(layer)
    return canvas


def thumb(im: Image.Image, size=96) -> Image.Image:
    canvas = Image.new("RGBA", im.size, (92, 92, 96, 255))
    canvas.alpha_composite(im.convert("RGBA"))
    return canvas.convert("RGB").resize((size, size), Image.Resampling.NEAREST)


def generate_preview() -> None:
    try:
        font = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 16)
        font_t = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 24)
    except OSError:
        font = ImageFont.load_default()
        font_t = font

    icon = load_rgba(ICON_OUT)
    breast = load_rgba(TEX / "Things" / "Item" / "Apparel" / "PortableBreastPump.png")
    cum = load_rgba(TEX / "Things" / "Item" / "Apparel" / "PortableCumPump.png")

    cell = 88
    W = 1820
    H = 860
    sheet = Image.new("RGB", (W, H), (16, 16, 18))
    draw = ImageDraw.Draw(sheet)
    draw.text((16, 12), "吸阴泵统一验收对照", font=font_t, fill=(230, 230, 230))
    draw.text((16, 44), "物品图浅底/深底。身体行：SAR裸体 | SAR罩按骨骼 | 原版身体叠无SAR穿戴。", font=font, fill=(170, 170, 170))

    y = 72
    x = 16
    for label, im, bg in (
        ("吸奶", breast, (230, 230, 230)),
        ("吸精", cum, (230, 230, 230)),
        ("吸阴浅底", icon, (230, 230, 230)),
        ("吸阴深底", icon, (32, 32, 36)),
    ):
        tile = Image.new("RGBA", im.size, bg + (255,))
        tile.alpha_composite(im)
        sheet.paste(tile.convert("RGB").resize((cell, cell), Image.Resampling.LANCZOS), (x, y))
        draw.text((x, y + cell + 2), label, font=font, fill=(230, 230, 230))
        x += cell + 12

    y = 72 + cell + 28
    for body in BODIES:
        nude = load_sar_body(body, "south")
        vanilla = load_vanilla(body, "south")
        cx, cy = sar_overlay_anchor(body, "south")
        draw.text((16, y + 32), body, font=font, fill=(230, 230, 230))
        x = 80
        for size in SIZES:
            sar = load_rgba(SAR_OUT / f"Vagina_{body}_{size}_south.png")
            worn = load_rgba(WORN_OUT / f"PortableVaginaPump_{body}_{size}_south.png")
            sar_placed = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
            sc = mask_centroid(alpha_mask(sar))
            if sc is not None:
                sar_placed.paste(sar, (int(round(cx - sc[0])), int(round(cy - sc[1]))))
            sheet.paste(thumb(nude, cell), (x, y))
            sheet.paste(thumb(overlay(nude, sar_placed), cell), (x + cell + 2, y))
            sheet.paste(thumb(overlay(vanilla, worn), cell), (x + 2 * (cell + 2), y))
            draw.text((x, y + cell + 1), str(size), font=font, fill=(170, 170, 170))
            x += 3 * (cell + 2) + 10
        y += cell + 22

    PREVIEW_OUT.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(PREVIEW_OUT, "PNG")
    print(PREVIEW_OUT)


def map_sar_xy_to_vanilla(body: str, facing: str, x: float, y: float):
    sar = load_sar_body(body, facing)
    van = load_vanilla(body, facing)
    sb = mask_bbox(alpha_mask(sar))
    vb = mask_bbox(alpha_mask(van))
    if sb is None or vb is None:
        die(f"empty body bbox for {body} {facing}")
    fx = (x - sb[0]) / max(1, sb[2] - sb[0])
    fy = (y - sb[1]) / max(1, sb[3] - sb[1])
    fy = min(0.98, max(0.02, fy))
    return vb[0] + fx * (vb[2] - vb[0]), vb[1] + fy * (vb[3] - vb[1])


def scale_rgba_about(im: Image.Image, scale: float, cx: float, cy: float) -> Image.Image:
    if abs(scale - 1.0) < 1e-3:
        return im
    box = mask_bbox(alpha_mask(im))
    if box is None:
        die("cannot scale empty worn layer")
    crop = im.crop(box)
    nw = max(1, int(round(crop.size[0] * scale)))
    nh = max(1, int(round(crop.size[1] * scale)))
    scaled = crop.resize((nw, nh), Image.Resampling.NEAREST)
    canvas = Image.new("RGBA", im.size, (0, 0, 0, 0))
    ox = int(round(cx - (cx - box[0]) * scale))
    oy = int(round(cy - (cy - box[1]) * scale))
    canvas.paste(scaled, (ox, oy))
    if mask_bbox(alpha_mask(canvas)) is None:
        die("scaled worn layer vanished")
    return canvas


def fade_rgba(im: Image.Image, factor: float) -> Image.Image:
    out = im.copy()
    px = out.load()
    w, h = out.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a:
                px[x, y] = (r, g, b, max(1, int(round(a * factor))))
    return out


def local_body_width(body: Image.Image, y: float, band: int = 18) -> int:
    px = alpha_mask(body).load()
    w, h = body.size
    xs = []
    for yy in range(max(0, int(y) - band), min(h, int(y) + band + 1)):
        for x in range(w):
            if px[x, yy]:
                xs.append(x)
    if not xs:
        return 0
    return max(xs) - min(xs) + 1


def place_rgba_at(im: Image.Image, tx: float, ty: float) -> Image.Image:
    c = mask_centroid(alpha_mask(im))
    if c is None:
        die("cannot place empty worn layer")
    return shift_rgba(im, int(round(tx - c[0])), int(round(ty - c[1])))


def fit_layer_to_body(layer: Image.Image, body: Image.Image, tx: float, ty: float) -> Image.Image:
    tx, ty = snap_inside_body(body, tx, ty)
    placed = place_rgba_at(layer, tx, ty)
    box = mask_bbox(alpha_mask(placed))
    if box is None:
        die("fitted worn layer is empty")
    width = local_body_width(body, ty)
    cup_w = box[2] - box[0]
    if width and cup_w > width * 0.90:
        placed = scale_rgba_about(placed, (width * 0.90) / cup_w, tx, ty)
    if cup_overflow(placed, body):
        try:
            placed = clamp_cup(placed, body)
        except SystemExit:
            pass
    for _ in range(8):
        if cup_overflow(placed, body) == 0:
            break
        placed = scale_rgba_about(placed, 0.94, tx, ty)
        if cup_overflow(placed, body):
            try:
                placed = clamp_cup(placed, body)
            except SystemExit:
                pass
    if cup_overflow(placed, body):
        die("cannot keep worn cup inside vanilla body")
    if mask_bbox(alpha_mask(placed)) is None:
        die("fitted worn layer vanished")
    return placed


def breast_cup_source(body: str, size: int, facing: str):
    path = SAR_BM / f"Breasts_{body}_{size}_{facing}.png"
    if path.is_file():
        cup = load_rgba(path)
        if mask_bbox(alpha_mask(cup)) is not None:
            return cup
    if facing == "north":
        return None
    if body == "Male":
        base = SAR_BM / f"Breasts_Male_0_{facing}.png"
        if base.is_file():
            cup = load_rgba(base)
            if mask_bbox(alpha_mask(cup)) is not None:
                c = mask_centroid(alpha_mask(cup))
                return scale_rgba_about(cup, MALE_BREAST_SCALE[size], c[0], c[1])
    fallback = SAR_BM / f"Breasts_Female_{min(size, 6)}_{facing}.png"
    if fallback.is_file():
        cup = load_rgba(fallback)
        if mask_bbox(alpha_mask(cup)) is not None:
            return cup
    return None


def north_breast_rims(body_im: Image.Image, cy: float, size: int) -> Image.Image:
    px = alpha_mask(body_im).load()
    w, h = body_im.size
    y = min(h - 1, max(0, int(round(cy))))
    xs = [x for x in range(w) if px[x, y]]
    if not xs:
        die("north body has no chest row for breast rims")
    left, right = min(xs), max(xs)
    img = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    rw = 10 + size
    rh = 16 + size * 2
    fill = (FILL[0], FILL[1], FILL[2], 150)
    for edge, sign in ((left, 1), (right, -1)):
        cx = edge + sign * (rw - 1)
        draw.ellipse((cx - rw, cy - rh, cx + rw, cy + rh), fill=fill, outline=STROKE, width=2)
    if mask_bbox(alpha_mask(img)) is None:
        die("north breast rims are empty")
    return img


def generate_breast_worn() -> int:
    n = 0
    for body in BODIES:
        for facing in DIRS:
            vanilla = load_vanilla(body, facing)
            default = None
            south_anchor = None
            if facing == "north":
                ref = breast_cup_source(body, 3 if body != "Male" else 0, "south")
                if ref is None:
                    ref = breast_cup_source("Female", 3, "south")
                rc = mask_centroid(alpha_mask(ref))
                sar_south = load_sar_body(body, "south")
                sb = mask_bbox(alpha_mask(sar_south))
                fx = (rc[0] - sb[0]) / max(1, sb[2] - sb[0])
                fy = (rc[1] - sb[1]) / max(1, sb[3] - sb[1])
                vb = mask_bbox(alpha_mask(vanilla))
                south_anchor = (vb[0] + fx * (vb[2] - vb[0]), vb[1] + fy * (vb[3] - vb[1]))
            for size in BREAST_SIZES:
                cup = breast_cup_source(body, size, facing)
                if cup is None:
                    if facing != "north":
                        die(f"breast cup missing: {body} {size} {facing}")
                    cup = north_breast_rims(vanilla, south_anchor[1], size)
                    worn = fit_layer_to_body(cup, vanilla, south_anchor[0], south_anchor[1])
                else:
                    c = mask_centroid(alpha_mask(cup))
                    tx, ty = map_sar_xy_to_vanilla(body, facing, c[0], c[1])
                    worn = fit_layer_to_body(cup, vanilla, tx, ty)
                save_png(worn, WORN_BM / f"PortableBreastPump_{body}_{size}_{facing}.png")
                n += 1
                if size == 3:
                    default = worn
            if default is None:
                default = load_rgba(WORN_BM / f"PortableBreastPump_{body}_3_{facing}.png")
            save_png(default, WORN_BM / f"PortableBreastPump_{body}_{facing}.png")
            n += 1
    return n


def cum_layer(body: str, size: int, facing: str) -> Image.Image:
    canvas = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    found = False
    for part in ("Balls", "Penis"):
        path = SAR_PM / f"{part}_{body}_{size}_{facing}.png"
        if not path.is_file():
            path = SAR_PM / f"{part}_{size}_{facing}.png"
        if not path.is_file():
            continue
        layer = load_rgba(path)
        if mask_bbox(alpha_mask(layer)) is None:
            continue
        canvas.alpha_composite(layer)
        found = True
    if not found:
        die(f"cum cup missing: {body} {size} {facing}")
    return canvas


def lift_inside_body(worn: Image.Image, body: Image.Image, inset: int = 10) -> Image.Image:
    bb = mask_bbox(alpha_mask(worn))
    vb = mask_bbox(alpha_mask(body))
    if bb is None or vb is None:
        return worn
    need = bb[3] - (vb[3] - inset)
    if need <= 0:
        return worn
    for dy in range(-need, -need - 24, -1):
        shifted = shift_rgba(worn, 0, dy)
        if cup_overflow(shifted, body) == 0:
            return shifted
    return worn


def generate_cum_worn() -> int:
    n = 0
    for body in BODIES:
        for facing in DIRS:
            vanilla = load_vanilla(body, facing)
            cx, cy = body_anchor(body, facing)
            default = None
            for size in SIZES:
                layer = cum_layer(body, size, facing)
                worn = fit_layer_to_body(layer, vanilla, cx, cy)
                worn = lift_inside_body(worn, vanilla)
                if facing == "north":
                    worn = fade_rgba(worn, 0.70)
                    if cup_overflow(worn, vanilla):
                        worn = clamp_cup(worn, vanilla)
                save_png(worn, WORN_PM / f"PortableCumPump_{body}_{size}_{facing}.png")
                n += 1
                if size == 3:
                    default = worn
            save_png(default, WORN_PM / f"PortableCumPump_{body}_{facing}.png")
            n += 1
    return n


def brighten_breast_icon() -> None:
    im = load_rgba(ICON_BM)
    alphas = sorted(p[3] for p in im.getdata() if p[3] > 0)
    if not alphas:
        die("breast pump icon is empty")
    med = alphas[len(alphas) // 2]
    if med >= 90:
        return
    px = im.load()
    w, h = im.size
    scale = 105 / max(1, med)
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a <= 0:
                continue
            if a < 200:
                a = min(180, int(round(a * scale)))
                r = min(255, int(round(r * 0.45 + FILL[0] * 0.55)))
                g = min(255, int(round(g * 0.45 + FILL[1] * 0.55)))
                b = min(255, int(round(b * 0.45 + FILL[2] * 0.55)))
            px[x, y] = (r, g, b, a)
    save_png(im, ICON_BM)


def body_thumb(im: Image.Image, scale: int = 4) -> Image.Image:
    canvas = Image.new("RGBA", im.size, (18, 18, 20, 255))
    canvas.alpha_composite(im.convert("RGBA"))
    w, h = canvas.size
    return canvas.convert("RGB").resize((w * scale, h * scale), Image.Resampling.NEAREST)


def write_official_sheet(path: Path, title: str, facing: str, sizes, worn_path, zoom: bool = False) -> None:
    try:
        font = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 22)
        font_t = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 30)
    except OSError:
        font = ImageFont.load_default()
        font_t = font
    thumbs = []
    for body in BODIES:
        vanilla = load_vanilla(body, facing)
        row = [("裸体", vanilla)]
        for size in sizes:
            worn = load_rgba(worn_path(body, size, facing))
            row.append((str(size), overlay(vanilla, worn)))
        thumbs.append((body, row))
    cell_w = thumbs[0][1][0][1].size[0] * 4
    cell_h = thumbs[0][1][0][1].size[1] * 4
    if zoom:
        cell_w = 420
        cell_h = 420
    cols = 1 + len(sizes)
    W = 80 + cols * (cell_w + 16)
    H = 90 + len(BODIES) * (cell_h + 36)
    sheet = Image.new("RGB", (W, H), (16, 16, 18))
    draw = ImageDraw.Draw(sheet)
    draw.text((16, 12), title, font=font_t, fill=(230, 230, 230))
    draw.text((16, 50), "左：官方原版躯干。右：叠无 SAR 穿戴。最近邻放大。", font=font, fill=(170, 170, 170))
    y = 86
    for body, row in thumbs:
        draw.text((16, y + cell_h // 2), body, font=font, fill=(230, 230, 230))
        x = 80
        for label, im in row:
            if zoom:
                src = im if label == "裸体" else overlay(load_vanilla(body, facing), load_rgba(worn_path(body, int(label), facing)))
                focus_size = sizes[min(1, len(sizes) - 1)] if label == "裸体" else int(label)
                focus = load_rgba(worn_path(body, focus_size, facing))
                box = mask_bbox(alpha_mask(focus)) or mask_bbox(alpha_mask(src))
                if box is None:
                    crop = src
                else:
                    pad = 28
                    crop = src.crop((max(0, box[0] - pad), max(0, box[1] - pad), min(512, box[2] + pad), min(512, box[3] + pad)))
                tile = body_thumb(crop, 1).resize((cell_w, cell_h), Image.Resampling.NEAREST)
            else:
                tile = body_thumb(im, 4)
            sheet.paste(tile, (x, y))
            draw.text((x, y + cell_h + 4), label, font=font, fill=(170, 170, 170))
            x += cell_w + 16
        y += cell_h + 36
    path.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(path, "PNG")
    print(path)


def generate_breast_previews() -> None:
    for facing in DIRS:
        write_official_sheet(
            ROOT / "协同工作" / f"吸奶泵叠官方原版身体_{DIR_CN[facing]}.png",
            f"吸奶泵叠官方原版身体 · {DIR_CN[facing]}向",
            facing,
            [0, 3, 6],
            lambda body, size, facing: WORN_BM / f"PortableBreastPump_{body}_{size}_{facing}.png",
        )
    write_official_sheet(
        ROOT / "协同工作" / "吸奶泵胸位放大_南.png",
        "吸奶泵胸位放大 · 南向",
        "south",
        [0, 3, 6],
        lambda body, size, facing: WORN_BM / f"PortableBreastPump_{body}_{size}_{facing}.png",
        zoom=True,
    )
    write_official_sheet(
        ROOT / "协同工作" / "吸奶泵胸位放大_北.png",
        "吸奶泵胸位放大 · 北向",
        "north",
        [0, 3, 6],
        lambda body, size, facing: WORN_BM / f"PortableBreastPump_{body}_{size}_{facing}.png",
        zoom=True,
    )


def generate_cum_previews() -> None:
    for facing in DIRS:
        write_official_sheet(
            ROOT / "协同工作" / f"吸精泵叠官方原版身体_{DIR_CN[facing]}.png",
            f"吸精泵叠官方原版身体 · {DIR_CN[facing]}向",
            facing,
            [0, 3, 5],
            lambda body, size, facing: WORN_PM / f"PortableCumPump_{body}_{size}_{facing}.png",
        )
    write_official_sheet(
        ROOT / "协同工作" / "吸精泵裆位放大_南.png",
        "吸精泵裆位放大 · 南向",
        "south",
        [0, 3, 5],
        lambda body, size, facing: WORN_PM / f"PortableCumPump_{body}_{size}_{facing}.png",
        zoom=True,
    )
    write_official_sheet(
        ROOT / "协同工作" / "吸精泵裆位放大_东.png",
        "吸精泵裆位放大 · 东向",
        "east",
        [0, 3, 5],
        lambda body, size, facing: WORN_PM / f"PortableCumPump_{body}_{size}_{facing}.png",
        zoom=True,
    )


def generate_icon_preview() -> None:
    try:
        font = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 20)
        font_t = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 28)
    except OSError:
        font = ImageFont.load_default()
        font_t = font
    icons = [
        ("吸奶", load_rgba(ICON_BM)),
        ("吸精", load_rgba(ICON_PM)),
        ("吸阴", load_rgba(ICON_OUT)),
    ]
    cell = 160
    sheet = Image.new("RGB", (40 + 3 * (cell + 20), 80 + 2 * (cell + 36)), (16, 16, 18))
    draw = ImageDraw.Draw(sheet)
    draw.text((16, 12), "三泵物品图标统一对照", font=font_t, fill=(230, 230, 230))
    for row, bg in enumerate(((230, 230, 230), (32, 32, 36))):
        y = 60 + row * (cell + 36)
        x = 20
        for label, im in icons:
            tile = Image.new("RGBA", im.size, bg + (255,))
            tile.alpha_composite(im)
            sheet.paste(tile.convert("RGB").resize((cell, cell), Image.Resampling.NEAREST), (x, y))
            draw.text((x, y + cell + 4), label + ("浅底" if row == 0 else "深底"), font=font, fill=(230, 230, 230))
            x += cell + 20
    out = ROOT / "协同工作" / "三泵物品图标统一对照.png"
    sheet.save(out, "PNG")
    print(out)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--only", choices=["vagina", "breast", "cum", "icons", "previews", "all"], default="all")
    args = parser.parse_args()
    if args.only in ("vagina", "all"):
        require_sources()
        print("SAR", generate_sar())
        print("worn", generate_worn())
        generate_icon()
        generate_preview()
    if args.only in ("breast", "all"):
        require_breast_sources()
        print("breast worn", generate_breast_worn())
        brighten_breast_icon()
        generate_breast_previews()
        generate_icon_preview()
    if args.only in ("cum", "all"):
        require_cum_sources()
        print("cum worn", generate_cum_worn())
        generate_cum_previews()
    if args.only == "icons":
        require_breast_sources()
        brighten_breast_icon()
        generate_icon()
        generate_icon_preview()
    elif args.only == "previews":
        require_sources()
        generate_preview()
        require_breast_sources()
        generate_breast_previews()
        generate_icon_preview()
        require_cum_sources()
        generate_cum_previews()


if __name__ == "__main__":
    main()
