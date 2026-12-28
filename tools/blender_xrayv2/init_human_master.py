"""Initialize Human_Master.blend for X-Ray 2.0 (Blender 5.3.1 + MPFB2 + Z-Anatomy + NIH/HuBMAP HRA).

Imports real peer-reviewed CC-BY 4.0 HuBMAP Human Reference Atlas (HRA) 3D female anatomy GLBs:
  - Left/Right Mammary Glands (~443k verts each: fat, lobes/alveoli, lactiferous ducts, sinuses, Cooper ligaments, nipple, areola)
  - Female Uterus (11 sculpted sub-meshes), Ovaries, Fallopian Tubes, Urinary Bladder, Rectum/Sigmoid, Female Pelvis
Combined with MPFB2 female body shell + Z-Anatomy skull/spine/male organs -> 100% real anatomical 3D meshes!
"""

from __future__ import annotations

import argparse
import math
import os
import sys
from typing import Dict, List, Optional, Tuple

try:
    import bmesh  # type: ignore
    import bpy  # type: ignore
    from mathutils import Matrix, Vector  # type: ignore
except ImportError as exc:  # pragma: no cover - runs inside Blender
    raise SystemExit("Must be run inside Blender.") from exc

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
if SCRIPT_DIR not in sys.path:
    sys.path.insert(0, SCRIPT_DIR)

import schema  # noqa: E402

DEFAULT_HRA_DIR = r"C:\Users\21061\Downloads\XRayV2_Master\HRA_Organs"


def parse_args() -> argparse.Namespace:
    argv = sys.argv
    argv = argv[argv.index("--") + 1 :] if "--" in argv else []
    parser = argparse.ArgumentParser(description="Bootstrap Human_Master.blend for X-Ray 2.0.")
    parser.add_argument("--output", required=True, help="Output .blend path (outside mod package).")
    parser.add_argument("--zanatomy", default="", help="Path to Z-Anatomy Startup.blend.")
    parser.add_argument("--hra-dir", default=DEFAULT_HRA_DIR, help="Directory containing HuBMAP HRA GLB files.")
    parser.add_argument("--clear-objects", action="store_true", help="Safely remove existing objects without factory reset.")
    return parser.parse_args(argv)


def ensure_collection(name: str, parent=None):
    col = bpy.data.collections.get(name)
    if col is None:
        col = bpy.data.collections.new(name)
        target_parent = parent if parent is not None else bpy.context.scene.collection
        target_parent.children.link(col)
    return col


def link_object_exclusively(obj, col) -> None:
    for existing in list(obj.users_collection):
        existing.objects.unlink(obj)
    col.objects.link(obj)


def _clear_collection(col) -> None:
    for obj in list(col.objects):
        bpy.data.objects.remove(obj, do_unlink=True)


def safe_clear_scene() -> None:
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for col in list(bpy.data.collections):
        bpy.data.collections.remove(col, do_unlink=True)
    for datablock in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights, bpy.data.curves, bpy.data.lattices):
        for item in list(datablock):
            if item.users == 0:
                datablock.remove(item)


def configure_cycles_gpu(scene) -> str:
    scene.render.engine = "CYCLES"
    scene.render.use_freestyle = False
    for vl in scene.view_layers:
        vl.use_freestyle = False
    scene.cycles.use_denoising = True
    scene.cycles.samples = 48
    scene.cycles.max_bounces = 8
    scene.cycles.transparent_max_bounces = 24
    scene.cycles.diffuse_bounces = 3
    scene.cycles.glossy_bounces = 2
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
    scene.view_settings.exposure = -0.75
    scene.view_settings.gamma = 1.0

    if scene.world is None:
        scene.world = bpy.data.worlds.new("XRay_World")
    scene.world.use_nodes = True
    wnt = scene.world.node_tree
    wnt.nodes.clear()
    wbg = wnt.nodes.new("ShaderNodeBackground")
    wbg.inputs[0].default_value = (0.0, 0.0, 0.0, 1.0)
    wbg.inputs[1].default_value = 0.0
    wout = wnt.nodes.new("ShaderNodeOutputWorld")
    wnt.links.new(wbg.outputs[0], wout.inputs[0])

    picked = "CPU"
    try:
        cprefs = bpy.context.preferences.addons["cycles"].preferences
        for backend in ("OPTIX", "CUDA"):
            try:
                cprefs.compute_device_type = backend
                cprefs.get_devices()
                gpu_found = False
                for d in cprefs.devices:
                    if d.type == backend:
                        d.use = True
                        gpu_found = True
                    elif d.type == "CPU":
                        d.use = False
                if gpu_found:
                    scene.cycles.device = "GPU"
                    try:
                        scene.cycles.denoiser = "OPTIX" if backend == "OPTIX" else "OPENIMAGEDENOISE"
                    except Exception:
                        scene.cycles.use_denoising = False
                    picked = backend
                    break
            except Exception:
                continue
        if picked == "CPU":
            scene.cycles.device = "CPU"
            scene.cycles.use_denoising = False
    except Exception:
        scene.cycles.device = "CPU"
        scene.cycles.use_denoising = False
    return picked


def setup_studio_lights(light_col) -> None:
    _clear_collection(light_col)
    specs = [
        ("Key_Front",   ( 0.80, -1.65, 1.65), (62.0, 0.0,  26.0), 54.0, 1.2),
        ("Key_SideL",   ( 1.85, -0.55, 1.55), (66.0, 0.0,  72.0), 58.0, 1.0),
        ("Fill_Front",  (-0.95, -1.45, 1.25), (78.0, 0.0, -34.0), 26.0, 1.8),
        ("Rim_Back",    ( 0.00,  1.65, 1.85), (122.0, 0.0,  0.0), 42.0, 1.4),
        ("Overlay_Key", ( 0.25, -0.75, 0.35), (64.0, 0.0,  20.0), 16.0, 0.6),
    ]
    for nm, loc, rot, power, size in specs:
        ldata = bpy.data.lights.new(nm, type="AREA")
        ldata.color = (1.0, 1.0, 1.0)
        ldata.energy = power
        ldata.size = size
        lobj = bpy.data.objects.new(nm, ldata)
        lobj.location = loc
        lobj.rotation_euler = tuple(math.radians(a) for a in rot)
        link_object_exclusively(lobj, light_col)


