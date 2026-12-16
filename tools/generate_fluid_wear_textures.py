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


def main() -> None:
    gen_pads()
    gen_briefs()
    gen_rings()
    print("wrote textures under", ROOT)


if __name__ == "__main__":
    main()