# -*- coding: utf-8 -*-
"""Redraw vaginal plug worn art onto official vanilla crotches.

Keeps the gray flange and gold knob. Places each body/facing at the same
crotch anchor used by the no-SAR vagina pump. Does not touch anal plugs.
"""
from __future__ import annotations

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

from generate_portable_pumps_unified import (
    BODIES,
    DIRS,
    DIR_CN,
    ROOT,
    TEX,
    alpha_mask,
    body_anchor,
    body_thumb,
    clamp_cup,
    cup_overflow,
    die,
    fade_rgba,
    fit_layer_to_body,
    lift_inside_body,
    load_rgba,
    load_vanilla,
    local_body_width,
    mask_bbox,
    overlay,
    require_bodies,
    save_png,
    scale_rgba_about,
)

WORN = TEX / "Things" / "Pawn" / "Humanlike" / "Apparel" / "VagPlug"
ICON = TEX / "Things" / "Item" / "VagPlugLarge.png"

GRAY = (176, 182, 192, 235)
GRAY_DARK = (148, 154, 164, 240)
STROKE = (96, 102, 112, 245)
GOLD = (210, 176, 112, 245)
GOLD_STROKE = (140, 108, 64, 250)
HIGHLIGHT = (255, 240, 200, 190)


def draw_south(scale: float = 1.0) -> Image.Image:
    img = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, cy = 256, 256
    d.ellipse(
        (cx - int(28 * scale), cy + int(6 * scale), cx + int(28 * scale), cy + int(22 * scale)),
        fill=GRAY_DARK,
        outline=STROKE,
        width=2,
    )
    d.pieslice(
        (cx - int(20 * scale), cy - int(10 * scale), cx + int(20 * scale), cy + int(18 * scale)),
        200,
        340,
        fill=GRAY,
        outline=STROKE,
        width=2,
    )
    d.rectangle(
        (cx - int(4 * scale), cy - int(22 * scale), cx + int(4 * scale), cy - int(6 * scale)),
        fill=GRAY,
    )
    d.ellipse(
        (cx - int(9 * scale), cy - int(34 * scale), cx + int(9 * scale), cy - int(16 * scale)),
        fill=GOLD,
        outline=GOLD_STROKE,
        width=2,
    )
    d.ellipse(
        (cx - int(3 * scale), cy - int(30 * scale), cx + int(2 * scale), cy - int(25 * scale)),
        fill=HIGHLIGHT,
    )
    return img


def draw_east(scale: float = 1.0) -> Image.Image:
    img = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, cy = 256, 256
    d.ellipse(
        (cx - int(8 * scale), cy - int(16 * scale), cx + int(14 * scale), cy + int(16 * scale)),
        fill=GRAY,
        outline=STROKE,
        width=2,
    )
    d.ellipse(
        (cx + int(6 * scale), cy - int(6 * scale), cx + int(20 * scale), cy + int(10 * scale)),
        fill=GRAY_DARK,
        outline=STROKE,
        width=2,
    )
    d.rectangle(
        (cx + int(12 * scale), cy - int(4 * scale), cx + int(22 * scale), cy + int(4 * scale)),
        fill=GRAY,
    )
    d.ellipse(
        (cx + int(18 * scale), cy - int(8 * scale), cx + int(32 * scale), cy + int(8 * scale)),
        fill=GOLD,
        outline=GOLD_STROKE,
        width=2,
    )
    return img


def draw_north(scale: float = 1.0) -> Image.Image:
    img = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx, cy = 256, 256
    d.ellipse(
        (cx - int(22 * scale), cy - int(4 * scale), cx + int(22 * scale), cy + int(12 * scale)),
        fill=(160, 166, 176, 210),
        outline=STROKE,
        width=2,
    )
    d.ellipse(
        (cx - int(8 * scale), cy - int(14 * scale), cx + int(8 * scale), cy + int(2 * scale)),
        fill=(205, 175, 115, 220),
        outline=GOLD_STROKE,
        width=2,
    )
    return img


DRAW = {"south": draw_south, "east": draw_east, "north": draw_north}


def fit_plug(layer: Image.Image, body: Image.Image, tx: float, ty: float) -> Image.Image:
    width = local_body_width(body, ty)
    box = mask_bbox(alpha_mask(layer))
    if box is None:
        die("plug layer is empty")
    plug_w = box[2] - box[0]
    if width and plug_w > width * 0.72:
        c = ((box[0] + box[2]) / 2.0, (box[1] + box[3]) / 2.0)
        layer = scale_rgba_about(layer, (width * 0.72) / plug_w, c[0], c[1])
    worn = fit_layer_to_body(layer, body, tx, ty)
    worn = lift_inside_body(worn, body, inset=8)
    if cup_overflow(worn, body):
        worn = clamp_cup(worn, body)
    if cup_overflow(worn, body):
        die("cannot keep vaginal plug inside vanilla body")
    return worn