def build_medical_solid_material(
    name: str,
    base_lo: float,
    base_hi: float,
    rim_dark: float,
    ao_dist: float = 0.035,
    roughness: float = 0.46,
    metallic: float = 0.0,
    emit_lift: float = 0.07,
    voronoi_scale: float = 0.0,
    voronoi_amt: float = 0.0,
    rim_pos: float = 0.62,
):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic

    ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
    ao.samples = 8
    ao.inputs["Distance"].default_value = ao_dist

    lw = nt.nodes.new("ShaderNodeLayerWeight")
    lw.inputs["Blend"].default_value = 0.42

    rim_ramp = nt.nodes.new("ShaderNodeValToRGB")
    rim_ramp.color_ramp.elements[0].position = 0.0
    rim_ramp.color_ramp.elements[0].color = (base_hi, base_hi, base_hi, 1.0)
    mid_el = rim_ramp.color_ramp.elements.new(rim_pos)
    mid_el.color = (base_lo, base_lo, base_lo, 1.0)
    rim_ramp.color_ramp.elements[-1].position = 0.90
    rim_ramp.color_ramp.elements[-1].color = (rim_dark, rim_dark, rim_dark, 1.0)
    nt.links.new(lw.outputs["Facing"], rim_ramp.inputs["Fac"])

    mix_ao = nt.nodes.new("ShaderNodeMix")
    mix_ao.data_type = "RGBA"
    mix_ao.blend_type = "MULTIPLY"
    mix_ao.inputs["Factor"].default_value = 0.72
    nt.links.new(rim_ramp.outputs["Color"], mix_ao.inputs[6])
    nt.links.new(ao.outputs["AO"], mix_ao.inputs[7])
    color_out = mix_ao.outputs[2]

    if voronoi_scale > 0.0 and voronoi_amt > 0.0:
        tc = nt.nodes.new("ShaderNodeTexCoord")
        vor = nt.nodes.new("ShaderNodeTexVoronoi")
        vor.inputs["Scale"].default_value = voronoi_scale
        vor_ramp = nt.nodes.new("ShaderNodeValToRGB")
        vor_ramp.color_ramp.elements[0].position = 0.12
        vor_ramp.color_ramp.elements[0].color = (0.46, 0.46, 0.46, 1.0)
        vor_ramp.color_ramp.elements[1].position = 0.74
        vor_ramp.color_ramp.elements[1].color = (1.0, 1.0, 1.0, 1.0)
        mix_v = nt.nodes.new("ShaderNodeMix")
        mix_v.data_type = "RGBA"
        mix_v.blend_type = "MULTIPLY"
        mix_v.inputs["Factor"].default_value = voronoi_amt
        nt.links.new(tc.outputs["Object"], vor.inputs["Vector"])
        nt.links.new(vor.outputs["Distance"], vor_ramp.inputs["Fac"])
        nt.links.new(color_out, mix_v.inputs[6])
        nt.links.new(vor_ramp.outputs["Color"], mix_v.inputs[7])
        color_out = mix_v.outputs[2]

    nt.links.new(color_out, bsdf.inputs["Base Color"])
    if "Emission Color" in bsdf.inputs:
        nt.links.new(color_out, bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = emit_lift
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def build_xray_translucent_shell(
    name: str,
    body_gray: float,
    rim_gray: float,
    alpha_mid: float,
    alpha_rim: float,
    emit_lift: float = 0.14,
):
    """Frosted translucent X-Ray shell (skin / breast fat / Cooper ligaments) that frames internal 3D organs."""
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()

    out = nt.nodes.new("ShaderNodeOutputMaterial")
    mix = nt.nodes.new("ShaderNodeMixShader")
    transp = nt.nodes.new("ShaderNodeBsdfTransparent")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = 0.42

    lw = nt.nodes.new("ShaderNodeLayerWeight")
    lw.inputs["Blend"].default_value = 0.36

    a_ramp = nt.nodes.new("ShaderNodeValToRGB")
    a_ramp.color_ramp.elements[0].position = 0.0
    a_ramp.color_ramp.elements[0].color = (alpha_mid, alpha_mid, alpha_mid, 1.0)
    mid = a_ramp.color_ramp.elements.new(0.58)
    mid_v = min(1.0, alpha_mid + (alpha_rim - alpha_mid) * 0.25)
    mid.color = (mid_v, mid_v, mid_v, 1.0)
    a_ramp.color_ramp.elements[-1].position = 0.90
    a_ramp.color_ramp.elements[-1].color = (alpha_rim, alpha_rim, alpha_rim, 1.0)

    c_ramp = nt.nodes.new("ShaderNodeValToRGB")
    c_ramp.color_ramp.elements[0].position = 0.0
    c_ramp.color_ramp.elements[0].color = (body_gray, body_gray, body_gray, 1.0)
    c_ramp.color_ramp.elements[-1].position = 0.88
    c_ramp.color_ramp.elements[-1].color = (rim_gray, rim_gray, rim_gray, 1.0)

    nt.links.new(lw.outputs["Facing"], a_ramp.inputs["Fac"])
    nt.links.new(lw.outputs["Facing"], c_ramp.inputs["Fac"])
    nt.links.new(c_ramp.outputs["Color"], bsdf.inputs["Base Color"])
    if "Emission Color" in bsdf.inputs:
        nt.links.new(c_ramp.outputs["Color"], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = emit_lift
    nt.links.new(a_ramp.outputs["Color"], mix.inputs["Fac"])
    nt.links.new(transp.outputs["BSDF"], mix.inputs[1])
    nt.links.new(bsdf.outputs["BSDF"], mix.inputs[2])
    nt.links.new(mix.outputs["Shader"], out.inputs["Surface"])
    return mat


def build_thickness_mask_material(name: str):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    emit = nt.nodes.new("ShaderNodeEmission")
    lw = nt.nodes.new("ShaderNodeLayerWeight")
    inv = nt.nodes.new("ShaderNodeMath")
    inv.operation = "SUBTRACT"
    inv.inputs[0].default_value = 1.0
    mr = nt.nodes.new("ShaderNodeMapRange")
    mr.inputs["From Min"].default_value = 0.0
    mr.inputs["From Max"].default_value = 1.0
    mr.inputs["To Min"].default_value = 48.0 / 255.0
    mr.inputs["To Max"].default_value = 1.0
    mr.clamp = True
    nt.links.new(lw.outputs["Facing"], inv.inputs[1])
    nt.links.new(inv.outputs["Value"], mr.inputs["Value"])
    nt.links.new(mr.outputs["Result"], emit.inputs["Color"])
    emit.inputs["Strength"].default_value = 1.0
    nt.links.new(emit.outputs["Emission"], out.inputs["Surface"])
    return mat


def build_flow_s_material(name: str):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    emit = nt.nodes.new("ShaderNodeEmission")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    comb = nt.nodes.new("ShaderNodeCombineXYZ")
    lw = nt.nodes.new("ShaderNodeLayerWeight")
    inv = nt.nodes.new("ShaderNodeMath")
    inv.operation = "SUBTRACT"
    inv.inputs[0].default_value = 1.0
    nt.links.new(tc.outputs["Generated"], sep.inputs["Vector"])
    nt.links.new(lw.outputs["Facing"], inv.inputs[1])
    nt.links.new(sep.outputs["Y"], comb.inputs["X"])
    nt.links.new(inv.outputs["Value"], comb.inputs["Y"])
    comb.inputs["Z"].default_value = 0.0
    nt.links.new(comb.outputs["Vector"], emit.inputs["Color"])
    emit.inputs["Strength"].default_value = 1.0
    nt.links.new(emit.outputs["Emission"], out.inputs["Surface"])
    return mat


def build_growth_material(name: str):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    emit = nt.nodes.new("ShaderNodeEmission")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 16.0
    noise.inputs["Detail"].default_value = 4.0
    mul_add = nt.nodes.new("ShaderNodeMath")
    mul_add.operation = "MULTIPLY_ADD"
    mul_add.inputs[1].default_value = 0.28
    clamp = nt.nodes.new("ShaderNodeClamp")
    comb = nt.nodes.new("ShaderNodeCombineXYZ")
    nt.links.new(tc.outputs["Generated"], sep.inputs["Vector"])
    nt.links.new(tc.outputs["Object"], noise.inputs["Vector"])
    nt.links.new(noise.outputs["Fac"], mul_add.inputs[0])
    nt.links.new(sep.outputs["Z"], mul_add.inputs[2])
    nt.links.new(mul_add.outputs["Value"], clamp.inputs["Value"])
    nt.links.new(clamp.outputs["Result"], comb.inputs["X"])
    nt.links.new(clamp.outputs["Result"], comb.inputs["Y"])
    nt.links.new(clamp.outputs["Result"], comb.inputs["Z"])
    nt.links.new(comb.outputs["Vector"], emit.inputs["Color"])
    emit.inputs["Strength"].default_value = 1.0
    nt.links.new(emit.outputs["Emission"], out.inputs["Surface"])
    return mat


def setup_materials() -> Dict[str, object]:
    return {
        "soft_tissue": build_xray_translucent_shell(schema.MATERIAL_NAMES["soft_tissue"], body_gray=0.42, rim_gray=0.14, alpha_mid=0.05, alpha_rim=0.72, emit_lift=0.10),
        "adipose": build_xray_translucent_shell(schema.MATERIAL_NAMES["adipose"], body_gray=0.52, rim_gray=0.86, alpha_mid=0.12, alpha_rim=0.76, emit_lift=0.16),
        "pectoral_muscle": build_xray_translucent_shell(schema.MATERIAL_NAMES["pectoral_muscle"], body_gray=0.40, rim_gray=0.72, alpha_mid=0.08, alpha_rim=0.45, emit_lift=0.10),
        "bone_section": build_medical_solid_material(schema.MATERIAL_NAMES["bone_section"], base_lo=0.42, base_hi=0.78, rim_dark=0.07, ao_dist=0.045, roughness=0.55, emit_lift=0.08, voronoi_scale=72.0, voronoi_amt=0.42, rim_pos=0.62),
        "gland_lumen": build_medical_solid_material(schema.MATERIAL_NAMES["gland_lumen"], base_lo=0.07, base_hi=0.14, rim_dark=0.03, ao_dist=0.035, roughness=0.86, emit_lift=0.03),
        "organ_wall": build_medical_solid_material(schema.MATERIAL_NAMES["organ_wall"], base_lo=0.38, base_hi=0.78, rim_dark=0.06, ao_dist=0.018, roughness=0.42, emit_lift=0.08, rim_pos=0.62),
        "organ_accent": build_medical_solid_material(schema.MATERIAL_NAMES["organ_accent"], base_lo=0.62, base_hi=0.95, rim_dark=0.09, ao_dist=0.015, roughness=0.34, emit_lift=0.14, rim_pos=0.66),
        "device_glass": build_xray_translucent_shell(schema.MATERIAL_NAMES["device_glass"], body_gray=0.70, rim_gray=0.96, alpha_mid=0.18, alpha_rim=0.88, emit_lift=0.22),
        "device_metal": build_medical_solid_material(schema.MATERIAL_NAMES["device_metal"], base_lo=0.46, base_hi=0.90, rim_dark=0.07, ao_dist=0.025, roughness=0.24, metallic=0.70, emit_lift=0.09, rim_pos=0.58),
        "mask_thickness": build_thickness_mask_material(schema.MATERIAL_NAMES["mask_thickness"]),
        "flow_s": build_flow_s_material(schema.MATERIAL_NAMES["flow_s"]),
        "growth": build_growth_material(schema.MATERIAL_NAMES["growth"]),
    }


def assign_mat(obj, mat) -> None:
    if obj is None or obj.type != "MESH" or mat is None:
        return
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def smooth_shade(obj) -> None:
    if obj is None or obj.type != "MESH":
        return
    for p in obj.data.polygons:
        p.use_smooth = True


def world_bbox(objs) -> Tuple[Vector, Vector]:
    mn = Vector((1e9, 1e9, 1e9))
    mx = Vector((-1e9, -1e9, -1e9))
    for o in objs:
        if o is None or o.type != "MESH":
            continue
        mw = o.matrix_world
        for corner in o.bound_box:
            w = mw @ Vector(corner)
            mn.x = min(mn.x, w.x); mn.y = min(mn.y, w.y); mn.z = min(mn.z, w.z)
            mx.x = max(mx.x, w.x); mx.y = max(mx.y, w.y); mx.z = max(mx.z, w.z)
    return mn, mx


def make_tube_from_points(name: str, points: List[Tuple[float, float, float]], radii: List[float], col, mat, bevel_res: int = 8, fill_caps: bool = True):
    curve_data = bpy.data.curves.new(name + "_curve", type="CURVE")
    curve_data.dimensions = "3D"
    curve_data.resolution_u = 12
    curve_data.bevel_depth = 1.0
    curve_data.bevel_resolution = bevel_res
    curve_data.use_fill_caps = fill_caps
    spline = curve_data.splines.new("NURBS")
    spline.points.add(len(points) - 1)
    for i, (pt, rad) in enumerate(zip(points, radii)):
        spline.points[i].co = (pt[0], pt[1], pt[2], 1.0)
        spline.points[i].radius = rad
    spline.use_endpoint_u = True
    tmp_obj = bpy.data.objects.new(name + "_tmp", curve_data)
    bpy.context.scene.collection.objects.link(tmp_obj)
    deps = bpy.context.evaluated_depsgraph_get()
    mesh = bpy.data.meshes.new_from_object(tmp_obj.evaluated_get(deps))
    mesh.name = name
    bpy.data.objects.remove(tmp_obj, do_unlink=True)
    bpy.data.curves.remove(curve_data)
    obj = bpy.data.objects.new(name, mesh)
    link_object_exclusively(obj, col)
    assign_mat(obj, mat)
    smooth_shade(obj)
    return obj


def make_uv_ellipsoid(name: str, center: Tuple[float, float, float], scale: Tuple[float, float, float], col, mat, rot_deg=(0.0, 0.0, 0.0), segments: int = 18, rings: int = 12):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=segments, v_segments=rings, radius=1.0)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = center
    obj.scale = scale
    obj.rotation_euler = tuple(math.radians(a) for a in rot_deg)
    link_object_exclusively(obj, col)
    assign_mat(obj, mat)
    smooth_shade(obj)
    return obj


def make_torus(name: str, center: Tuple[float, float, float], major_r: float, minor_r: float, col, mat, rot_deg=(0.0, 0.0, 0.0), maj_seg: int = 28, min_seg: int = 12):
    bm = bmesh.new()
    for i in range(maj_seg):
        theta = 2.0 * math.pi * i / maj_seg
        ct, st = math.cos(theta), math.sin(theta)
        for j in range(min_seg):
            phi = 2.0 * math.pi * j / min_seg
            cp, sp = math.cos(phi), math.sin(phi)
            bm.verts.new(((major_r + minor_r * cp) * ct, (major_r + minor_r * cp) * st, minor_r * sp))
    bm.verts.ensure_lookup_table()
    for i in range(maj_seg):
        ni = (i + 1) % maj_seg
        for j in range(min_seg):
            nj = (j + 1) % min_seg
            bm.faces.new((bm.verts[i * min_seg + j], bm.verts[ni * min_seg + j], bm.verts[ni * min_seg + nj], bm.verts[i * min_seg + nj]))
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = center
    obj.rotation_euler = tuple(math.radians(a) for a in rot_deg)
    link_object_exclusively(obj, col)
    assign_mat(obj, mat)
    smooth_shade(obj)
    return obj


def _import_glb_meshes(glb_path: str) -> List[object]:
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=glb_path)
    added = [o for o in bpy.data.objects if o not in before]
    bpy.context.view_layer.update()
    meshes: List[object] = []
    empties: List[object] = []
    for o in added:
        if o.type == "MESH":
            wm = o.matrix_world.copy()
            o.parent = None
            o.matrix_world = wm
            meshes.append(o)
        else:
            empties.append(o)
    for e in empties:
        bpy.data.objects.remove(e, do_unlink=True)
    bpy.context.view_layer.update()
    return meshes


