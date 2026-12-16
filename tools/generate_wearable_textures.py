"""Generate RimWorld worn/machine overlay textures for MilkCum (512 canvas, RGBA)."""
from __future__ import annotations

import math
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


def draw_pump_south(level: int) -> Image.Image:
    """Front view: cups + twin bottles; level 0=empty bottles, 6=full."""
    img = blank()
    d = ImageDraw.Draw(img)
    cx, cy = 256, 262
    # shoulder strap
    d.line([(cx, cy - 55), (cx, cy - 18)], fill=(90, 95, 105, 200), width=6)
    for side in (-1, 1):
        ox = cx + side * 52
        d.ellipse([ox - 28, cy - 38, ox + 28, cy + 8], outline=(120, 125, 135, 220), width=4)
        d.ellipse([ox - 22, cy - 32, ox + 22, cy + 2], fill=(70, 75, 85, 180))
        # collection bottle below cup
        bx0, bx1 = ox - 14, ox + 14
        by0, by1 = cy + 12, cy + 52
        d.rounded_rectangle([bx0, by0, bx1, by1], radius=6, outline=(140, 145, 155, 230), width=3)
        fill_h = int((by1 - by0 - 6) * (level / 6.0))
        if fill_h > 0:
            d.rectangle([bx0 + 3, by1 - 3 - fill_h, bx1 - 3, by1 - 3], fill=(230, 235, 245, 210))
        if level >= 1:
            d.rectangle([bx0 + 5, by0 + 8, bx1 - 5, by0 + 14], fill=(180, 50, 50, 200))
    if level == 0:
        d.ellipse([cx - 6, cy - 8, cx + 6, cy + 4], fill=(60, 160, 90, 180))
    return img


def draw_pump_east(level: int) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx, cy = 248, 268
    d.rounded_rectangle([cx - 18, cy - 40, cx + 22, cy + 50], radius=8, outline=(120, 125, 135, 220), width=4)
    d.ellipse([cx - 8, cy - 32, cx + 32, cy + 2], fill=(70, 75, 85, 190))
    by0, by1 = cy + 8, cy + 48
    d.rounded_rectangle([cx - 12, by0, cx + 12, by1], radius=5, outline=(140, 145, 155, 230), width=3)
    fill_h = int((by1 - by0 - 4) * (level / 6.0))
    if fill_h > 0:
        d.rectangle([cx - 9, by1 - 2 - fill_h, cx + 9, by1 - 2], fill=(230, 235, 245, 210))
    return img


def draw_pump_north() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx, cy = 256, 250
    d.line([(cx, cy - 40), (cx, cy)], fill=(90, 95, 105, 180), width=8)
    for side in (-1, 1):
        ox = cx + side * 46
        d.arc([ox - 24, cy - 20, ox + 24, cy + 20], 200, 340, fill=(110, 115, 125, 200), width=4)
    return img


def gen_pump() -> None:
    bodies = ["Female", "Thin", "Male", "Fat", "Hulk"]
    for body in bodies:
        for level in range(7):
            base = f"Things/Pawn/Humanlike/Apparel/PortableBreastPump/PortableBreastPump_{body}_{level}"
            save(draw_pump_south(level), f"{base}_south.png")
            save(draw_pump_east(level), f"{base}_east.png")
            save(draw_pump_north(), f"{base}_north.png")
        base = f"Things/Pawn/Humanlike/Apparel/PortableBreastPump/PortableBreastPump_{body}"
        save(draw_pump_south(3), f"{base}_south.png")
        save(draw_pump_east(3), f"{base}_east.png")
        save(draw_pump_north(), f"{base}_north.png")


def draw_plug_south() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx, cy = 256, 318
    d.pieslice([cx - 22, cy - 18, cx + 22, cy + 26], 200, 340, fill=(195, 198, 205, 230))
    d.ellipse([cx - 30, cy + 8, cx + 30, cy + 22], fill=(170, 174, 182, 240))
    d.rectangle([cx - 4, cy - 28, cx + 4, cy - 14], fill=(185, 188, 195, 220))
    return img


def draw_plug_east() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx, cy = 270, 310
    d.pieslice([cx - 16, cy - 28, cx + 16, cy + 10], 90, 270, fill=(195, 198, 205, 230))
    d.ellipse([cx - 26, cy - 6, cx - 6, cy + 14], fill=(170, 174, 182, 240))
    return img


