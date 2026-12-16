"""One-off generator: MilkCum latex worn overlays (512px, adult realistic glossy latex)."""
from __future__ import annotations

import os
from dataclasses import dataclass
from enum import Flag, auto
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
OUT_ROOT = ROOT / "Textures" / "Things" / "Pawn" / "Humanlike" / "Apparel" / "Latex"
ICON_OUT = ROOT / "Textures" / "Things" / "Item" / "Apparel" / "Latex"
TEMPLATE_ROOT = Path(
    r"C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods\sized-apparel-zero\Textures\Things\Pawn\Humanlike\Apparel"
)

BODY_TYPES = ("Female", "Male", "Thin", "Hulk", "Fat")
DIRS = ("south", "north", "east")
FEM_SIZES = tuple(range(7))


class Cut(Flag):
    NONE = 0
    CHEST = auto()
    CROTCH = auto()
    NIPPLES = auto()
    CHEST_PORT = auto()
    CROTCH_PORT = auto()


@dataclass(frozen=True)
class Piece:
    graphic: str
    template: str  # folder under TEMPLATE_ROOT
    template_file: str  # e.g. ShirtBasic
    cuts: Cut


PIECES: list[Piece] = [
    Piece("LatexTopLongFull", "Jacket", "Jacket", Cut.NONE),
    Piece("LatexTopLongOpenChest", "Jacket", "Jacket", Cut.CHEST),
    Piece("LatexTopLongOpenChestPort", "Jacket", "Jacket", Cut.CHEST_PORT),
    Piece("LatexTopShortFull", "ShirtBasic", "ShirtBasic", Cut.NONE),
    Piece("LatexTopShortOpenChest", "ShirtBasic", "ShirtBasic", Cut.CHEST),
    Piece("LatexTopShortOpenChestPort", "ShirtBasic", "ShirtBasic", Cut.CHEST_PORT),
    Piece("LatexCatsuitFull", "Jacket", "Jacket", Cut.NONE),
    Piece("LatexCatsuitOpenChest", "Jacket", "Jacket", Cut.CHEST),
    Piece("LatexCatsuitOpenCrotch", "Jacket", "Jacket", Cut.CROTCH),
    Piece("LatexCatsuitOpenBoth", "Jacket", "Jacket", Cut.CHEST | Cut.CROTCH),
    Piece("LatexCatsuitZipPorts", "Jacket", "Jacket", Cut.CHEST_PORT | Cut.CROTCH_PORT),
    Piece("LatexTightsFull", "Pants", "Pants", Cut.NONE),
    Piece("LatexTightsOpenCrotch", "Pants", "Pants", Cut.CROTCH | Cut.CROTCH_PORT),
    Piece("LatexShortsFull", "Pants", "Pants", Cut.NONE),
    Piece("LatexShortsOpenCrotch", "Pants", "Pants", Cut.CROTCH | Cut.CROTCH_PORT),
    Piece("LatexSkirtFull", "Pants", "Pants", Cut.NONE),
    Piece("LatexSkirtOpenCrotch", "Pants", "Pants", Cut.CROTCH),
    Piece("LatexBraFull", "ShirtBasic", "ShirtBasic", Cut.NONE),
    Piece("LatexBraOpen", "ShirtBasic", "ShirtBasic", Cut.CHEST | Cut.NIPPLES),
    Piece("LatexUnderwearFull", "Pants", "Pants", Cut.NONE),
    Piece("LatexUnderwearOpenCrotch", "Pants", "Pants", Cut.CROTCH | Cut.CROTCH_PORT),
    Piece("LatexGloves", "ShirtBasic", "ShirtBasic", Cut.NONE),
    Piece("LatexGlovesElbow", "Jacket", "Jacket", Cut.NONE),
    Piece("LatexStockings", "Pants", "Pants", Cut.NONE),
    Piece("LatexHoodFull", "ShirtBasic", "ShirtBasic", Cut.NONE),
    Piece("LatexCollar", "ShirtBasic", "ShirtBasic", Cut.NONE),
    Piece("LatexCorset", "ShirtBasic", "ShirtBasic", Cut.NONE),
]
# Catsuit full = torso+legs: combine jacket+pants masks in generator