def _apply_rigid_xform(objs: List[object], pivot_src: Vector, pivot_dst: Vector, scale: float) -> None:
    xform = Matrix.Translation(pivot_dst) @ Matrix.Scale(scale, 4) @ Matrix.Translation(-pivot_src)
    for o in objs:
        o.matrix_world = xform @ o.matrix_world
    bpy.context.view_layer.update()


def _create_breast_morph_lattice(name: str, objs: List[object], col) -> object:
    mn, mx = world_bbox(objs)
    pad = Vector((0.012, 0.012, 0.012))
    mn -= pad
    mx += pad
    center = 0.5 * (mn + mx)
    size = mx - mn

    lat_data = bpy.data.lattices.new(name)
    lat_data.points_u = 3
    lat_data.points_v = 3
    lat_data.points_w = 3
    lat_obj = bpy.data.objects.new(name, lat_data)
    lat_obj.location = center
    lat_obj.scale = (max(0.02, size.x), max(0.02, size.y), max(0.02, size.z))
    link_object_exclusively(lat_obj, col)

    basis = lat_obj.shape_key_add(name="Basis")
    for key_name, (sx, sy, sz, droop) in (
        ("Cup_B", (0.80, 0.72, 0.80,  0.05)),
        ("Cup_C", (0.90, 0.85, 0.90,  0.02)),
        ("Cup_D", (1.00, 1.00, 1.00,  0.00)),
        ("Cup_F", (1.08, 1.14, 1.10, -0.04)),
        ("Cup_G", (1.14, 1.24, 1.16, -0.07)),
        ("Cup_H", (1.16, 1.24, 1.18, -0.06)),
        ("Cup_I", (1.20, 1.30, 1.22, -0.08)),
        ("Cup_J", (1.24, 1.36, 1.26, -0.10)),
        ("Cup_K", (1.28, 1.42, 1.30, -0.12)),
        ("Cup_L", (1.32, 1.48, 1.34, -0.14)),
        ("Shape_Round", (1.04, 1.06, 1.02,  0.03)),
        ("Shape_Perky", (0.96, 1.10, 0.98,  0.08)),
        ("Shape_Heavy", (1.06, 1.04, 1.10, -0.11)),
    ):
        sk = lat_obj.shape_key_add(name=key_name)
        sk.value = 0.0
        for idx, pt in enumerate(basis.data):
            p = pt.co
            w_ant = max(0.0, min(1.0, (0.5 - p.y)))
            nx = p.x * (1.0 + (sx - 1.0) * w_ant)
            ny = 0.5 - (0.5 - p.y) * sy
            nz = p.z * (1.0 + (sz - 1.0) * w_ant) + droop * w_ant
            sk.data[idx].co = Vector((nx, ny, nz))

    for o in objs:
        mod = o.modifiers.new(name="CupMorph_Lattice", type="LATTICE")
        mod.object = lat_obj
    bpy.context.view_layer.update()
    return lat_obj


