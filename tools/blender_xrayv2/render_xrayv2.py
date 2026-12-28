"""Headless dual-pipeline batch renderer for X-Ray 2.0 (Blender 5.3.1 & 4.x compatible).

Dual pipelines:
  1. Visual pass: AgX/Filmic neutral grayscale X-Ray + Straight Alpha RGBA8 PNG.
  2. Data pass:   Raw/Non-Color linear colorspace at 1/2 resolution for RGB thickness
                  Masks (isolated per-channel renders, zero crosstalk), FlowS, and Growth.

Also exports Anchor_Nipple world-to-camera UV coordinates into Mammary/anchors_nipple.json.

Offline validation without Blender:
  python tools/blender_xrayv2/render_xrayv2.py --validate-manifest tools/blender_xrayv2/manifest_default.json --selftest
"""

from __future__ import annotations

import argparse
import json
import math
import os
import sys
from typing import Dict, List, Optional, Tuple

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

import schema  # noqa: E402

try:
    import bpy  # type: ignore
    from bpy_extras.object_utils import world_to_camera_view  # type: ignore
    from mathutils import Vector  # type: ignore

    HAS_BPY = True
except ImportError:
    HAS_BPY = False


def pack_rgb_mask_buffers(
    r_buf: List[float],
    g_buf: List[float],
    b_buf: List[float],
) -> List[float]:
    """Pack three linear [0..1] single-channel grayscale buffers into flat RGBA float list (A=1.0)."""
    n = max(len(r_buf), len(g_buf), len(b_buf))
    out = [0.0] * (n * 4)
    for i in range(n):
        base = i * 4
        out[base] = max(0.0, min(1.0, r_buf[i])) if i < len(r_buf) else 0.0
        out[base + 1] = max(0.0, min(1.0, g_buf[i])) if i < len(g_buf) else 0.0
        out[base + 2] = max(0.0, min(1.0, b_buf[i])) if i < len(b_buf) else 0.0
        out[base + 3] = 1.0
    return out


def validate_manifest(manifest_path: str) -> List[str]:
    """Validate manifest JSON against X-Ray 2.0 schema conventions."""
    errors: List[str] = []
    with open(manifest_path, "r", encoding="utf-8") as f:
        data = json.load(f)

    jobs = data.get("jobs")
    if not isinstance(jobs, list) or not jobs:
        return ["Manifest must contain a non-empty 'jobs' list."]

    seen_ids = set()
    valid_cams = set(schema.CAMERA_SPECS) | {"Cam_Overlay"}
    for idx, job in enumerate(jobs):
        jid = job.get("id")
        if not jid or not isinstance(jid, str):
            errors.append(f"jobs[{idx}]: missing string 'id'.")
            continue
        if jid in seen_ids:
            errors.append(f"jobs[{idx}]: duplicate id '{jid}'.")
        seen_ids.add(jid)

        cam = job.get("camera")
        if cam not in valid_cams:
            errors.append(f"{jid}: unknown camera '{cam}'.")

        out_rel = job.get("output_rel")
        if not out_rel or not isinstance(out_rel, str):
            errors.append(f"{jid}: missing string 'output_rel'.")
        elif "\\" in out_rel:
            errors.append(f"{jid}: 'output_rel' must use forward slashes '/'.")

        vis_cols = job.get("visible_collections", [])
        if not isinstance(vis_cols, list) or not vis_cols:
            errors.append(f"{jid}: 'visible_collections' must be a non-empty list.")
        else:
            for col in vis_cols:
                if col not in schema.CORE_COLLECTIONS:
                    errors.append(f"{jid}: unknown collection '{col}'.")

        mask_cfg = job.get("mask_channels")
        if mask_cfg is not None:
            if not isinstance(mask_cfg, dict):
                errors.append(f"{jid}: 'mask_channels' must be a dict.")
            else:
                for ch, cols in mask_cfg.items():
                    if ch not in ("r", "g", "b"):
                        errors.append(f"{jid}: invalid mask channel '{ch}'.")
                    if not isinstance(cols, list):
                        errors.append(f"{jid}: mask_channels.{ch} must be a list.")

        frames = job.get("frames")
        if frames is not None:
            start = frames.get("start", 0)
            end = frames.get("end", 0)
            step = frames.get("step", 1)
            if not (isinstance(start, int) and isinstance(end, int) and isinstance(step, int) and step > 0 and end >= start):
                errors.append(f"{jid}: invalid 'frames' range ({frames}).")

    return errors


