# -*- coding: utf-8 -*-
"""Generate unified portable vagina-pump art from SAR vagina masks.

Does not touch breast pump, cum pump, pads, plugs, jewelry, or wet stains
unless those modes are added later. Missing source masks abort before write.
"""
from __future__ import annotations

import argparse
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[1]
TEX = ROOT / "Textures"
BODY_REF = ROOT / "协同工作" / "纳米衣贴图" / "身形"
SAR_ROOT = ROOT.parent / "sized-apparel-zero"
SAR_VAGINA = SAR_ROOT / "Textures" / "SizedApparel" / "BodyParts" / "Human" / "Vagina"
SAR_SKELETON = SAR_ROOT / "1.7" / "Defs" / "SkeletonDef" / "_HumanSkeletonDef.xml"
SAR_OUT = TEX / "SizedApparel" / "ApparelBodyParts" / "MilkCum_PortableVaginaPump"
WORN_OUT = TEX / "Things" / "Pawn" / "Humanlike" / "Apparel" / "PortableVaginaPump"
ICON_OUT = TEX / "Things" / "Item" / "Apparel" / "PortableVaginaPump.png"
PREVIEW_OUT = ROOT / "协同工作" / "吸阴泵统一验收对照.png"

BODIES = ["Female", "Thin", "Fat", "Male", "Hulk"]
DIRS = ["south", "east", "north"]
SIZES = list(range(6))
TIER_SCALE = {0: 0.82, 1: 0.90, 2: 0.96, 3: 1.00, 4: 1.10, 5: 1.20}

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
    im.save(path, "PNG")
    dds = path.with_suffix(".dds")
    if dds.is_file():
        dds.unlink()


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
    for body in BODIES:
        for d in DIRS:
            p = BODY_REF / f"Naked_{body}_BaseBody_{d}.png"
            if not p.is_file():
                die(f"missing body ref: {p}")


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


def body_anchor(body: str, facing: str):
    # SAR draws Vagina_* near canvas center, then shifts by skeleton UV * 512.
    # No-SAR worn art uses body-mesh UV, so the cup sits on that overlay point.
    cx, cy = vagina_source_centroid(facing)
    bx, _by, bz = vagina_bone_uv(body, facing)
    return cx + bx * 512.0, cy - bz * 512.0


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
            default = None
            for size in SIZES:
                placed = place_mask(vagina_mask_for(size, facing), cx, cy)
                cup = glass_from_mask(placed, facing, faint=(facing == "north"))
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
    draw.text((16, 44), "物品图浅底/深底。身体行：裸体 | SAR罩贴到裆位对照 | 无SAR穿戴。SAR 实机仍走骨骼偏移。", font=font, fill=(170, 170, 170))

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
        nude = load_rgba(BODY_REF / f"Naked_{body}_BaseBody_south.png")
        cx, cy = body_anchor(body, "south")
        draw.text((16, y + 32), body, font=font, fill=(230, 230, 230))
        x = 80
        for size in SIZES:
            sar = load_rgba(SAR_OUT / f"Vagina_{body}_{size}_south.png")
            worn = load_rgba(WORN_OUT / f"PortableVaginaPump_{body}_{size}_south.png")
            sar_placed = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
            sc = mask_centroid(alpha_mask(sar))
            if sc is not None:
                sar_placed.paste(sar, (int(round(cx - sc[0])), int(round(cy - sc[1]))), sar)
            sheet.paste(thumb(nude, cell), (x, y))
            sheet.paste(thumb(overlay(nude, sar_placed), cell), (x + cell + 2, y))
            sheet.paste(thumb(overlay(nude, worn), cell), (x + 2 * (cell + 2), y))
            draw.text((x, y + cell + 1), str(size), font=font, fill=(170, 170, 170))
            x += 3 * (cell + 2) + 10
        y += cell + 22

    PREVIEW_OUT.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(PREVIEW_OUT, "PNG")
    print(PREVIEW_OUT)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--only", choices=["vagina", "breast", "cum", "icons", "previews", "all"], default="all")
    args = parser.parse_args()
    if args.only in ("breast", "cum"):
        die(f"--only {args.only} is not part of the vagina-pump pass")
    require_sources()
    if args.only in ("vagina", "all"):
        print("SAR", generate_sar())
        print("worn", generate_worn())
        generate_icon()
        generate_preview()
    elif args.only == "icons":
        generate_icon()
    elif args.only == "previews":
        generate_preview()


if __name__ == "__main__":
    main()
