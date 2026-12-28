#!/usr/bin/env python3
"""
tools/xray_layer_extractor.py — 抗 VAE 全局漂移的差分扣图与三联 QA 验收工具

核心原则：
  1. 非 ROI 区域强制硬贴回 Base_Clean 原像素，确保 ROI 外 maxDelta == 0（消除 ComfyUI VAE 漂移）。
  2. 输出统一为 Straight Alpha（非预乘）RGBA PNG，交界处软羽化防黑边/白边。
  3. 三种提取模式：
     - surface    : 乳晕/皮肤着色贴合层（严格裁切于 Skin_Silhouette_Mask，软羽化 8–12px）
     - protrusion : 乳头/外凸结构层（外轮廓保留锐利前景 Alpha，与皮肤/乳晕接触的根部 6–10px 羽化，不做外轮廓裁切）
     - cavity     : 腔内内容物/器械层（胎儿/IUD/导尿管/肛塞，严格裁切于 Lumen_Mask）
  4. 自动输出三联验收图：原完整图 | 独立扣图层（棋盘格底） | Base_Clean + 扣图层实时回叠
     以及三套滤镜联动预览：自然医学图谱 | 冷青医学 X 光 | 暗黑生物扫描。
"""
from __future__ import annotations

import argparse
import json
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter


def load_rgba(path: str, size: tuple[int, int] | None = None) -> np.ndarray:
    img = Image.open(path).convert("RGBA")
    if size is not None and img.size != size:
        img = img.resize(size, Image.Resampling.LANCZOS)
    return np.asarray(img, dtype=np.float32)


def load_mask(path: str, size: tuple[int, int]) -> np.ndarray:
    img = Image.open(path).convert("L")
    if img.size != size:
        img = img.resize(size, Image.Resampling.BILINEAR)
    return np.asarray(img, dtype=np.float32) / 255.0


def blur_mask(m: np.ndarray, radius: float) -> np.ndarray:
    if radius <= 0.05:
        return m
    img = Image.fromarray(np.clip(m * 255.0, 0, 255).astype(np.uint8), mode="L")
    img = img.filter(ImageFilter.GaussianBlur(radius=radius))
    return np.asarray(img, dtype=np.float32) / 255.0


def rgb_to_approx_lab(rgb_0_255: np.ndarray) -> np.ndarray:
    """Fast perceptual approximation (scaled opponent color space) with numpy only."""
    r = rgb_0_255[..., 0] / 255.0
    g = rgb_0_255[..., 1] / 255.0
    b = rgb_0_255[..., 2] / 255.0
    luma = 0.299 * r + 0.587 * g + 0.114 * b
    rg = r - g
    yb = 0.5 * (r + g) - b
    return np.stack([luma * 100.0, rg * 120.0, yb * 100.0], axis=-1)


def apply_color_filter(rgba: np.ndarray, preset: str) -> np.ndarray:
    """Match C# XRayV2OpticalMath.ApplyColorFilter behavior on Straight Alpha RGBA."""
    out = rgba.copy()
    rgb = out[..., :3] / 255.0
    luma = 0.299 * rgb[..., 0] + 0.587 * rgb[..., 1] + 0.114 * rgb[..., 2]
    if preset == "natural":
        # WarmPinkSoft: preserve 82% natural Netter atlas colors
        tint = np.stack([
            np.clip(luma * 1.12 + 0.08, 0, 1),
            np.clip(luma * 0.90 + 0.02, 0, 1),
            np.clip(luma * 0.92 + 0.04, 0, 1),
        ], axis=-1)
        out[..., :3] = (rgb * 0.82 + tint * 0.18) * 255.0
    elif preset == "cyan":
        tint = np.stack([
            np.clip(luma * 0.42 + 0.04, 0, 1),
            np.clip(luma * 0.82 + 0.08, 0, 1),
            np.clip(luma * 1.15 + 0.12, 0, 1),
        ], axis=-1)
        out[..., :3] = (rgb * 0.28 + tint * 0.72) * 255.0
    elif preset == "bioscan":
        tint = np.stack([
            np.clip(luma * 0.24 + 0.02, 0, 1),
            np.clip(luma * 1.05 + 0.05, 0, 1),
            np.clip(luma * 0.96 + 0.08, 0, 1),
        ], axis=-1)
        out[..., :3] = (rgb * 0.28 + tint * 0.72) * 255.0
    return np.clip(out, 0, 255)


def alpha_over(bg: np.ndarray, fg: np.ndarray) -> np.ndarray:
    """Standard Straight Alpha composite: fg over bg."""
    fa = fg[..., 3:4] / 255.0
    ba = bg[..., 3:4] / 255.0
    out_a = fa + ba * (1.0 - fa)
    safe_a = np.where(out_a > 1e-5, out_a, 1.0)
    out_rgb = (fg[..., :3] * fa + bg[..., :3] * ba * (1.0 - fa)) / safe_a
    out = np.empty_like(bg)
    out[..., :3] = np.clip(out_rgb, 0, 255)
    out[..., 3:4] = np.clip(out_a * 255.0, 0, 255)
    return out