def run_selftest() -> None:
    packed = pack_rgb_mask_buffers([1.0, 0.0], [0.25, 0.75], [0.0, 0.5])
    assert len(packed) == 8
    assert packed[0] == 1.0 and packed[1] == 0.25 and packed[2] == 0.0 and packed[3] == 1.0
    assert packed[4] == 0.0 and packed[5] == 0.75 and packed[6] == 0.5 and packed[7] == 1.0
    assert schema.half_resolution((536, 604)) == (268, 302)
    assert schema.route_zanatomy_object_name("Urinary bladder") == "Pelvis_Urinary"
    assert schema.route_zanatomy_object_name("Uterus") == "Pelvis_Female"
    assert schema.route_zanatomy_object_name("Rectum") == "Pelvis_Digestive"
    assert schema.route_zanatomy_object_name("Prostate") == "Pelvis_Male"
    assert schema.is_zanatomy_label_object("Femur.t") is True
    print("[render_xrayv2] Selftest passed.")


def _set_collection_and_object_visibility(
    visible_cols: set,
    visible_objs: Optional[set] = None,
    exclude_objs: Optional[set] = None,
) -> None:
    for col in bpy.data.collections:
        if col.name in ("Cameras_XRay", "Anchors_XRay"):
            col.hide_render = True
            continue
        if col.name == "Lights_XRay":
            col.hide_render = False
            continue
        col.hide_render = col.name not in visible_cols
    # Match object-level include/exclude filters (supports removing obscuring ribs/hips or isolating sinuses/alveoli/ducts)
    for obj in bpy.data.objects:
        if obj.type != "MESH":
            continue
        hidden = False
        if visible_objs is not None:
            hidden = not any(obj.name == p or obj.name.startswith(p) for p in visible_objs)
        if not hidden and exclude_objs is not None:
            if any(obj.name == p or obj.name.startswith(p) for p in exclude_objs):
                hidden = True
        obj.hide_render = hidden


def _apply_shape_keys(shape_keys_cfg: Dict[str, Dict[str, float]], saved: Dict[Tuple[str, str], float]) -> None:
    for obj_name, key_map in shape_keys_cfg.items():
        obj = bpy.data.objects.get(obj_name)
        if obj is None or obj.type not in ("MESH", "LATTICE") or obj.data.shape_keys is None:
            continue
        kb = obj.data.shape_keys.key_blocks
        for key_name, val in key_map.items():
            if key_name in kb:
                saved[(obj_name, key_name)] = float(kb[key_name].value)
                kb[key_name].value = float(val)


def _restore_shape_keys(saved: Dict[Tuple[str, str], float]) -> None:
    for (obj_name, key_name), val in saved.items():
        obj = bpy.data.objects.get(obj_name)
        if obj is None or obj.type not in ("MESH", "LATTICE") or obj.data.shape_keys is None:
            continue
        kb = obj.data.shape_keys.key_blocks
        if key_name in kb:
            kb[key_name].value = val


def _configure_visual_straight_alpha(scene, res: Tuple[int, int]) -> None:
    scene.render.use_freestyle = False
    for vl in scene.view_layers:
        vl.use_freestyle = False
    scene.render.resolution_x = res[0]
    scene.render.resolution_y = res[1]
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.image_settings.color_depth = "8"
    scene.display_settings.display_device = "sRGB"
    try:
        scene.view_settings.view_transform = "AgX"
    except Exception:
        scene.view_settings.view_transform = "Filmic"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0.0
    scene.view_settings.gamma = 1.0
    if scene.world and scene.world.use_nodes and "Background" in scene.world.node_tree.nodes:
        scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.0, 0.0, 0.0, 1.0)
        scene.world.node_tree.nodes["Background"].inputs[1].default_value = 0.0

    # Blender 5.3+ writes PNG as Straight Alpha natively from the render buffer;
    # keep compositor disabled unless running on older 4.x where node_tree exists.
    if hasattr(scene, "node_tree"):
        scene.use_nodes = True
        nt = scene.node_tree
        if nt is not None:
            nt.nodes.clear()
            rl = nt.nodes.new("CompositorNodeRLayers")
            ac = nt.nodes.new("CompositorNodePremulKey")
            ac.mapping = "PREMUL_TO_STRAIGHT"
            comp = nt.nodes.new("CompositorNodeComposite")
            nt.links.new(rl.outputs["Image"], ac.inputs["Image"])
            nt.links.new(ac.outputs["Image"], comp.inputs["Image"])


