"""Generate worn body overlays: nursing pads, absorbent briefs (dry/wet), nipple rings."""
from __future__ import annotations

import os
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1] / "Textures"
SIZE = 512


def blank() -> Image.Image:
    return Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))


def save(img: Image.Image, rel: str) -> None:
    p = ROOT / rel.replace("/", os.sep)
    p.parent.mkdir(parents=True, exist_ok=True)
    img.save(p, "PNG")


def composite_blob(base: Image.Image, box, fill, blur: float = 1.2) -> Image.Image:
    layer = blank()
    ld = ImageDraw.Draw(layer)
    ld.rounded_rectangle(box, radius=14, fill=fill)
    if blur > 0:
        layer = layer.filter(ImageFilter.GaussianBlur(radius=blur))
    return Image.alpha_composite(base, layer)


def draw_pad_south(saturated: bool) -> Image.Image:
    img = blank()
    for ox in (218, 294):
        pad_fill = (118, 112, 108, 235) if saturated else (248, 244, 238, 215)
        pad_edge = (72, 68, 64, 240) if saturated else (198, 190, 178, 225)
        img = composite_blob(img, (ox - 40, 222, ox + 40, 298), pad_fill, 0.8)
        d = ImageDraw.Draw(img)
        d.rounded_rectangle([ox - 40, 222, ox + 40, 298], radius=16, outline=pad_edge, width=3)
        d.ellipse([ox - 26, 238, ox + 26, 282], outline=(255, 255, 255, 35 if not saturated else 18), width=2)
        if saturated:
            img = composite_blob(img, (ox - 22, 248, ox + 22, 278), (88, 82, 92, 200), 1.4)
            d = ImageDraw.Draw(img)
            d.ellipse([ox - 10, 258, ox + 10, 272], fill=(70, 66, 74, 210))
        else:
            d.line([(ox - 18, 228), (ox + 18, 228)], fill=(220, 215, 205, 160), width=2)
    return img


def draw_pad_east(saturated: bool) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx = 268
    fill = (118, 112, 108, 230) if saturated else (245, 240, 232, 210)
    d.ellipse([cx - 22, 228, cx + 34, 300], fill=fill, outline=(80, 75, 70, 230), width=3)
    if saturated:
        d.pieslice([cx - 6, 248, cx + 18, 286], 250, 360, fill=(82, 76, 86, 200))
        d.ellipse([cx + 4, 258, cx + 20, 276], fill=(64, 60, 68, 220))
    else:
        d.arc([cx - 14, 236, cx + 22, 290], 300, 60, fill=(210, 205, 195, 150), width=2)
    return img


def draw_pad_north(saturated: bool) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (228, 284):
        y0, y1 = 236, 268
        fill = (125, 118, 112, 200) if saturated else (235, 230, 222, 170)
        d.pieslice([ox - 28, y0, ox + 28, y1 + 36], 200, 340, fill=fill, outline=(90, 85, 78, 200), width=2)
    return img


def draw_briefs_south(saturated: bool) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    base = (246, 242, 236, 205) if not saturated else (130, 124, 118, 225)
    d.pieslice([198, 302, 314, 402], 195, 345, fill=base, outline=(100, 94, 88, 220), width=3)
    d.pieslice([210, 318, 302, 392], 200, 340, fill=base)
    if saturated:
        img = composite_blob(img, (228, 332, 284, 378), (92, 86, 98, 210), 2.0)
        d = ImageDraw.Draw(img)
        d.pieslice([236, 338, 276, 372], 210, 330, fill=(72, 68, 78, 220))
    else:
        d.pieslice([234, 336, 278, 370], 210, 330, fill=(252, 250, 246, 180), outline=(210, 205, 198, 140), width=2)
    return img


def draw_briefs_east(saturated: bool) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    fill = (130, 124, 118, 220) if saturated else (242, 238, 232, 200)
    d.pieslice([248, 318, 292, 388], 90, 270, fill=fill, outline=(95, 90, 84, 210), width=3)
    if saturated:
        d.ellipse([262, 342, 286, 368], fill=(78, 72, 82, 215))
    return img


def draw_briefs_north(saturated: bool) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    fill = (128, 122, 116, 190) if saturated else (232, 228, 222, 160)
    d.ellipse([228, 332, 284, 356], fill=fill, outline=(90, 86, 80, 180), width=2)
    return img


def draw_nipple_ring_south() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (218, 294):
        d.ellipse([ox - 5, 262, ox + 5, 272], fill=(196, 158, 142, 200))
        d.ellipse([ox - 16, 254, ox + 16, 282], outline=(220, 226, 236, 245), width=5)
        d.arc([ox - 14, 252, ox + 14, 280], 35, 145, fill=(255, 255, 255, 90), width=3)
        d.ellipse([ox + 10, 256, ox + 14, 260], fill=(255, 255, 255, 200))
    return img


def draw_nipple_ring_east() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx = 276
    d.ellipse([cx - 4, 262, cx + 4, 272], fill=(196, 158, 142, 190))
    d.ellipse([cx - 18, 252, cx + 10, 284], outline=(215, 222, 232, 240), width=5)
    d.arc([cx - 14, 254, cx + 6, 282], 270, 60, fill=(255, 255, 255, 80), width=3)
    return img


