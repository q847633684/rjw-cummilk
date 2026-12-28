"""Shared schema & naming conventions for X-Ray 2.0 Human_Master.blend pipeline.

Aligned with xrayv2_blender3d_design_spec.md and C# MilkCum.UI.XRayV2Renderer.
Updated for Blender 5.3.1 + MPFB2 + Z-Anatomy 2023 Startup.blend (exact allowlist import).
Pure Python (no bpy dependency) so both Blender and offline validation tools can import it.
"""

from __future__ import annotations

from dataclasses import dataclass
from typing import Dict, List, Tuple

# Core collections inside Human_Master.blend (spec §4.1)
CORE_COLLECTIONS: List[str] = [
    "Body_Shell",
    "Skeleton",
    "Head_Oral",
    "Mammary_L",
    "Mammary_R",
    "Pelvis_Urinary",
    "Pelvis_Female",
    "Pelvis_Digestive",
    "Pelvis_Male",
    "Overlays_Devices",
    "Tool_Slot",
    "Cameras_XRay",
    "Anchors_XRay",
    "Lights_XRay",
    "ZAnatomy_Staging",
]

# Output asset subdirectories under Assets/XRayV2/
ASSET_DIRS: Tuple[str, ...] = (
    "Pelvis",
    "Mammary",
    "Nipples",
    "Areolas",
    "Head",
    "FullBody",
    "Tools",
    "Overlays",
    "FX",
)

# Z-Anatomy label object suffixes observed in Z-Anatomy/__init__.py
ZANATOMY_LABEL_SUFFIXES: Tuple[str, ...] = ("-txt", ".t", ".j", ".g")

# Z-Anatomy source collections (kept for CLI reference; allowlist import avoids loading 7184 objs)
ZANATOMY_SOURCE_COLLECTIONS: Tuple[str, ...] = (
    ".Skeletal system",
    ".Visceral systems",
)

# Exact mesh allowlist verified against Z-Anatomy 2023 Startup.blend (no vascular/nerve clutter).
# Note: Z-Anatomy 2023 is a male anatomical specimen; female reproductive structures and rectum
# tube are procedurally sculpted inside Human_Master.blend to seamlessly align with these bones/organs.
ZANATOMY_EXACT_MESH_ALLOWLIST: Dict[str, List[str]] = {
    "Skeleton": [
        "Sacrum",
        "Coccyx",
        "Hip bone.r",
        "Hip bone.l",
        "Pubic symphysis",
        "Manubrium of sternum",
        "Body of sternum",
        "Xiphoid process",
        "Mandible",
        "Maxilla.r",
        "Maxilla.l",
        "Frontal bone",
        "Parietal bone.r",
        "Parietal bone.l",
        "Occipital bone",
        "Temporal bone.r",
        "Temporal bone.l",
        "Vertebra L1",
        "Vertebra L2",
        "Vertebra L3",
        "Vertebra L4",
        "Vertebra L5",
        "Vertebra T1",
        "Vertebra T2",
        "Vertebra T3",
        "Vertebra T4",
        "Vertebra T5",
        "Vertebra T6",
        "Vertebra T7",
        "Vertebra T8",
        "Vertebra T9",
        "Vertebra T10",
        "Vertebra T11",
        "Vertebra T12",
        "Vertebra C1",
        "Vertebra C2",
        "Vertebra C3",
        "Vertebra C4",
        "Vertebra C5",
        "Vertebra C6",
        "Vertebra C7",
        "First rib.r",
        "First rib.l",
        "Second rib.r",
        "Second rib.l",
        "Third rib.r",
        "Third rib.l",
        "Fourth rib.r",
        "Fourth rib.l",
        "Fifth rib.r",
        "Fifth rib.l",
        "Sixth rib.r",
        "Sixth rib.l",
        "Seventh rib.r",
        "Seventh rib.l",
        "Eighth rib.r",
        "Eighth rib.l",
        "Ninth rib.r",
        "Ninth rib.l",
        "Tenth rib.r",
        "Tenth rib.l",
        "Eleventh rib.r",
        "Eleventh rib.l",
        "Twelfth rib.r",
        "Twelfth rib.l",
        "Clavicle.r",
        "Clavicle.l",
        "Femur.r",
        "Femur.l",
    ],
    "Pelvis_Urinary": [
        "Urinary bladder",
        "Urethra",
        "Ureter.r",
        "Ureter.l",
    ],
    "Pelvis_Male": [
        "Prostate",
        "Testis.r",
        "Testis.l",
        "Epididymis.r",
        "Epididymis.l",
        "Ductus deferens.r",
        "Ductus deferens.l",
        "Seminal gland.r",
        "Seminal gland.l",
        "Glans penis",
        "Corpus spongiosum of penis",
        "Corpus cavernosum of penis",
    ],
    "Pelvis_Digestive": [
        "Sigmoid colon",
        "External anal sphincter.r",
        "External anal sphincter.l",
    ],
    "Head_Oral": [
        "Tongue",
        "Oropharynx",
        "Nasopharynx",
        "Laryngopharynx",
        "Trachea",
        "Oesophagus",
    ],
}