def _configure_raw_data_pass(scene, res: Tuple[int, int]) -> None:
    scene.render.use_freestyle = False
    for vl in scene.view_layers:
        vl.use_freestyle = False
    dw, dh = schema.half_resolution(res)
    scene.render.resolution_x = dw
    scene.render.resolution_y = dh
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = False
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.image_settings.color_depth = "8"
    scene.display_settings.display_device = "sRGB"
    scene.view_settings.view_transform = "Raw"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0.0
    scene.view_settings.gamma = 1.0
    if scene.world and scene.world.use_nodes and "Background" in scene.world.node_tree.nodes:
        scene.world.node_tree.nodes["Background"].inputs[0].default_value = (0.0, 0.0, 0.0, 1.0)
        scene.world.node_tree.nodes["Background"].inputs[1].default_value = 0.0
    if hasattr(scene, "node_tree"):
        scene.use_nodes = False


def _render_single_channel_buffer(
    scene,
    view_layer,
    collections: List[str],
    object_prefixes: Optional[List[str]],
    mat_name: str,
    tmp_path: str,
) -> List[float]:
    pixel_count = scene.render.resolution_x * scene.render.resolution_y
    if not collections:
        return [0.0] * pixel_count
    mat = bpy.data.materials.get(mat_name)
    if mat is None:
        return [0.0] * pixel_count

    obj_filter = set(object_prefixes) if object_prefixes else None
    _set_collection_and_object_visibility(set(collections), obj_filter)
    prev_override = view_layer.material_override
    view_layer.material_override = mat
    scene.render.filepath = tmp_path
    try:
        bpy.ops.render.render(write_still=True)
    finally:
        view_layer.material_override = prev_override

    img = bpy.data.images.load(tmp_path, check_existing=False)
    try:
        px = list(img.pixels[:])
        return [px[i * 4] for i in range(pixel_count)]
    finally:
        bpy.data.images.remove(img)
        if os.path.isfile(tmp_path):
            os.remove(tmp_path)


def _save_rgba_float_png(filepath: str, width: int, height: int, rgba_floats: List[float]) -> None:
    os.makedirs(os.path.dirname(filepath) or ".", exist_ok=True)
    img = bpy.data.images.new(name="__xrayv2_tmp_pack", width=width, height=height, alpha=True, float_buffer=False)
    try:
        img.colorspace_settings.name = "Non-Color"
        img.pixels.foreach_set(rgba_floats)
        img.filepath_raw = filepath
        img.file_format = "PNG"
        img.save()
    finally:
        bpy.data.images.remove(img)