def template_path(piece: Piece, body: str, size: int | None, direction: str) -> Path | None:
    base = TEMPLATE_ROOT / piece.template
    stem = piece.template_file
    if body == "Female" and size is not None:
        cand = [
            base / f"{stem}_Female_Human_{size}_{direction}.png",
            base / f"{stem}_Female_{size}_{direction}.png",
        ]
    elif body == "Female":
        cand = [base / f"{stem}_Female_Human_0_{direction}.png"]
    else:
        cand = [base / f"{stem}_{body}_{direction}.png"]
    for p in cand:
        if p.is_file():
            return p
    mod_root = TEMPLATE_ROOT.parents[4]
    alt = mod_root / "Mods/Visible Pants/Textures/Core/Things/Pawn/Humanlike/Apparel/Pants"
    if piece.template == "Pants":
        p = alt / f"Pants_{body}_{direction}.png"
        if p.is_file():
            return p
    return None


def load_mask(path: Path, size: tuple[int, int] = (512, 512)) -> np.ndarray:
    im = Image.open(path).convert("RGBA")
    if im.size != size:
        im = im.resize(size, Image.Resampling.LANCZOS)
    a = np.array(im, dtype=np.uint8)[:, :, 3]
    return a > 12


def combine_masks(*masks: np.ndarray) -> np.ndarray:
    out = np.zeros_like(masks[0], dtype=bool)
    for m in masks:
        out |= m
    return out


def latex_rgb(y: int, x: int, h: int, w: int) -> tuple[int, int, int]:
    base = np.array([28, 28, 34], dtype=np.float32)
    # glossy streak (upper-left light)
    gx = 1.0 - (x / max(w - 1, 1))
    gy = 1.0 - (y / max(h - 1, 1))
    spec = (gx * 0.55 + gy * 0.45)
    highlight = base + np.array([55, 55, 62], dtype=np.float32) * (spec**2.2)
    rim = base + np.array([18, 18, 22], dtype=np.float32) * (1.0 - spec)
    col = highlight * 0.65 + rim * 0.35
    return tuple(int(c) for c in np.clip(col, 0, 255))


def render_latex(mask: np.ndarray, direction: str, cuts: Cut) -> Image.Image:
    h, w = mask.shape
    yy, xx = np.mgrid[0:h, 0:w]
    gx = 1.0 - (xx / max(w - 1, 1))
    gy = 1.0 - (yy / max(h - 1, 1))
    spec = gx * 0.55 + gy * 0.45
    base = np.array([28, 28, 34], dtype=np.float32)
    spec_p = spec[..., None] ** 2.2
    inv_p = (1.0 - spec)[..., None]
    highlight = base + np.array([55, 55, 62], dtype=np.float32) * spec_p
    rim = base + np.array([18, 18, 22], dtype=np.float32) * inv_p
    col = np.clip(highlight * 0.65 + rim * 0.35, 0, 255).astype(np.uint8)
    rgba = np.zeros((h, w, 4), dtype=np.uint8)
    rgba[..., :3] = col
    rgba[..., 3] = np.where(mask, 255, 0).astype(np.uint8)
    img = Image.fromarray(rgba, "RGBA")
    draw = ImageDraw.Draw(img)

    if direction == "south":
        zx = w // 2
        draw.line([(zx, int(h * 0.18)), (zx, int(h * 0.82))], fill=(12, 12, 16, 220), width=2)
        for ty in range(int(h * 0.2), int(h * 0.8), 14):
            draw.rectangle([zx - 3, ty, zx + 3, ty + 4], fill=(70, 70, 78, 230))

    # region cutouts (adult placement on 512 south-facing doll)
    if Cut.CHEST in cuts and direction in ("south", "north"):
        cx1, cy = int(w * 0.39), int(h * 0.38)
        cx2 = int(w * 0.61)
        rad = int(w * 0.075)
        for cx in (cx1, cx2):
            draw.ellipse([cx - rad, cy - rad, cx + rad, cy + rad], fill=(0, 0, 0, 0))

    if Cut.NIPPLES in cuts and direction == "south":
        cx1, cy = int(w * 0.39), int(h * 0.40)
        cx2 = int(w * 0.61)
        rad = int(w * 0.028)
        for cx in (cx1, cx2):
            draw.ellipse([cx - rad, cy - rad, cx + rad, cy + rad], fill=(0, 0, 0, 0))

    if Cut.CROTCH in cuts and direction == "south":
        cx, cy = w // 2, int(h * 0.56)
        radx, rady = int(w * 0.06), int(h * 0.05)
        draw.ellipse([cx - radx, cy - rady, cx + radx, cy + rady], fill=(0, 0, 0, 0))

    if Cut.CHEST_PORT in cuts and direction == "south":
        for cx in (int(w * 0.39), int(w * 0.61)):
            cy = int(h * 0.38)
            draw.ellipse([cx - 10, cy - 10, cx + 10, cy + 10], outline=(140, 140, 150, 255), width=3)
            draw.ellipse([cx - 4, cy - 4, cx + 4, cy + 4], fill=(35, 35, 42, 255))

    if Cut.CROTCH_PORT in cuts and direction == "south":
        cx, cy = w // 2, int(h * 0.56)
        draw.ellipse([cx - 12, cy - 12, cx + 12, cy + 12], outline=(140, 140, 150, 255), width=3)
        draw.ellipse([cx - 5, cy - 5, cx + 5, cy + 5], fill=(35, 35, 42, 255))

    return img


