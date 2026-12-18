import re
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(r"C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods\rjw-cummilk-main")
TEXTURES = ROOT / "Textures"

def path_exists(tex_path: str) -> bool:
    base = TEXTURES / Path(tex_path.replace("/", "\\"))
    if base.with_suffix(".png").exists() or base.with_suffix(".dds").exists():
        return True
    for suf in ("_a", "_b", "_c", "_north", "_south", "_east", "_west"):
        p = Path(str(base) + suf)
        if p.with_suffix(".png").exists() or p.with_suffix(".dds").exists():
            return True
    parent = base.parent
    stem = base.name
    if parent.is_dir():
        for f in parent.iterdir():
            if f.stem == stem or f.stem.startswith(stem + "_"):
                if f.suffix.lower() in (".png", ".dds"):
                    return True
    return False

def collect_paths(xml_path: Path):
    out = []
    try:
        tree = ET.parse(xml_path)
    except ET.ParseError as e:
        return [(str(xml_path), "PARSE", str(e))]
    def_name = ""
    for elem in tree.getroot().iter():
        if elem.tag == "defName" and elem.text:
            def_name = elem.text.strip()
        for child in elem:
            if child.tag in ("texPath", "wornGraphicPath") and child.text:
                out.append((def_name, child.tag, child.text.strip()))
    return out

missing, rag = [], []
for xml in sorted(ROOT.rglob("*.xml")):
    if "Languages" in xml.parts and "DefInjected" in xml.parts:
        continue
    rel = xml.relative_to(ROOT)
    for def_name, kind, tex in collect_paths(xml):
        if "Rag" in tex:
            rag.append((str(rel), def_name, kind, tex))
        if tex.startswith("Things/Item/Resource/"):
            continue
        if not path_exists(tex):
            missing.append((str(rel), def_name, kind, tex))
print("=== MISSING ===")
for row in missing:
    print("\t".join(row))
print("Total missing:", len(missing))
print("=== RAG ===")
for row in rag:
    print("\t".join(row))
