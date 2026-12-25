# -*- coding: utf-8 -*-
"""Extract RimWorld 1.7 vanilla Naked_* body PNGs from the local Assets.zip."""
from __future__ import annotations

import struct
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CACHE = ROOT / "tools" / "_cache" / "vanilla_bodies"
ASSETS = ROOT.parent.parent / "Assets.zip"
BODIES = ["Female", "Thin", "Fat", "Male", "Hulk"]
DIRS = ["south", "east", "north"]

splitOrder = [9, 6, 10, 5, 1, 3, 4, 0, 2, 7, 8]
splitEndpointSize = [8, 8, 8, 8, 8, 9, 9, 8, 8, 6, 7]
splitIndexSize = [8, 8, 8, 8, 8, 8, 8, 8, 8, 8, 4]


def split_colours(record):
    g0, g1 = record[2], (record[2] + record[3]) & 127
    return [
        (g0 + record[0]) & 127,
        (g1 + record[1]) & 127,
        g0,
        g1,
        (g0 + record[4]) & 127,
        (g1 + record[5]) & 127,
    ]


class Pack:
    def __init__(self):
        self.low = 0
        self.high = 0
        self.used = 0

    def put(self, value, width):
        value &= (1 << width) - 1
        if self.used < 64:
            self.low |= (value << self.used) & ((1 << 64) - 1)
            if self.used + width > 64:
                self.high |= value >> (64 - self.used)
        else:
            self.high |= (value << (self.used - 64)) & ((1 << 64) - 1)
        self.low &= (1 << 64) - 1
        self.high &= (1 << 64) - 1
        self.used += width


def restore(command, endpoints, indices):
    if command not in (5, 6, 9, 10):
        return bytes(endpoints[:8] + indices[:8])
    packed = Pack()
    colourRecord = endpoints[1:] if command == 5 else endpoints
    colours = split_colours(colourRecord)
    packed.put(1 << 6, 7) if command in (6, 9) else packed.put(1 << 5, 6)
    packed.put(endpoints[0] if command == 5 else 0, 2)
    for value in colours:
        packed.put(value, 7)
    if command == 6:
        packed.put(endpoints[6], 7)
        packed.put(endpoints[7], 7)
        packed.put(endpoints[8], 1)
        packed.put(int.from_bytes(indices[:8], "little"), 64)
    elif command == 9:
        packed.put(127, 7)
        packed.put(127, 7)
        packed.put(1, 1)
        packed.put(int.from_bytes(indices[:8], "little"), 64)
    else:
        packed.put(255 if command == 10 else endpoints[7], 8)
        packed.put(endpoints[-1], 8)
        for stream in range(2):
            padded = 0
            if stream == 0 or command == 5:
                padded = int.from_bytes(indices[stream * 4 : stream * 4 + 4], "little")
            packed.put((padded & 1) | ((padded >> 1) & 0x7FFFFFFE), 31)
    return packed.low.to_bytes(8, "little") + packed.high.to_bytes(8, "little")


def decode_split(data: bytes):
    import texture2ddecoder
    from PIL import Image

    w = struct.unpack_from("<I", data, 16)[0]
    h = struct.unpack_from("<I", data, 12)[0]
    mips = struct.unpack_from("<I", data, 28)[0]
    count = 0
    mip0 = None
    for level in range(mips):
        mw, mh = max(1, w >> level), max(1, h >> level)
        n = ((mw + 3) // 4) * ((mh + 3) // 4)
        if level == 0:
            mip0 = n
        count += n
    payload = data[148:]
    commands = payload[:count]
    counts = [0] * 11
    for c in commands:
        counts[c] += 1
    offset = count
    endpoints = [0] * 11
    indices = [0] * 11
    for command in splitOrder:
        endpoints[command] = offset
        offset += counts[command] * splitEndpointSize[command]
    for command in splitOrder:
        indices[command] = offset
        offset += counts[command] * splitIndexSize[command]
    blocks = bytearray()
    ep = endpoints[:]
    ix = indices[:]
    for i in range(mip0):
        command = commands[i]
        e0, i0 = ep[command], ix[command]
        blocks += restore(
            command,
            payload[e0 : e0 + splitEndpointSize[command]],
            payload[i0 : i0 + splitIndexSize[command]],
        )
        ep[command] += splitEndpointSize[command]
        ix[command] += splitIndexSize[command]
    decoded = texture2ddecoder.decode_bc7(bytes(blocks), w, h)
    return Image.frombytes("RGBA", (w, h), decoded, "raw", "BGRA")


def extract_zstd(raw: bytes, info: zipfile.ZipInfo) -> bytes:
    import zstandard

    off = info.header_offset
    _sig, _ver, _flag, _method, _mt, _md, _crc, _csize, _usize, nlen, xlen = struct.unpack_from(
        "<IHHHHHIIIHH", raw, off
    )
    start = off + 30 + nlen + xlen
    payload = raw[start : start + info.compress_size]
    return zstandard.ZstdDecompressor().decompress(payload, max_output_size=info.file_size)


OFFICIAL_ZIP = Path(r"C:\Users\21061\AppData\Local\Temp\rw_art_source_rimworld.zip")


def cache_ready() -> bool:
    return all((CACHE / f"Naked_{body}_{facing}.png").is_file() for body in BODIES for facing in DIRS)


def extract_official_zip(zip_path: Path) -> Path:
    CACHE.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(zip_path) as z:
        for body in BODIES:
            for facing in DIRS:
                name = f"Things/Pawn/Humanlike/Bodies/Naked_{body}_{facing}.png"
                (CACHE / f"Naked_{body}_{facing}.png").write_bytes(z.read(name))
    return CACHE


def ensure_vanilla_bodies() -> Path:
    if cache_ready():
        return CACHE
    if OFFICIAL_ZIP.is_file():
        return extract_official_zip(OFFICIAL_ZIP)
    if not ASSETS.is_file():
        raise SystemExit(f"vanilla Assets.zip missing: {ASSETS}")
    CACHE.mkdir(parents=True, exist_ok=True)
    z = zipfile.ZipFile(ASSETS)
    raw = ASSETS.read_bytes()
    for body in BODIES:
        for facing in DIRS:
            name = f"Resources/Textures/Things/Pawn/Humanlike/Bodies/Naked_{body}_{facing}.png.dds.split"
            im = decode_split(extract_zstd(raw, z.getinfo(name)))
            im.save(CACHE / f"Naked_{body}_{facing}.png")
    return CACHE


if __name__ == "__main__":
    print(ensure_vanilla_bodies())