def _export_nipple_anchor(scene, cam_obj, job: dict, out_root: str) -> None:
    anchor_cfg = job.get("export_anchor")
    if not anchor_cfg:
        return
    anchor_name = anchor_cfg.get("object", "Anchor_Nipple_L")
    anchor_obj = bpy.data.objects.get(anchor_name)
    if anchor_obj is None:
        return

    deps = bpy.context.evaluated_depsgraph_get()
    eval_obj = anchor_obj.evaluated_get(deps)
    if eval_obj.type == "MESH" and len(eval_obj.data.vertices) > 0:
        mw = eval_obj.matrix_world
        # Compute anterior (-Y) tip center so lattice Cup/Shape morphs update anchor accurately!
        ys = [(mw @ v.co).y for v in eval_obj.data.vertices]
        min_y = min(ys)
        tip_verts = [mw @ v.co for v, y in zip(eval_obj.data.vertices, ys) if y <= min_y + 0.0025]
        world_pos = sum(tip_verts, Vector((0.0, 0.0, 0.0))) / max(1, len(tip_verts))
    else:
        world_pos = eval_obj.matrix_world.translation
    ndc = world_to_camera_view(scene, cam_obj, world_pos)
    uv_x = max(0.0, min(1.0, float(ndc.x)))
    uv_y = max(0.0, min(1.0, float(1.0 - ndc.y)))

    tip_world = world_pos + (eval_obj.matrix_world.to_3x3() @ Vector((0.0, 0.05, 0.0)))
    ndc_tip = world_to_camera_view(scene, cam_obj, tip_world)
    dx = float(ndc_tip.x - ndc.x)
    dy = float((1.0 - ndc_tip.y) - uv_y)
    angle_deg = math.degrees(math.atan2(dy, dx)) if (abs(dx) + abs(dy) > 1e-6) else 0.0

    key = anchor_cfg.get("key", job["id"])
    json_path = os.path.join(out_root, "Mammary", "anchors_nipple.json")
    os.makedirs(os.path.dirname(json_path) or ".", exist_ok=True)
    payload = {"version": 1, "anchors": {}}
    if os.path.isfile(json_path):
        with open(json_path, "r", encoding="utf-8") as f:
            try:
                payload = json.load(f)
            except json.JSONDecodeError:
                pass
    payload.setdefault("anchors", {})[key] = {
        "cupTag": anchor_cfg.get("cupTag", ""),
        "shapeTag": anchor_cfg.get("shapeTag", "Teardrop"),
        "nippleUvX": round(uv_x, 5),
        "nippleUvY": round(uv_y, 5),
        "angleDeg": round(angle_deg, 2),
    }
    with open(json_path, "w", encoding="utf-8") as f:
        json.dump(payload, f, indent=2, ensure_ascii=False)


def _run_job(scene, job: dict, out_root: str) -> None:
    cam_name = job["camera"]
    cam_obj = bpy.data.objects.get(cam_name)
    if cam_obj is None:
        print(f"[render_xrayv2] WARNING: camera '{cam_name}' missing; skipping {job['id']}.")
        return
    scene.camera = cam_obj
    default_res = (256, 256) if cam_name == "Cam_Overlay" else schema.CAMERA_SPECS[cam_name].resolution
    res = tuple(job.get("resolution", default_res))
    vis_cols = set(job.get("visible_collections", []))
    vis_objs = set(job["visible_objects"]) if job.get("visible_objects") else None
    exc_objs = set(job["exclude_objects"]) if job.get("exclude_objects") else None
    mask_cfg = job.get("mask_channels")
    mask_obj_cfg = job.get("mask_object_prefixes", {})
    view_layer = bpy.context.view_layer

    frames_cfg = job.get("frames")
    if frames_cfg:
        start = int(frames_cfg.get("start", 0))
        end = int(frames_cfg.get("end", start))
        step = int(frames_cfg.get("step", 1))
        frame_indices = list(range(start, end + 1, step))
    else:
        frame_indices = [None]

    saved_keys: Dict[Tuple[str, str], float] = {}
    _apply_shape_keys(job.get("shape_keys", {}), saved_keys)
    try:
        for seq_idx, blender_frame in enumerate(frame_indices):
            if blender_frame is not None:
                scene.frame_set(blender_frame)
                out_rel = job["output_rel"].replace("{i:02d}", f"{seq_idx:02d}")
            else:
                out_rel = job["output_rel"]

            visual_path = os.path.join(out_root, *out_rel.split("/"))
            os.makedirs(os.path.dirname(visual_path) or ".", exist_ok=True)

            # 1) Visual pass: Straight Alpha RGBA8
            _configure_visual_straight_alpha(scene, res)
            _set_collection_and_object_visibility(vis_cols, vis_objs, exc_objs)
            scene.render.filepath = visual_path
            bpy.ops.render.render(write_still=True)

            if seq_idx == 0:
                _export_nipple_anchor(scene, cam_obj, job, out_root)

            # 2) Data pass: 1/2 resolution Raw/Non-Color RGB Thickness Mask
            if mask_cfg:
                _configure_raw_data_pass(scene, res)
                tmp_base = visual_path + ".__ch_tmp.png"
                r_buf = _render_single_channel_buffer(scene, view_layer, mask_cfg.get("r", []), mask_obj_cfg.get("r"), schema.MATERIAL_NAMES["mask_thickness"], tmp_base)
                g_buf = _render_single_channel_buffer(scene, view_layer, mask_cfg.get("g", []), mask_obj_cfg.get("g"), schema.MATERIAL_NAMES["mask_thickness"], tmp_base)
                b_buf = _render_single_channel_buffer(scene, view_layer, mask_cfg.get("b", []), mask_obj_cfg.get("b"), schema.MATERIAL_NAMES["mask_thickness"], tmp_base)
                packed = pack_rgb_mask_buffers(r_buf, g_buf, b_buf)

                stem, ext = os.path.splitext(visual_path)
                if blender_frame is not None and "mask_rel" in job:
                    mask_rel = job["mask_rel"].replace("{i:02d}", f"{seq_idx:02d}")
                    mask_path = os.path.join(out_root, *mask_rel.split("/"))
                else:
                    mask_path = f"{stem}_Mask{ext}"
                _save_rgba_float_png(mask_path, scene.render.resolution_x, scene.render.resolution_y, packed)

            # 3) Optional FlowS pass (1/2 res Raw/Non-Color)
            if job.get("export_flows"):
                _configure_raw_data_pass(scene, res)
                flow_cols = set(job.get("flows_collections", list(vis_cols)))
                flow_objs = set(job["flows_objects"]) if job.get("flows_objects") else vis_objs
                _set_collection_and_object_visibility(flow_cols, flow_objs)
                stem, ext = os.path.splitext(visual_path)
                prev_ov = view_layer.material_override
                view_layer.material_override = bpy.data.materials.get(schema.MATERIAL_NAMES["flow_s"])
                scene.render.filepath = f"{stem}_FlowS{ext}"
                try:
                    bpy.ops.render.render(write_still=True)
                finally:
                    view_layer.material_override = prev_ov

            # 4) Optional Growth pass (1/2 res Raw/Non-Color)
            if job.get("export_growth"):
                _configure_raw_data_pass(scene, res)
                growth_cols = set(job.get("growth_collections", list(vis_cols)))
                growth_objs = set(job["growth_objects"]) if job.get("growth_objects") else vis_objs
                _set_collection_and_object_visibility(growth_cols, growth_objs)
                stem, ext = os.path.splitext(visual_path)
                prev_ov = view_layer.material_override
                view_layer.material_override = bpy.data.materials.get(schema.MATERIAL_NAMES["growth"])
                scene.render.filepath = f"{stem}_Growth{ext}"
                try:
                    bpy.ops.render.render(write_still=True)
                finally:
                    view_layer.material_override = prev_ov
    finally:
        _restore_shape_keys(saved_keys)