# Keyword fallback routing for non-exact imports
ZANATOMY_KEYWORD_ROUTING: List[Tuple[str, Tuple[str, ...]]] = [
    ("Pelvis_Urinary", ("bladder", "urinary", "ureter", "urethra", "vesica")),
    (
        "Pelvis_Female",
        ("uterus", "uterine", "ovary", "ovarian", "fallopian", "vagina", "vaginal", "cervix", "vulva", "clitoris", "endometrium"),
    ),
    (
        "Pelvis_Male",
        ("prostate", "testis", "testicle", "epididymis", "ductus deferens", "vas deferens", "seminal gland", "seminal vesicle", "penis", "corpus cavernosum", "corpus spongiosum"),
    ),
    ("Pelvis_Digestive", ("rectum", "rectal", "anal sphincter", "sigmoid colon")),
    ("Head_Oral", ("tongue", "pharynx", "larynx", "palate", "trachea", "oesophagus", "esophagus")),
    (
        "Skeleton",
        ("bone", "skull", "cranium", "mandible", "maxilla", "vertebra", "sacrum", "coccyx", "rib", "sternum", "clavicle", "hip bone", "femur"),
    ),
]


@dataclass(frozen=True)
class CameraSpec:
    name: str
    resolution: Tuple[int, int]
    location: Tuple[float, float, float]
    rotation_deg: Tuple[float, float, float]
    ortho_scale: float
    description: str


# Standard orthographic camera rig (Z-up, character faces -Y, height ~1.70m, origin at feet Z=0).
# For sagittal side cameras placed at +X looking toward -X (rotation 90,0,90):
#   screen LEFT = -Y (anterior: bladder, breast apex, face nose)
#   screen RIGHT = +Y (posterior: rectum, spine, back of head)
# Matches RimWorld X-Ray convention: "← Anterior | Sagittal Cutaway | Posterior →".
CAMERA_SPECS: Dict[str, CameraSpec] = {
    "Cam_FullBody": CameraSpec(
        name="Cam_FullBody",
        resolution=(512, 1024),
        location=(0.0, -3.0, 0.86),
        rotation_deg=(90.0, 0.0, 0.0),
        ortho_scale=1.84,
        description="Full-body front X-Ray overview",
    ),
    "Cam_BreastFront": CameraSpec(
        name="Cam_BreastFront",
        resolution=(512, 512),
        location=(0.0, -2.0, 1.24),
        rotation_deg=(90.0, 0.0, 0.0),
        ortho_scale=0.40,
        description="Front dual-breast overview (default view + LOD thumbnail)",
    ),
    "Cam_BreastSide_L": CameraSpec(
        name="Cam_BreastSide_L",
        resolution=(512, 512),
        location=(2.0, -0.10, 1.24),
        rotation_deg=(90.0, 0.0, 90.0),
        ortho_scale=0.28,
        description="Left breast sagittal cutaway (apex faces RIGHT when rotated -90Z; or LEFT on +90Z)",
    ),
    "Cam_PelvisFront": CameraSpec(
        name="Cam_PelvisFront",
        resolution=(536, 604),
        location=(0.0, -2.0, 0.86),
        rotation_deg=(90.0, 0.0, 0.0),
        ortho_scale=0.38,
        description="Pelvis front orthographic view",
    ),
    "Cam_PelvisSide": CameraSpec(
        name="Cam_PelvisSide",
        resolution=(536, 604),
        location=(2.0, 0.0, 0.86),
        rotation_deg=(90.0, 0.0, 90.0),
        ortho_scale=0.34,
        description="Pelvis sagittal cutaway (anterior left, posterior right)",
    ),
    "Cam_HeadSide": CameraSpec(
        name="Cam_HeadSide",
        resolution=(512, 512),
        location=(2.0, -0.02, 1.54),
        rotation_deg=(90.0, 0.0, 90.0),
        ortho_scale=0.30,
        description="Head / oral / pharyngeal sagittal cutaway (face left, spine right)",
    ),
    "Cam_Linked": CameraSpec(
        name="Cam_Linked",
        resolution=(640, 525),
        location=(2.4, 0.0, 0.86),
        rotation_deg=(90.0, 0.0, 90.0),
        ortho_scale=0.72,
        description="Paired linked-catheter dual-pelvis wide shot",
    ),
}