def import_hra_mammary(hra_dir: str, cols: Dict[str, object], mats: Dict[str, object], body) -> Dict[str, Tuple[float, float, float]]:
    _clear_collection(cols["Mammary_L"])
    _clear_collection(cols["Mammary_R"])

    glbs = {
        "L": os.path.join(hra_dir, "3d-vh-f-mammary-gland-l.glb"),
        "R": os.path.join(hra_dir, "3d-vh-f-mammary-gland-r.glb"),
    }
    imported: Dict[str, List[object]] = {}
    for side, path in glbs.items():
        if not os.path.isfile(path):
            raise FileNotFoundError(f"Missing HRA mammary GLB: {path}")
        meshes = _import_glb_meshes(path)
        for m in meshes:
            link_object_exclusively(m, cols[f"Mammary_{side}"])
            smooth_shade(m)
            nm = m.name.lower()
            if "fat" in nm:
                assign_mat(m, mats["adipose"])
            elif "suspensory_ligament" in nm:
                assign_mat(m, mats["pectoral_muscle"])
            elif "lactiferous_duct" in nm or "lactiferous_sinus" in nm or "nipple" in nm or "areola" in nm:
                assign_mat(m, mats["organ_accent"])
            else:
                assign_mat(m, mats["organ_wall"])
        imported[side] = meshes

    all_hra = imported["L"] + imported["R"]
    hmn, hmx = world_bbox(all_hra)
    hra_cx = 0.5 * (hmn.x + hmx.x)
    l_nip_obj = bpy.data.objects.get("VH_F_nipple_L")
    r_nip_obj = bpy.data.objects.get("VH_F_nipple_R")
    n_mn, n_mx = world_bbox([l_nip_obj, r_nip_obj])
    hra_nip_z = 0.5 * (n_mn.z + n_mx.z)
    hra_nip_y = n_mn.y

    if body is not None:
        bmn, bmx = world_bbox([body])
        bh = bmx.z - bmn.z
        b_cx = 0.5 * (bmn.x + bmx.x)
        chest_pts = [
            body.matrix_world @ v.co
            for v in body.data.vertices
            if (bmn.z + bh * 0.68) <= (body.matrix_world @ v.co).z <= (bmn.z + bh * 0.77)
            and 0.03 <= abs((body.matrix_world @ v.co).x - b_cx) <= 0.14
            and (body.matrix_world @ v.co).y < 0.0
        ]
        if chest_pts:
            target_y = min(p.y for p in chest_pts) - 0.015
            target_z = sum(p.z for p in chest_pts) / len(chest_pts)
        else:
            target_y, target_z = -0.195, bmn.z + bh * 0.725
    else:
        b_cx, target_y, target_z = 0.0, -0.195, 1.14

    _apply_rigid_xform(all_hra, Vector((hra_cx, hra_nip_y, hra_nip_z)), Vector((b_cx, target_y, target_z)), scale=0.96)
    _create_breast_morph_lattice("Lattice_Breast_L", imported["L"], cols["Mammary_L"])

    nipple_pos: Dict[str, Tuple[float, float, float]] = {}
    for side, nm in (("L", "VH_F_nipple_L"), ("R", "VH_F_nipple_R")):
        o = bpy.data.objects.get(nm)
        if o is not None:
            mn, mx = world_bbox([o])
            nipple_pos[side] = (0.5 * (mn.x + mx.x), mn.y, 0.5 * (mn.z + mx.z))
    return nipple_pos