def draw_plug_north() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    cx, cy = 256, 305
    d.ellipse([cx - 28, cy, cx + 28, cy + 16], fill=(160, 164, 172, 200))
    return img


def gen_vag_plug() -> None:
    for body in ["Female", "Thin", "Male", "Fat", "Hulk"]:
        base = f"Things/Pawn/Humanlike/Apparel/VagPlug/VagPlug_{body}"
        save(draw_plug_south(), f"{base}_south.png")
        save(draw_plug_east(), f"{base}_east.png")
        save(draw_plug_north(), f"{base}_north.png")
    base = "Things/Pawn/Humanlike/Apparel/VagPlug/VagPlug"
    save(draw_plug_south(), f"{base}_south.png")
    save(draw_plug_east(), f"{base}_east.png")
    save(draw_plug_north(), f"{base}_north.png")


def latex_sheen(draw: ImageDraw.ImageDraw, box, alpha=140):
    x0, y0, x1, y1 = box
    for i in range(4):
        t = i / 4
        c = int(50 + 30 * t)
        draw.line([(x0 + 8, y0 + 8 + i * 12), (x1 - 12, y0 + 20 + i * 12)], fill=(c, c, c + 8, alpha - i * 15), width=3)


def draw_latex_torso(variant: str) -> Image.Image:
    """variant: full, open_chest, open_crotch, open_both, ports"""
    img = blank()
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([188, 170, 324, 390], radius=18, fill=(28, 28, 32, 210), outline=(55, 55, 62, 230), width=4)
    latex_sheen(d, (188, 170, 324, 390))
    if variant in ("open_chest", "open_both", "ports"):
        d.rectangle([218, 200, 294, 268], fill=(0, 0, 0, 0))
        d.arc([210, 192, 302, 278], 0, 360, fill=(55, 55, 62, 200), width=3)
    if "ports" in variant:
        for ox in (232, 272):
            d.ellipse([ox - 8, 228, ox + 8, 244], outline=(140, 140, 150, 220), width=3)
    return img


def draw_latex_legs(open_crotch: bool) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for side in (-1, 1):
        ox = 256 + side * 34
        d.rounded_rectangle([ox - 22, 260, ox + 22, 430], radius=12, fill=(28, 28, 32, 210), outline=(55, 55, 62, 220), width=3)
    if open_crotch:
        d.rectangle([236, 330, 276, 375], fill=(0, 0, 0, 0))
    return img


def draw_latex_arms(elbow: bool) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for side in (-1, 1):
        ox = 256 + side * 78
        y1 = 360 if elbow else 300
        d.rounded_rectangle([ox - 14, 175, ox + 14, y1], radius=8, fill=(28, 28, 32, 200), outline=(55, 55, 62, 220), width=3)
    return img


def save_latex_triplet(name: str, south: Image.Image, east: Image.Image | None = None):
    east = east or south
    north = south
    for suffix, im in (("_south", south), ("_east", east), ("_north", north)):
        save(im, f"Things/Pawn/Humanlike/Apparel/MilkCumLatex/{name}{suffix}.png")


def gen_latex() -> None:
    mapping = {
        "LatexTopFull": draw_latex_torso("full"),
        "LatexTopOpenChest": draw_latex_torso("open_chest"),
        "LatexTopPorts": draw_latex_torso("ports"),
        "LatexCatsuitFull": draw_latex_torso("full"),
        "LatexCatsuitOpenChest": draw_latex_torso("open_chest"),
        "LatexCatsuitOpenCrotch": draw_latex_torso("open_crotch"),
        "LatexCatsuitOpenBoth": draw_latex_torso("open_both"),
        "LatexCatsuitZipPorts": draw_latex_torso("ports"),
        "LatexTightsFull": draw_latex_legs(False),
        "LatexTightsOpen": draw_latex_legs(True),
        "LatexShortsFull": draw_latex_legs(False),
        "LatexShortsOpen": draw_latex_legs(True),
        "LatexSkirtFull": draw_latex_legs(False),
        "LatexSkirtOpen": draw_latex_legs(True),
        "LatexBraFull": draw_latex_torso("full"),
        "LatexBraOpen": draw_latex_torso("open_chest"),
        "LatexBriefsFull": draw_latex_legs(False),
        "LatexBriefsOpen": draw_latex_legs(True),
        "LatexGloves": draw_latex_arms(False),
        "LatexGlovesElbow": draw_latex_arms(True),
        "LatexStockings": draw_latex_legs(False),
        "LatexHood": draw_latex_torso("full"),
        "LatexCollar": draw_latex_torso("full"),
        "LatexCorset": draw_latex_torso("full"),
    }
    for name, im in mapping.items():
        save_latex_triplet(name, im)