# Standard anchor empties exported to Mammary/anchors_nipple.json
ANCHOR_SPECS: Dict[str, Tuple[float, float, float]] = {
    "Anchor_Nipple": (0.095, -0.155, 1.24),
    "Anchor_Nipple_L": (0.095, -0.155, 1.24),
    "Anchor_Nipple_R": (-0.095, -0.155, 1.24),
}

# RGB mask channel semantic contracts (spec §2.3)
MASK_CHANNEL_PROFILES: Dict[str, Dict[str, str]] = {
    "pelvis": {
        "r": "Bladder cavity + 3D ray thickness",
        "g": "Uterus cavity + thickness (also Womb overlay clip mask)",
        "b": "Rectum + sigmoid cavity + thickness",
    },
    "linked": {
        "r": "Male bladder cavity",
        "g": "Female bladder cavity",
        "b": "Catheter lumen core",
    },
    "breast_front": {
        "r": "Left breast hotspot & fluid mask",
        "g": "Right breast hotspot & fluid mask",
        "b": "Unused (0)",
    },
    "breast_side_l": {
        "r": "Lactiferous sinus (foremilk / shallow reservoir)",
        "g": "Alveolar lobules (hindmilk / deep reservoir)",
        "b": "Lactiferous ducts (flow highlight / clog locator)",
    },
    "head_side": {
        "r": "Oral cavity",
        "g": "Pharynx",
        "b": "Airway / esophagus",
    },
}

# Standard neutral X-Ray & linear data materials created by init_human_master.py
MATERIAL_NAMES: Dict[str, str] = {
    "soft_tissue": "Mat_XRay_SoftTissue",
    "skeleton": "Mat_XRay_Skeleton",
    "bone_section": "Mat_XRay_BoneSection",
    "pectoral_muscle": "Mat_XRay_PectoralMuscle",
    "gland_lumen": "Mat_XRay_GlandLumen",
    "adipose": "Mat_XRay_Adipose",
    "organ_wall": "Mat_XRay_OrganWall",
    "organ_accent": "Mat_XRay_OrganAccent",
    "device_glass": "Mat_XRay_DeviceGlass",
    "device_metal": "Mat_XRay_DeviceMetal",
    "mask_thickness": "Mat_Data_ThicknessMask",
    "flow_s": "Mat_Data_FlowS",
    "growth": "Mat_Data_Growth",
}

# 10 RimWorld cup tags & 4 breast shape variants
CUP_TAGS: Tuple[str, ...] = ("B", "C", "D", "F", "G", "H", "I", "J", "K", "L")
BREAST_SHAPES: Tuple[str, ...] = ("Teardrop", "Round", "Perky", "Heavy")


def route_zanatomy_object_name(obj_name: str) -> str:
    """Return the target Human_Master.blend collection for a Z-Anatomy mesh name."""
    for col_name, names in ZANATOMY_EXACT_MESH_ALLOWLIST.items():
        if obj_name in names:
            return col_name
    low = obj_name.lower()
    for collection_name, keywords in ZANATOMY_KEYWORD_ROUTING:
        for kw in keywords:
            if kw in low:
                return collection_name
    return "ZAnatomy_Staging"


def is_zanatomy_label_object(obj_name: str) -> bool:
    return any(suffix in obj_name for suffix in ZANATOMY_LABEL_SUFFIXES)


def half_resolution(res: Tuple[int, int]) -> Tuple[int, int]:
    """Spec §2.4: data maps (Mask / FlowS / Growth) use 1/2 resolution."""
    return (max(64, int(res[0]) // 2), max(64, int(res[1]) // 2))