def _tpl(body: str, size: int | None, direction: str, folder: str, stem: str) -> Path | None:
    return template_path(Piece("", folder, stem, Cut.NONE), body, size, direction)


def mask_for_piece(piece: Piece, body: str, size: int | None, direction: str) -> np.ndarray | None:
    if piece.graphic.startswith("LatexCatsuit"):
        ja = _tpl(body, size, direction, "Jacket", "Jacket")
        pa = _tpl(body, size, direction, "Pants", "Pants")
        if not ja or not pa:
            return None
        return combine_masks(load_mask(ja), load_mask(pa))
    p = template_path(piece, body, size, direction)
    if not p:
        return None
    mask = load_mask(p)
    if piece.graphic == "LatexGloves":
        h, w = mask.shape
        kept = np.zeros_like(mask)
        # wrist bands (south/east arm sides)
        kept[int(h * 0.38) : int(h * 0.52), int(w * 0.08) : int(w * 0.22)] = mask[
            int(h * 0.38) : int(h * 0.52), int(w * 0.08) : int(w * 0.22)
        ]
        kept[int(h * 0.38) : int(h * 0.52), int(w * 0.78) : int(w * 0.92)] = mask[
            int(h * 0.38) : int(h * 0.52), int(w * 0.78) : int(w * 0.92)
        ]
        if direction == "east":
            kept[int(h * 0.34) : int(h * 0.78), int(w * 0.55) : int(w * 0.88)] = mask[
                int(h * 0.34) : int(h * 0.78), int(w * 0.55) : int(w * 0.88)
            ]
        mask = kept
    elif piece.graphic == "LatexGlovesElbow":
        h, w = mask.shape
        kept = np.zeros_like(mask)
        kept[int(h * 0.30) : int(h * 0.56), int(w * 0.05) : int(w * 0.24)] = mask[
            int(h * 0.30) : int(h * 0.56), int(w * 0.05) : int(w * 0.24)
        ]
        kept[int(h * 0.30) : int(h * 0.56), int(w * 0.76) : int(w * 0.95)] = mask[
            int(h * 0.30) : int(h * 0.56), int(w * 0.76) : int(w * 0.95)
        ]
        if direction == "east":
            kept[int(h * 0.22) : int(h * 0.82), int(w * 0.50) : int(w * 0.90)] = mask[
                int(h * 0.22) : int(h * 0.82), int(w * 0.50) : int(w * 0.90)
            ]
        mask = kept
    elif piece.graphic == "LatexStockings":
        h, w = mask.shape
        mask[: int(h * 0.42), :] = False
    elif piece.graphic == "LatexHoodFull":
        h, w = mask.shape
        cropped = np.zeros_like(mask)
        cropped[: int(h * 0.42), :] = mask[: int(h * 0.42), :]
        mask = cropped
    elif piece.graphic == "LatexCollar":
        h, w = mask.shape
        kept = np.zeros_like(mask)
        band = mask[int(h * 0.18) : int(h * 0.34), :]
        if band.any():
            kept[int(h * 0.18) : int(h * 0.34), :] = band
        else:
            # north/east fallback band
            cy0, cy1 = int(h * 0.20), int(h * 0.28)
            kept[cy0:cy1, int(w * 0.32) : int(w * 0.68)] = True
        mask = kept
    elif piece.graphic == "LatexCorset":
        h, w = mask.shape
        cropped = np.zeros_like(mask)
        cropped[int(h * 0.28) : int(h * 0.55), :] = mask[int(h * 0.28) : int(h * 0.55), :]
        mask = cropped
    elif piece.graphic in ("LatexBraFull", "LatexBraOpen"):
        h, w = mask.shape
        cropped = np.zeros_like(mask)
        cropped[int(h * 0.30) : int(h * 0.48), :] = mask[int(h * 0.30) : int(h * 0.48), :]
        mask = cropped
    elif piece.graphic == "LatexSkirtFull" or piece.graphic == "LatexSkirtOpenCrotch":
        h, w = mask.shape
        cropped = np.zeros_like(mask)
        cropped[int(h * 0.56) : int(h * 0.74), :] = mask[int(h * 0.56) : int(h * 0.74), :]
        mask = cropped
    elif piece.graphic == "LatexShortsFull" or piece.graphic == "LatexShortsOpenCrotch":
        h, w = mask.shape
        cropped = np.zeros_like(mask)
        cropped[int(h * 0.58) : int(h * 0.72), :] = mask[int(h * 0.58) : int(h * 0.72), :]
        mask = cropped
    elif piece.graphic.startswith("LatexUnderwear"):
        h, w = mask.shape
        cropped = np.zeros_like(mask)
        cropped[int(h * 0.58) : int(h * 0.70), :] = mask[int(h * 0.58) : int(h * 0.70), :]
        mask = cropped
    return mask


