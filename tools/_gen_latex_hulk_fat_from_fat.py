"""Synthesize Hulk (from Fat) and Fat underwear (from Female) worn latex when pants templates lack those bodies."""
from __future__ import annotations

from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
LATEX = ROOT / "Textures" / "Things" / "Pawn" / "Humanlike" / "Apparel" / "Latex"
DIRS = ("south", "north", "east")


def blank() -> Image.Image:
    return Image.new("RGBA", (512, 512), (0, 0, 0, 0))


def scale_center(im: Image.Image, scale: float, y_shift: int = 0) -> Image.Image:
    w, h = im.size
    nw, nh = max(1, int(w * scale)), max(1, int(h * scale))
    resized = im.resize((nw, nh), Image.Resampling.LANCZOS)
    out = blank()
    ox = (w - nw) // 2
    oy = (h - nh) // 2 + y_shift
    out.alpha_composite(resized, (ox, oy))
    return out


def hulk_from_fat(folder: Path, prefix: str) -> int:
    n = 0
    for d in DIRS:
        src = folder / f"{prefix}_Fat_{d}.png"
        dst = folder / f"{prefix}_Hulk_{d}.png"
        if not src.is_file() or dst.is_file():
            continue
        scale_center(Image.open(src).convert("RGBA"), 1.12 / 1.06, y_shift=-2).save(dst, optimize=True)
        n += 1
    return n


def fat_from_female(folder: Path, prefix: str) -> int:
    n = 0
    for d in DIRS:
        src = folder / f"{prefix}_Female_{d}.png"
        dst = folder / f"{prefix}_Fat_{d}.png"
        if not src.is_file() or dst.is_file():
            continue
        scale_center(Image.open(src).convert("RGBA"), 1.06, y_shift=-1).save(dst, optimize=True)
        n += 1
    return n


PIECES = (
    "LatexShortsFull",
    "LatexShortsOpenCrotch",
    "LatexSkirtFull",
    "LatexSkirtOpenCrotch",
    "LatexUnderwearFull",
    "LatexUnderwearOpenCrotch",
)

if __name__ == "__main__":
    total = 0
    for name in PIECES:
        folder = LATEX / name
        total += fat_from_female(folder, name)
        total += hulk_from_fat(folder, name)
        print(name, "done")
    print("wrote", total, "files")