def draw_pad(saturated: bool) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (220, 292):
        fill = (130, 125, 118, 220) if saturated else (245, 243, 240, 200)
        outline = (90, 85, 78, 230) if saturated else (200, 195, 188, 220)
        d.rounded_rectangle([ox - 36, 230, ox + 36, 290], radius=14, fill=fill, outline=outline, width=3)
        if saturated:
            d.ellipse([ox - 20, 248, ox + 20, 278], fill=(95, 90, 100, 180))
    return img


def draw_briefs(saturated: bool) -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    fill = (130, 125, 118, 220) if saturated else (245, 243, 240, 200)
    d.pieslice([206, 300, 306, 390], 200, 340, fill=fill, outline=(100, 95, 88, 220), width=3)
    if saturated:
        d.pieslice([226, 320, 286, 370], 200, 340, fill=(95, 90, 100, 190))
    return img


def gen_pads() -> None:
    for sat, tag in ((False, "Dry"), (True, "Wet")):
        im = draw_pad(sat)
        for suffix in ("_south", "_east", "_north"):
            save(im, f"Things/Pawn/Humanlike/Apparel/NursingPad/NursingPad_{tag}{suffix}.png")
    for sat, tag in ((False, "Dry"), (True, "Wet")):
        im = draw_briefs(sat)
        for suffix in ("_south", "_east", "_north"):
            save(im, f"Things/Pawn/Humanlike/Apparel/AbsorbentBriefs/AbsorbentBriefs_{tag}{suffix}.png")


def draw_nipple_ring() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (220, 292):
        d.ellipse([ox - 14, 252, ox + 14, 280], outline=(210, 215, 225, 240), width=5)
        d.ellipse([ox - 4, 262, ox + 4, 270], fill=(180, 185, 195, 220))
    return img


def gen_rings() -> None:
    im = draw_nipple_ring()
    for suffix in ("_south", "_east", "_north"):
        save(im, f"Things/Pawn/Humanlike/Apparel/NippleRing/NippleRing{suffix}.png")


def draw_wet_stain() -> Image.Image:
    img = blank()
    d = ImageDraw.Draw(img)
    for ox in (220, 292):
        d.ellipse([ox - 38, 238, ox + 38, 302], fill=(55, 58, 72, 165))
    stain = img.filter(ImageFilter.GaussianBlur(radius=3))
    return stain


def gen_wet() -> None:
    im = draw_wet_stain()
    for suffix in ("_south", "_east", "_north"):
        save(im, f"Things/Pawn/Humanlike/Apparel/WetStain/WetStain{suffix}.png")


def gen_machine() -> None:
    hose = blank()
    d = ImageDraw.Draw(hose)
    d.rounded_rectangle([40, 220, 472, 292], radius=40, fill=(200, 205, 215, 230), outline=(120, 125, 135, 240), width=6)
    save(hose, "Things/Misc/MilkCumVisual/HoseSegment.png")

    piston = blank()
    d = ImageDraw.Draw(piston)
    d.rounded_rectangle([180, 200, 332, 312], radius=16, fill=(190, 80, 80, 240), outline=(120, 40, 40, 255), width=5)
    save(piston, "Things/Misc/MilkCumVisual/PistonRod.png")

    tank = blank()
    d = ImageDraw.Draw(tank)
    d.rounded_rectangle([200, 120, 312, 400], radius=10, outline=(140, 145, 155, 250), width=5)
    d.rectangle([210, 220, 302, 390], fill=(80, 160, 220, 200))
    save(tank, "Things/Misc/MilkCumVisual/TankGauge.png")

    tank_empty = blank()
    d = ImageDraw.Draw(tank_empty)
    d.rounded_rectangle([200, 120, 312, 400], radius=10, outline=(140, 145, 155, 250), width=5)
    save(tank_empty, "Things/Misc/MilkCumVisual/TankGaugeEmpty.png")


def main() -> None:
    gen_pump()
    gen_vag_plug()
    gen_latex()
    gen_pads()
    gen_rings()
    gen_wet()
    gen_machine()
    print("done", ROOT)


if __name__ == "__main__":
    main()