def female_sizes_for(piece: Piece) -> tuple[int | None, ...]:
    if piece.graphic.startswith("LatexBra"):
        return FEM_SIZES
    return (None,)


def write_piece(piece: Piece) -> int:
    out_dir = OUT_ROOT / piece.graphic
    out_dir.mkdir(parents=True, exist_ok=True)
    written = 0
    for body in BODY_TYPES:
        sizes = FEM_SIZES if body == "Female" and piece.graphic.startswith("LatexBra") else (None,)
        for size in sizes:
            for direction in DIRS:
                mask = mask_for_piece(piece, body, size, direction)
                if mask is None or not mask.any():
                    continue
                img = render_latex(mask, direction, piece.cuts)
                if body == "Female" and size is not None:
                    name = f"{piece.graphic}_Female_{size}_{direction}.png"
                else:
                    name = f"{piece.graphic}_{body}_{direction}.png"
                img.save(out_dir / name, optimize=True)
                written += 1
    return written


def write_icon() -> None:
    ICON_OUT.mkdir(parents=True, exist_ok=True)
    im = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse([24, 20, 104, 108], fill=(30, 30, 36, 255), outline=(90, 90, 100, 255), width=3)
    d.polygon([(64, 28), (48, 56), (80, 56)], fill=(65, 65, 75, 255))
    im.save(ICON_OUT / "LatexApparel.png")


def main() -> None:
    total = 0
    for piece in PIECES:
        n = write_piece(piece)
        print(f"{piece.graphic}: {n} files")
        total += n
    write_icon()
    print(f"TOTAL worn: {total}")


if __name__ == "__main__":
    main()