def draw_nipple_ring_north() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (228, 284):
        d.ellipse([ox - 12, 248, ox + 12, 260], outline=(200, 208, 218, 200), width=4)
    return img


def gen_pads() -> None:
    for sat, tag in ((False, "Dry"), (True, "Wet")):
        save(draw_pad_south(sat), f"Things/Pawn/Humanlike/Apparel/NursingPad/NursingPad_{tag}_south.png")
        save(draw_pad_east(sat), f"Things/Pawn/Humanlike/Apparel/NursingPad/NursingPad_{tag}_east.png")
        save(draw_pad_north(sat), f"Things/Pawn/Humanlike/Apparel/NursingPad/NursingPad_{tag}_north.png")


def gen_briefs() -> None:
    for sat, tag in ((False, "Dry"), (True, "Wet")):
        save(draw_briefs_south(sat), f"Things/Pawn/Humanlike/Apparel/AbsorbentBriefs/AbsorbentBriefs_{tag}_south.png")
        save(draw_briefs_east(sat), f"Things/Pawn/Humanlike/Apparel/AbsorbentBriefs/AbsorbentBriefs_{tag}_east.png")
        save(draw_briefs_north(sat), f"Things/Pawn/Humanlike/Apparel/AbsorbentBriefs/AbsorbentBriefs_{tag}_north.png")


def gen_rings() -> None:
    save(draw_nipple_ring_south(), "Things/Pawn/Humanlike/Apparel/NippleRing/NippleRing_south.png")
    save(draw_nipple_ring_east(), "Things/Pawn/Humanlike/Apparel/NippleRing/NippleRing_east.png")
    save(draw_nipple_ring_north(), "Things/Pawn/Humanlike/Apparel/NippleRing/NippleRing_north.png")


def _nipple_dots(d: ImageDraw.Draw, ox: int, y: int) -> None:
    d.ellipse([ox - 5, y, ox + 5, y + 10], fill=(196, 158, 142, 200))


def draw_nipple_barbell_south() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (218, 294):
        _nipple_dots(d, ox, 262)
        d.line([ox - 22, 267, ox + 22, 267], fill=(228, 234, 244, 245), width=4)
        d.ellipse([ox - 24, 261, ox - 14, 273], fill=(210, 218, 228, 240))
        d.ellipse([ox + 14, 261, ox + 24, 273], fill=(210, 218, 228, 240))
    return img


def draw_nipple_barbell_east() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx = 276
    _nipple_dots(d, cx, 262)
    d.line([cx - 20, 267, cx + 8, 267], fill=(220, 228, 238, 235), width=4)
    d.ellipse([cx - 22, 261, cx - 12, 273], fill=(205, 212, 222, 230))
    d.ellipse([cx + 6, 261, cx + 12, 273], fill=(205, 212, 222, 230))
    return img


def draw_nipple_barbell_north() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (228, 284):
        d.line([ox - 10, 254, ox + 10, 254], fill=(200, 208, 218, 210), width=3)
    return img


def draw_nipple_clamp_south() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (218, 294):
        _nipple_dots(d, ox, 262)
        d.rectangle([ox - 12, 258, ox - 4, 274], fill=(72, 72, 78, 240))
        d.rectangle([ox + 4, 258, ox + 12, 274], fill=(72, 72, 78, 240))
        d.line([(ox - 8, 276), (ox + 8, 276)], fill=(120, 118, 112, 200), width=2)
    d.line([(226, 280), (286, 280)], fill=(150, 148, 142, 220), width=2)
    return img


def draw_nipple_clamp_east() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx = 276
    _nipple_dots(d, cx, 262)
    d.rectangle([cx - 14, 258, cx - 6, 274], fill=(70, 70, 76, 235))
    d.rectangle([cx + 2, 258, cx + 8, 274], fill=(70, 70, 76, 235))
    return img


def draw_nipple_clamp_north() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (228, 284):
        d.rectangle([ox - 8, 248, ox + 8, 256], fill=(88, 86, 82, 210))
    d.line([(232, 258), (280, 258)], fill=(130, 128, 122, 200), width=2)
    return img


def draw_nipple_pastie_south() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (218, 294):
        d.pieslice([ox - 22, 250, ox + 22, 286], 200, 340, fill=(220, 60, 88, 230))
        d.ellipse([ox - 22, 250, ox + 22, 286], outline=(140, 30, 50, 200), width=2)
    return img


def draw_nipple_pastie_east() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx = 276
    d.pieslice([cx - 20, 252, cx + 14, 284], 250, 20, fill=(218, 58, 86, 225))
    return img


def draw_nipple_pastie_north() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (228, 284):
        d.ellipse([ox - 14, 246, ox + 14, 258], fill=(200, 52, 78, 200))
    return img


def draw_nipple_vibrator_south() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (218, 294):
        _nipple_dots(d, ox, 262)
        d.rounded_rectangle([ox - 18, 254, ox + 18, 278], radius=8, fill=(58, 168, 198, 235), outline=(30, 90, 110, 240), width=2)
        d.ellipse([ox - 4, 266, ox + 4, 274], fill=(240, 250, 255, 180))
    return img