def import_hra_pelvis(hra_dir: str, cols: Dict[str, object], mats: Dict[str, object]) -> Dict[str, float]:
    _clear_collection(cols["Pelvis_Female"])
    _clear_collection(cols["Pelvis_Urinary"])
    _clear_collection(cols["Pelvis_Digestive"])
    for obj in list(cols["Skeleton"].objects):
        if obj.name.startswith("VH_F_"):
            bpy.data.objects.remove(obj, do_unlink=True)

    z_sac = bpy.data.objects.get("Sacrum")
    z_pub = bpy.data.objects.get("Pubic symphysis")
    if z_sac is not None and z_pub is not None:
        smn, smx = world_bbox([z_sac])
        pmn, pmx = world_bbox([z_pub])
        dst_pivot = Vector((0.5 * (smn.x + smx.x), 0.5 * (pmn.y + smx.y), 0.5 * (pmn.z + smx.z)))
        dst_span = max(0.10, smx.y - pmn.y)
    else:
        dst_pivot = Vector((0.0, -0.04, 0.83))
        dst_span = 0.14

    all_pelv: List[object] = []

    ut_meshes = _import_glb_meshes(os.path.join(hra_dir, "3d-vh-f-uterus.glb"))
    for m in ut_meshes:
        link_object_exclusively(m, cols["Pelvis_Female"])
        smooth_shade(m)
        nm = m.name.lower()
        assign_mat(m, mats["organ_accent"] if ("cervix" in nm or "os" in nm or "fundus" in nm) else mats["organ_wall"])
    all_pelv.extend(ut_meshes)

    for fn in ("3d-vh-f-ovary-l.glb", "3d-vh-f-ovary-r.glb", "3d-vh-f-fallopian-tube-l.glb", "3d-vh-f-fallopian-tube-r.glb"):
        ms = _import_glb_meshes(os.path.join(hra_dir, fn))
        for m in ms:
            link_object_exclusively(m, cols["Pelvis_Female"])
            smooth_shade(m)
            assign_mat(m, mats["organ_accent"] if "ovary" in fn else mats["organ_wall"])
        all_pelv.extend(ms)

    bl_meshes = _import_glb_meshes(os.path.join(hra_dir, "3d-vh-f-urinary-bladder.glb"))
    for m in bl_meshes:
        link_object_exclusively(m, cols["Pelvis_Urinary"])
        smooth_shade(m)
        assign_mat(m, mats["organ_wall"])
    all_pelv.extend(bl_meshes)

    li_meshes = _import_glb_meshes(os.path.join(hra_dir, "3d-sbu-f-large-intestine.glb"))
    for m in li_meshes:
        if m.name in ("VH_F_rectum", "VH_F_sigmoid_colon"):
            link_object_exclusively(m, cols["Pelvis_Digestive"])
            smooth_shade(m)
            assign_mat(m, mats["organ_wall"])
            all_pelv.append(m)
        else:
            bpy.data.objects.remove(m, do_unlink=True)

    pv_meshes = _import_glb_meshes(os.path.join(hra_dir, "3d-vh-f-pelvis.glb"))
    hra_sac = next((m for m in pv_meshes if m.name == "VH_F_sacrum"), None)
    hra_pub = next((m for m in pv_meshes if "pubis_compact_bone_L" in m.name), None)
    if hra_sac is not None and hra_pub is not None:
        h_smn, h_smx = world_bbox([hra_sac])
        h_pmn, h_pmx = world_bbox([hra_pub])
        src_pivot = Vector((0.5 * (h_smn.x + h_smx.x), 0.5 * (h_pmn.y + h_pmx.y), 0.5 * (h_pmn.z + h_pmx.z)))
        src_span = max(0.10, h_smx.y - h_pmn.y)
        scale = max(0.75, min(1.05, dst_span / src_span))
    else:
        src_pivot, scale = Vector((-0.01, 0.06, 0.04)), 0.88

    for m in pv_meshes:
        bpy.data.objects.remove(m, do_unlink=True)

    _apply_rigid_xform(all_pelv, src_pivot, dst_pivot, scale)

    cvj = bpy.data.objects.get("VH_F_cervicovaginal_junction")
    cmn_z = 0.0
    if cvj is not None:
        cmn, cmx = world_bbox([cvj])
        cmn_z = cmn.z
        cc = 0.5 * (cmn + cmx)
        make_tube_from_points(
            "Vagina_Canal",
            [
                (cc.x, cc.y + 0.002, cmn.z + 0.008),
                (cc.x, cc.y - 0.004, cmn.z - 0.022),
                (cc.x, cc.y - 0.012, cmn.z - 0.052),
                (cc.x, cc.y - 0.018, cmn.z - 0.072),
            ],
            [0.010, 0.0105, 0.0095, 0.0075],
            cols["Pelvis_Female"],
            mats["organ_wall"],
        )

    for b_obj in cols["Skeleton"].objects:
        if b_obj.type == "MESH":
            assign_mat(b_obj, mats["bone_section"])
    for m_obj in cols["Pelvis_Male"].objects:
        if m_obj.type == "MESH":
            assign_mat(m_obj, mats["organ_accent"] if m_obj.name in ("Glans penis", "Prostate") else mats["organ_wall"])

    b_mn, b_mx = world_bbox(bl_meshes)
    u_mn, u_mx = world_bbox(ut_meshes)
    r_obj = bpy.data.objects.get("VH_F_rectum")
    r_mn, r_mx = world_bbox([r_obj]) if r_obj else (u_mn, u_mx)
    return {
        "cx": 0.5 * (u_mn.x + u_mx.x),
        "bladder_y": 0.5 * (b_mn.y + b_mx.y),
        "bladder_z": 0.5 * (b_mn.z + b_mx.z),
        "womb_y": 0.5 * (u_mn.y + u_mx.y),
        "womb_z": 0.5 * (u_mn.z + u_mx.z),
        "rect_y": 0.5 * (r_mn.y + r_mx.y),
        "rect_z": 0.5 * (r_mn.z + r_mx.z),
        "vag_bot_z": (cmn_z - 0.072) if cvj is not None else (u_mn.z - 0.070),
    }