def generate_worn() -> int:
    n = 0
    defaults = {}
    for body in BODIES:
        for facing in DIRS:
            vanilla = load_vanilla(body, facing)
            tx, ty = body_anchor(body, facing)
            worn = fit_plug(DRAW[facing](), vanilla, tx, ty)
            if facing == "north":
                worn = fade_rgba(worn, 0.82)
                if cup_overflow(worn, vanilla):
                    worn = clamp_cup(worn, vanilla)
            save_png(worn, WORN / f"VagPlug_{body}_{facing}.png")
            n += 1
            if body == "Female":
                defaults[facing] = worn
    for facing in DIRS:
        save_png(defaults[facing], WORN / f"VagPlug_{facing}.png")
        n += 1
    return n


def generate_icon() -> None:
    src = draw_south(1.35)
    box = mask_bbox(alpha_mask(src))
    if box is None:
        die("plug icon source is empty")
    crop = src.crop(box)
    canvas = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    scale = min(180 / crop.size[0], 180 / crop.size[1])
    nw = max(1, int(round(crop.size[0] * scale)))
    nh = max(1, int(round(crop.size[1] * scale)))
    fitted = crop.resize((nw, nh), Image.Resampling.NEAREST)
    canvas.paste(fitted, ((256 - nw) // 2, (256 - nh) // 2))
    save_png(canvas, ICON)


def write_sheet(path: Path, title: str, facing: str, zoom: bool = False) -> None:
    try:
        font = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 22)
        font_t = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 30)
    except OSError:
        font = ImageFont.load_default()
        font_t = font
    rows = []
    for body in BODIES:
        vanilla = load_vanilla(body, facing)
        worn = load_rgba(WORN / f"VagPlug_{body}_{facing}.png")
        rows.append((body, vanilla, overlay(vanilla, worn), worn))
    cell = 420 if zoom else 512
    W = 80 + 2 * (cell + 16)
    H = 90 + len(BODIES) * (cell + 36)
    sheet = Image.new("RGB", (W, H), (16, 16, 18))
    draw = ImageDraw.Draw(sheet)
    draw.text((16, 12), title, font=font_t, fill=(230, 230, 230))
    draw.text((16, 50), "左：官方原版躯干。右：叠阴道塞穿戴。最近邻放大。", font=font, fill=(170, 170, 170))
    y = 86
    for body, vanilla, ov, worn in rows:
        draw.text((16, y + cell // 2), body, font=font, fill=(230, 230, 230))
        tiles = [vanilla, ov]
        x = 80
        for tile in tiles:
            if zoom:
                box = mask_bbox(alpha_mask(worn)) or mask_bbox(alpha_mask(tile))
                pad = 36
                crop = tile.crop(
                    (
                        max(0, box[0] - pad),
                        max(0, box[1] - pad),
                        min(512, box[2] + pad),
                        min(512, box[3] + pad),
                    )
                )
                img = body_thumb(crop, 1).resize((cell, cell), Image.Resampling.NEAREST)
            else:
                img = body_thumb(tile, 1).resize((cell, cell), Image.Resampling.NEAREST)
            sheet.paste(img, (x, y))
            x += cell + 16
        y += cell + 36
    path.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(path, "PNG")
    print(path)


def write_icon_preview() -> None:
    try:
        font = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 20)
        font_t = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 28)
    except OSError:
        font = ImageFont.load_default()
        font_t = font
    icon = Image.open(ICON).convert("RGBA")
    worn = load_rgba(WORN / "VagPlug_Female_south.png")
    box = mask_bbox(alpha_mask(worn))
    crop = worn.crop(box).resize((160, 160), Image.Resampling.NEAREST)
    sheet = Image.new("RGB", (420, 280), (16, 16, 18))
    draw = ImageDraw.Draw(sheet)
    draw.text((16, 12), "阴道塞物品图与穿戴对照", font=font_t, fill=(230, 230, 230))
    for i, (label, im, bg) in enumerate(
        (
            ("物品浅底", icon, (230, 230, 230)),
            ("物品深底", icon, (32, 32, 36)),
        )
    ):
        tile = Image.new("RGBA", im.size, bg + (255,))
        tile.alpha_composite(im)
        sheet.paste(tile.convert("RGB").resize((120, 120), Image.Resampling.NEAREST), (20 + i * 140, 60))
        draw.text((20 + i * 140, 186), label, font=font, fill=(230, 230, 230))
    worn_tile = Image.new("RGBA", (160, 160), (32, 32, 36, 255))
    worn_tile.alpha_composite(crop)
    sheet.paste(worn_tile.convert("RGB").resize((120, 120), Image.Resampling.NEAREST), (300, 60))
    draw.text((300, 186), "穿戴南向", font=font, fill=(230, 230, 230))
    out = ROOT / "协同工作" / "阴道塞物品与穿戴对照.png"
    sheet.save(out, "PNG")
    print(out)


def main() -> None:
    require_bodies()
    print("worn", generate_worn())
    generate_icon()
    for facing in DIRS:
        write_sheet(
            ROOT / "协同工作" / f"阴道塞叠官方原版身体_{DIR_CN[facing]}.png",
            f"阴道塞叠官方原版身体 · {DIR_CN[facing]}向",
            facing,
        )
        write_sheet(
            ROOT / "协同工作" / f"阴道塞裆位放大_{DIR_CN[facing]}.png",
            f"阴道塞裆位放大 · {DIR_CN[facing]}向",
            facing,
            zoom=True,
        )
    write_icon_preview()


if __name__ == "__main__":
    main()