def make_checker(w: int, h: int, cell: int = 12) -> np.ndarray:
    yy, xx = np.mgrid[0:h, 0:w]
    c = ((xx // cell) + (yy // cell)) % 2
    img = np.empty((h, w, 4), dtype=np.float32)
    img[..., 0] = np.where(c == 0, 224.0, 192.0)
    img[..., 1] = np.where(c == 0, 224.0, 192.0)
    img[..., 2] = np.where(c == 0, 228.0, 198.0)
    img[..., 3] = 255.0
    return img


def extract_layer(
    base_path: str,
    complete_path: str,
    roi_path: str,
    mode: str,
    out_layer_path: str,
    clip_mask_path: str | None = None,
    qa_sheet_path: str | None = None,
    diff_low: float = 4.0,
    diff_high: float = 16.0,
    feather_px: float = 6.0,
    bg_hex: str | None = None,
) -> dict:
    base = load_rgba(base_path)
    h, w = base.shape[:2]
    comp = load_rgba(complete_path, size=(w, h))
    roi = load_mask(roi_path, size=(w, h))
    # Hard-gate blurred feather strictly inside roi > 0.01 so outside-ROI drift is EXACTLY 0.0
    roi_soft = blur_mask(roi, max(1.0, feather_px)) * np.where(roi > 0.01, 1.0, 0.0)

    # 1. Anti-VAE-drift lock: restore non-ROI pixels strictly from Base_Clean
    locked = base.copy()
    mask3 = roi_soft[..., None]
    locked[..., :3] = base[..., :3] * (1.0 - mask3) + comp[..., :3] * mask3
    # Keep base alpha outside ROI; inside ROI allow complete alpha when protrusion/cavity
    if mode == "protrusion":
        locked[..., 3] = np.where(roi > 0.02, np.maximum(base[..., 3], comp[..., 3]), base[..., 3])
    else:
        locked[..., 3] = base[..., 3]

    # If clip mask supplied (Skin_Silhouette_Mask or Lumen_Mask)
    clip = load_mask(clip_mask_path, size=(w, h)) if clip_mask_path else None

    # 2. Compute perceptual delta inside ROI
    lab_base = rgb_to_approx_lab(base[..., :3])
    lab_comp = rgb_to_approx_lab(comp[..., :3])
    delta = np.linalg.norm(lab_comp - lab_base, axis=-1)

    # Smooth differential alpha ramp
    diff_a = np.clip((delta - diff_low) / max(1e-3, diff_high - diff_low), 0.0, 1.0)
    # Mild dilation/blur so shading transitions have zero crunchy edge
    diff_a = np.maximum(diff_a, blur_mask(diff_a, max(1.0, feather_px * 0.45)) * 0.85)

    out_layer = np.zeros_like(base)
    out_layer[..., :3] = comp[..., :3]

    if mode == "surface":
        alpha = diff_a * roi_soft
        if clip is not None:
            alpha = alpha * clip
        out_layer[..., 3] = np.clip(alpha * 255.0, 0, 255)
    elif mode == "protrusion":
        # Outside base silhouette: keep sharp foreground alpha against background
        base_sil = (base[..., 3] / 255.0) > 0.5
        outside_delta = diff_a
        if bg_hex:
            hx = bg_hex.lstrip("#")
            bg_rgb = np.array([int(hx[0:2], 16), int(hx[2:4], 16), int(hx[4:6], 16)], dtype=np.float32)
            bg_dist = np.linalg.norm(comp[..., :3] - bg_rgb, axis=-1)
            bg_fg = np.clip((bg_dist - 10.0) / 18.0, 0.0, 1.0)
            outside_a = bg_fg * (comp[..., 3] / 255.0)
        else:
            outside_a = np.where(comp[..., 3] > 20, comp[..., 3] / 255.0, 0.0)
            outside_a = np.maximum(outside_a * np.clip(outside_delta * 1.6, 0.0, 1.0), np.where(~base_sil & (comp[..., 3] > 180) & (delta > diff_low), 1.0, 0.0))
        inside_a = diff_a * blur_mask(roi, max(1.5, feather_px * 0.8))
        alpha = np.where(base_sil, inside_a, outside_a) * (roi_soft > 0.01)
        out_layer[..., 3] = np.clip(alpha * 255.0, 0, 255)
    elif mode == "cavity":
        alpha = diff_a * roi_soft
        if clip is not None:
            alpha = alpha * clip
        out_layer[..., 3] = np.clip(alpha * 255.0, 0, 255)
    else:
        raise ValueError(f"Unknown mode: {mode}")

    # Re-composite onto Base_Clean and measure outside-ROI drift
    recomp = alpha_over(base, out_layer)
    outside_roi = roi < 0.01
    if np.any(outside_roi):
        outside_delta_max = float(np.max(np.abs(recomp[outside_roi, :3] - base[outside_roi, :3])))
        outside_delta_mean = float(np.mean(np.abs(recomp[outside_roi, :3] - base[outside_roi, :3])))
    else:
        outside_delta_max = 0.0
        outside_delta_mean = 0.0

    os.makedirs(os.path.dirname(os.path.abspath(out_layer_path)), exist_ok=True)
    Image.fromarray(out_layer.astype(np.uint8), mode="RGBA").save(out_layer_path)

    metrics = {
        "base": os.path.basename(base_path),
        "complete": os.path.basename(complete_path),
        "layer": os.path.basename(out_layer_path),
        "mode": mode,
        "size": [w, h],
        "outsideRoiMaxDelta": round(outside_delta_max, 4),
        "outsideRoiMeanDelta": round(outside_delta_mean, 4),
        "nonzeroAlphaPixels": int(np.sum(out_layer[..., 3] > 8)),
    }

    if qa_sheet_path:
        build_qa_strip(locked, out_layer, recomp, qa_sheet_path, metrics)

    return metrics


def build_qa_strip(complete_locked: np.ndarray, layer: np.ndarray, recomp: np.ndarray, out_path: str, metrics: dict) -> None:
    h, w = complete_locked.shape[:2]
    checker = make_checker(w, h)
    # 6 panels: Complete | Cutout | ReComp | Natural Filter | ColdCyan | DarkBioScan
    panels = [
        ("Complete (ROI-Locked)", alpha_over(np.full_like(checker, [242, 238, 232, 255]), complete_locked)),
        ("Extracted Cutout", alpha_over(checker, layer)),
        ("Base + Cutout ReComp", alpha_over(np.full_like(checker, [242, 238, 232, 255]), recomp)),
        ("Filter: Natural Atlas", alpha_over(np.full_like(checker, [28, 30, 36, 255]), apply_color_filter(recomp, "natural"))),
        ("Filter: ColdCyan", alpha_over(np.full_like(checker, [16, 20, 27, 255]), apply_color_filter(recomp, "cyan"))),
        ("Filter: DarkBioScan", alpha_over(np.full_like(checker, [12, 18, 20, 255]), apply_color_filter(recomp, "bioscan"))),
    ]
    pw, ph = 256, int(256 * h / max(1, w))
    header_h = 28
    canvas = Image.new("RGB", (pw * len(panels), ph + header_h), (24, 26, 32))
    draw = ImageDraw.Draw(canvas)
    for idx, (label, arr) in enumerate(panels):
        tile = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), mode="RGBA").convert("RGB")
        tile = tile.resize((pw, ph), Image.Resampling.LANCZOS)
        canvas.paste(tile, (idx * pw, header_h))
        draw.text((idx * pw + 8, 7), label, fill=(235, 238, 245))
    os.makedirs(os.path.dirname(os.path.abspath(out_path)), exist_ok=True)
    canvas.save(out_path)