def rebuild_overlays_and_tools(cols: Dict[str, object], mats: Dict[str, object], pelvis_ref: Dict[str, float], nipple_pos: Dict[str, Tuple[float, float, float]]) -> None:
    ov_col = cols["Overlays_Devices"]
    tool_col = cols["Tool_Slot"]
    _clear_collection(ov_col)
    _clear_collection(tool_col)

    make_tube_from_points("Overlay_IUD_Stem", [(0.0, 0.0, -0.044), (0.0, 0.0, 0.032)], [0.0065, 0.0065], ov_col, mats["device_metal"])
    make_tube_from_points("Overlay_IUD_Arms", [(-0.044, 0.0, 0.032), (0.0, 0.0, 0.032), (0.044, 0.0, 0.032)], [0.0065, 0.008, 0.0065], ov_col, mats["device_metal"])
    make_torus("Overlay_IUD_Coil", (0.0, 0.0, -0.012), 0.012, 0.0036, ov_col, mats["organ_accent"], maj_seg=20, min_seg=8)
    make_tube_from_points("Overlay_IUD_String", [(0.0, 0.0, -0.044), (0.010, 0.0, -0.072), (-0.004, 0.0, -0.092)], [0.0022, 0.0022, 0.0018], ov_col, mats["device_metal"])

    make_torus("Overlay_OralGag_Ring", (0.0, 0.0, 0.0), 0.034, 0.0085, ov_col, mats["device_metal"], rot_deg=(0.0, 90.0, 0.0))
    make_uv_ellipsoid("Overlay_OralGag_Pad", (0.0, -0.034, 0.0), (0.014, 0.012, 0.022), ov_col, mats["organ_wall"])
    make_tube_from_points("Overlay_OralGag_Strap", [(0.0, -0.034, 0.0), (0.052, -0.028, 0.0), (0.088, 0.0, 0.0)], [0.008, 0.007, 0.007], ov_col, mats["organ_wall"])

    for i, (ex, ey, ez, er) in enumerate((
        (0.0,  0.000,  0.000, 0.022),
        (0.0, -0.026,  0.018, 0.018),
        (0.0,  0.024,  0.016, 0.019),
        (0.0, -0.020, -0.022, 0.017),
        (0.0,  0.022, -0.020, 0.016),
        (0.0,  0.000,  0.032, 0.015),
        (0.0,  0.002, -0.032, 0.015),
    )):
        make_uv_ellipsoid(f"Overlay_InsectEgg_{i}", (ex, ey, ez), (er * 0.95, er * 0.88, er * 1.18), ov_col, mats["organ_wall"], segments=18, rings=12)
        make_uv_ellipsoid(f"Overlay_InsectEggCore_{i}", (ex, ey - 0.004, ez), (er * 0.42, er * 0.40, er * 0.56), ov_col, mats["gland_lumen"], segments=12, rings=8)

    l_nip = nipple_pos.get("L", (0.095, -0.20, 1.14))
    make_tube_from_points(
        "Tool_BreastPump_Funnel_L",
        [
            (l_nip[0], l_nip[1] + 0.012, l_nip[2]),
            (l_nip[0], l_nip[1] - 0.014, l_nip[2]),
            (l_nip[0], l_nip[1] - 0.048, l_nip[2]),
            (l_nip[0], l_nip[1] - 0.072, l_nip[2]),
        ],
        [0.030, 0.015, 0.0085, 0.007],
        tool_col,
        mats["device_glass"],
        fill_caps=False,
    )
    make_torus("Tool_BreastPump_Collar_L", (l_nip[0], l_nip[1] - 0.016, l_nip[2]), 0.016, 0.0035, tool_col, mats["device_metal"], rot_deg=(90.0, 0.0, 0.0))

    wx, wy, wz = pelvis_ref["cx"], pelvis_ref["womb_y"], pelvis_ref["womb_z"]
    vz = pelvis_ref["vag_bot_z"]
    make_tube_from_points(
        "Tool_UterineProbe",
        [(wx, wy - 0.012, vz - 0.018), (wx, wy - 0.004, vz + 0.034), (wx, wy + 0.002, wz - 0.012), (wx, wy - 0.006, wz + 0.012)],
        [0.0065, 0.0045, 0.0045, 0.0075],
        tool_col,
        mats["device_metal"],
    )
    ry, rz = pelvis_ref["rect_y"], pelvis_ref["rect_z"]
    make_tube_from_points(
        "Tool_AnalPlug",
        [(wx, ry + 0.006, rz - 0.076), (wx, ry + 0.005, rz - 0.056), (wx, ry + 0.003, rz - 0.034), (wx, ry + 0.002, rz - 0.008), (wx, ry + 0.002, rz + 0.012)],
        [0.022, 0.0075, 0.019, 0.021, 0.0055],
        tool_col,
        mats["device_metal"],
    )