def parse_args() -> argparse.Namespace:
    argv = sys.argv
    argv = argv[argv.index("--") + 1 :] if "--" in argv else argv[1:]
    parser = argparse.ArgumentParser(description="X-Ray 2.0 Blender dual-pipeline batch renderer.")
    parser.add_argument("--manifest", help="Path to manifest JSON.")
    parser.add_argument("--out", default="", help="Output Assets/XRayV2 directory.")
    parser.add_argument("--jobs", default="", help="Comma-separated job IDs.")
    parser.add_argument("--validate-manifest", default="", help="Validate manifest JSON offline.")
    parser.add_argument("--selftest", action="store_true", help="Run pure-Python selftest checks.")
    return parser.parse_args(argv)


def main() -> None:
    args = parse_args()
    if args.selftest:
        run_selftest()
    if args.validate_manifest:
        errs = validate_manifest(args.validate_manifest)
        if errs:
            for e in errs:
                print(f"[ERROR] {e}")
            raise SystemExit(1)
        print(f"[render_xrayv2] Manifest OK: {args.validate_manifest}")
        return
    if args.selftest and not args.manifest:
        return
    if not HAS_BPY:
        raise SystemExit("Rendering requires Blender (bpy).")
    if not args.manifest or not args.out:
        raise SystemExit("Both --manifest and --out are required.")
    errs = validate_manifest(args.manifest)
    if errs:
        for e in errs:
            print(f"[ERROR] {e}")
        raise SystemExit(1)
    with open(args.manifest, "r", encoding="utf-8") as f:
        manifest = json.load(f)
    filter_ids = {s.strip() for s in args.jobs.split(",") if s.strip()} if args.jobs else None
    out_root = os.path.abspath(args.out)
    scene = bpy.context.scene
    for job in manifest["jobs"]:
        if filter_ids is not None and job["id"] not in filter_ids:
            continue
        _run_job(scene, job, out_root)


if __name__ == "__main__":
    main()