def draw_nipple_vibrator_east() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx = 276
    _nipple_dots(d, cx, 262)
    d.rounded_rectangle([cx - 16, 254, cx + 10, 278], radius=7, fill=(56, 164, 194, 230), outline=(28, 88, 108, 230), width=2)
    return img


def draw_nipple_vibrator_north() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (228, 284):
        d.rounded_rectangle([ox - 12, 246, ox + 12, 258], radius=5, fill=(52, 150, 178, 210))
    return img


def draw_item_icon(kind: str) -> Image.Image:
    img = Image.new("RGBA", (128, 128), (40, 42, 48, 255))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([18, 18, 110, 110], radius=12, fill=(58, 60, 68, 255), outline=(90, 92, 100, 255), width=2)
    cx, cy = 64, 64
    if kind == "barbell":
        d.line([32, cy, 96, cy], fill=(220, 228, 238, 255), width=6)
        d.ellipse([28, cy - 8, 44, cy + 8], fill=(200, 208, 218, 255))
        d.ellipse([84, cy - 8, 100, cy + 8], fill=(200, 208, 218, 255))
    elif kind == "clamp":
        d.rectangle([36, cy - 12, 48, cy + 12], fill=(80, 80, 88, 255))
        d.rectangle([80, cy - 12, 92, cy + 12], fill=(80, 80, 88, 255))
        d.line([42, cy + 14, 86, cy + 14], fill=(160, 158, 150, 255), width=3)
    elif kind == "pastie":
        d.pieslice([cx - 28, cy - 22, cx + 28, cy + 22], 30, 210, fill=(220, 62, 90, 255))
    elif kind == "ring":
        for ox in (44, 84):
            d.ellipse([ox - 10, cy - 10, ox + 10, cy + 10], outline=(220, 228, 238, 255), width=4)
    else:  # vibrator
        d.rounded_rectangle([cx - 30, cy - 16, cx + 30, cy + 16], radius=10, fill=(56, 168, 198, 255))
        d.ellipse([cx - 6, cy - 6, cx + 6, cy + 6], fill=(240, 250, 255, 220))
    return img


def _scale_overlay(base: Image.Image, scale: float, y_shift: int = 0, x_shift: int = 0) -> Image.Image:
    if scale == 1.0 and y_shift == 0 and x_shift == 0:
        return base
    w, h = base.size
    nw, nh = int(w * scale), int(h * scale)
    resized = base.resize((nw, nh), Image.Resampling.LANCZOS)
    out = blank()
    ox = (w - nw) // 2 + x_shift
    oy = (h - nh) // 2 + y_shift
    out.alpha_composite(resized, (ox, oy))
    return out


# Chest jewellery placement vs Female default.
BODY_OVERLAY = {
    "Female": (1.0, 0, 0),
    "Thin": (0.98, 2, 0),
    "Male": (0.96, 4, 0),
    "Fat": (1.06, -4, 0),
    "Hulk": (1.12, -6, 0),
}


def gen_jewelry() -> None:
    rings = [
        ("NippleRing", draw_nipple_ring_south, draw_nipple_ring_east, draw_nipple_ring_north),
        ("NippleBarbell", draw_nipple_barbell_south, draw_nipple_barbell_east, draw_nipple_barbell_north),
        ("NippleClamp", draw_nipple_clamp_south, draw_nipple_clamp_east, draw_nipple_clamp_north),
        ("NipplePastie", draw_nipple_pastie_south, draw_nipple_pastie_east, draw_nipple_pastie_north),
        ("NippleVibrator", draw_nipple_vibrator_south, draw_nipple_vibrator_east, draw_nipple_vibrator_north),
    ]
    for name, draw_s, draw_e, draw_n in rings:
        south, east, north = draw_s(), draw_e(), draw_n()
        base = f"Things/Pawn/Humanlike/Apparel/{name}/{name}"
        save(south, f"{base}_south.png")
        save(east, f"{base}_east.png")
        save(north, f"{base}_north.png")
        for body, (sc, ysh, xsh) in BODY_OVERLAY.items():
            if body == "Female":
                continue
            prefix = f"{base}_{body}"
            save(_scale_overlay(south, sc, ysh, xsh), f"{prefix}_south.png")
            save(_scale_overlay(east, sc, ysh, xsh), f"{prefix}_east.png")
            save(_scale_overlay(north, sc, ysh, xsh), f"{prefix}_north.png")
    for kind, fname in (
        ("ring", "BodyFluid_NippleRing"),
        ("barbell", "BodyFluid_NippleBarbell"),
        ("clamp", "BodyFluid_NippleClamp"),
        ("pastie", "BodyFluid_NipplePastie"),
        ("vibrator", "BodyFluid_NippleVibrator"),
    ):
        save(draw_item_icon(kind), f"Things/Item/Apparel/{fname}.png")


def main() -> None:
    gen_pads()
    gen_briefs()
    gen_rings()
    gen_jewelry()
    print("wrote textures under", ROOT)


if __name__ == "__main__":
    main()