def setup_cameras(cam_col, nipple_pos: Dict[str, Tuple[float, float, float]], pelvis_ref: Dict[str, float]) -> None:
    l_objs = [o for o in bpy.data.collections["Mammary_L"].objects if o.type == "MESH"]
    r_objs = [o for o in bpy.data.collections["Mammary_R"].objects if o.type == "MESH"]
    if l_objs and r_objs:
        fmn, fmx = world_bbox(l_objs + r_objs)
        lmn, lmx = world_bbox(l_objs)
        chest_cx = 0.5 * (fmn.x + fmx.x)
        chest_z = 0.5 * (fmn.z + fmx.z)
        front_scale = max(fmx.x - fmn.x, fmx.z - fmn.z) * 1.18
        side_y = 0.5 * (lmn.y + lmx.y) - 0.015
        side_z = 0.5 * (lmn.z + lmx.z)
        side_scale = max(lmx.y - lmn.y, lmx.z - lmn.z) * 1.24
    else:
        chest_cx, chest_z, front_scale = 0.0, 1.16, 0.30
        side_y, side_z, side_scale = -0.14, 1.16, 0.22

    y_pelv = pelvis_ref["womb_y"] - 0.022
    z_pelv = pelvis_ref["womb_z"] - 0.032

    mand = bpy.data.objects.get("Mandible")
    front = bpy.data.objects.get("Frontal bone")
    if mand is not None and front is not None:
        mmn, mmx = world_bbox([mand, front])
        y_head = 0.5 * (mmn.y + mmx.y)
        z_head = 0.5 * (mmn.z + mmx.z) - 0.01
    else:
        y_head, z_head = -0.09, 1.46

    overrides = {
        "Cam_BreastFront": {"location": (chest_cx, -2.0, chest_z), "ortho_scale": front_scale},
        "Cam_BreastSide_L": {"location": (2.0, side_y, side_z), "ortho_scale": side_scale},
        "Cam_PelvisSide": {"location": (2.0, y_pelv, z_pelv), "ortho_scale": 0.28},
        "Cam_HeadSide": {"location": (2.0, y_head, z_head), "ortho_scale": 0.26},
    }
    for spec in schema.CAMERA_SPECS.values():
        cam_obj = bpy.data.objects.get(spec.name)
        if cam_obj is None:
            cam_obj = bpy.data.objects.new(spec.name, bpy.data.cameras.new(spec.name))
        cam_obj.data.type = "ORTHO"
        ov = overrides.get(spec.name, {})
        cam_obj.data.ortho_scale = ov.get("ortho_scale", spec.ortho_scale)
        cam_obj.data.clip_start = 0.01
        cam_obj.data.clip_end = 20.0
        cam_obj.location = ov.get("location", spec.location)
        cam_obj.rotation_euler = tuple(math.radians(a) for a in spec.rotation_deg)
        link_object_exclusively(cam_obj, cam_col)

    ov_cam = bpy.data.objects.get("Cam_Overlay")
    if ov_cam is None:
        ov_cam = bpy.data.objects.new("Cam_Overlay", bpy.data.cameras.new("Cam_Overlay"))
    ov_cam.data.type = "ORTHO"
    ov_cam.data.ortho_scale = 0.14
    ov_cam.location = (0.0, -1.0, 0.0)
    ov_cam.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    link_object_exclusively(ov_cam, cam_col)