def main() -> int:
    ap = argparse.ArgumentParser(description="Anti-VAE-drift differential layer extractor")
    ap.add_argument("--base", required=True, help="Base_Clean RGBA PNG")
    ap.add_argument("--complete", required=True, help="Complete variant PNG")
    ap.add_argument("--roi", required=True, help="Exact contoured ROI mask PNG (L)")
    ap.add_argument("--mode", choices=["surface", "protrusion", "cavity"], default="surface")
    ap.add_argument("--clip", default=None, help="Optional Skin_Silhouette_Mask or Lumen_Mask PNG (L)")
    ap.add_argument("--out", required=True, help="Output Straight-Alpha RGBA PNG")
    ap.add_argument("--qa", default=None, help="Optional QA strip PNG output path")
    ap.add_argument("--diff-low", type=float, default=4.0)
    ap.add_argument("--diff-high", type=float, default=16.0)
    ap.add_argument("--feather", type=float, default=6.0)
    ap.add_argument("--bg-hex", default=None, help="Optional flat background hex for protrusion mode")
    args = ap.parse_args()

    m = extract_layer(
        args.base,
        args.complete,
        args.roi,
        args.mode,
        args.out,
        clip_mask_path=args.clip,
        qa_sheet_path=args.qa,
        diff_low=args.diff_low,
        diff_high=args.diff_high,
        feather_px=args.feather,
        bg_hex=args.bg_hex,
    )
    print(json.dumps(m, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    sys.exit(main())