def setup_anchors(anchor_col, nipple_pos: Dict[str, Tuple[float, float, float]]) -> None:
    l_pos = nipple_pos.get("L", schema.ANCHOR_SPECS["Anchor_Nipple_L"])
    r_pos = nipple_pos.get("R", schema.ANCHOR_SPECS["Anchor_Nipple_R"])
    for name, loc in (("Anchor_Nipple", l_pos), ("Anchor_Nipple_L", l_pos), ("Anchor_Nipple_R", r_pos)):
        obj = bpy.data.objects.get(name)
        if obj is None:
            obj = bpy.data.objects.new(name, None)
            obj.empty_display_type = "ARROWS"
            obj.empty_display_size = 0.03
        obj.location = loc
        obj.rotation_euler = (math.radians(90.0), 0.0, 0.0)
        link_object_exclusively(obj, anchor_col)


def upgrade_with_hra(hra_dir: str = DEFAULT_HRA_DIR, output_path: Optional[str] = None) -> dict:
    scene = bpy.context.scene
    backend = configure_cycles_gpu(scene)
    cols = {name: ensure_collection(name) for name in schema.CORE_COLLECTIONS}
    setup_studio_lights(cols["Lights_XRay"])
    mats = setup_materials()

    body = bpy.data.objects.get("MPFB_Body_Shell")
    if body is not None:
        assign_mat(body, mats["soft_tissue"])
    for h_obj in cols["Head_Oral"].objects:
        if h_obj.type == "MESH":
            assign_mat(h_obj, mats["organ_wall"])

    nipple_pos = import_hra_mammary(hra_dir, cols, mats, body)
    pelvis_ref = import_hra_pelvis(hra_dir, cols, mats)
    rebuild_overlays_and_tools(cols, mats, pelvis_ref, nipple_pos)
    setup_cameras(cols["Cameras_XRay"], nipple_pos, pelvis_ref)
    setup_anchors(cols["Anchors_XRay"], nipple_pos)

    bpy.context.view_layer.update()
    if output_path:
        bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(output_path))
    return {
        "cycles_backend": backend,
        "hra_dir": hra_dir,
        "pelvis_ref": {k: round(float(v), 4) for k, v in pelvis_ref.items()},
        "nipple_pos": {k: [round(float(x), 4) for x in v] for k, v in nipple_pos.items()},
    }


def main() -> None:
    args = parse_args()
    info = upgrade_with_hra(hra_dir=args.hra_dir, output_path=args.output)
    print(f"[init_human_master] Done: {info}")


if __name__ == "__main__":
    main()
