import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent


def collect_texture_roots() -> list[Path]:
    roots: list[Path] = []
    main_tex = ROOT / "Textures"
    if main_tex.is_dir():
        roots.append(main_tex)
    for group in ("Integrations", "Mods"):
        group_dir = ROOT / group
        if not group_dir.is_dir():
            continue
        for sub in sorted(group_dir.iterdir()):
            tex = sub / "Textures"
            if tex.is_dir():
                roots.append(tex)
    return roots


TEXTURE_ROOTS = collect_texture_roots()
VANILLA_PREFIXES = (
    "things/item/resource/",
    "things/item/drug/",
    "things/item/meal/",
    "things/items/cheese/vce_",
    "things/mote/",
    "things/filth/",
    "things/pawn/humanlike/apparel/",
    "things/building/",
    "ui/icons/",
    "ui/commands/",
    "ui/designators/",
    "ui/overlays/",
    "ui/widgets/",
    "ui/csg/",
)


def exists_under_root(tex_root: Path, tex_path: str) -> bool:
    base = tex_root / Path(tex_path.replace("/", "\\"))
    if base.with_suffix(".png").exists() or base.with_suffix(".dds").exists():
        return True
    # Graphic_StackCount / multi-variant folder paths (e.g. Things/Item/Ingestible/HumanMilk)
    if base.is_dir():
        for f in base.iterdir():
            if f.is_file() and f.suffix.lower() in (".png", ".dds"):
                return True
    for suf in ("_a", "_b", "_c", "_north", "_south", "_east", "_west", "_Male", "_Female", "_Hulk", "_Fat", "_Thin"):
        p = Path(str(base) + suf)
        if p.with_suffix(".png").exists() or p.with_suffix(".dds").exists():
            return True
    parent = base.parent
    stem = base.name
    if parent.is_dir():
        for f in parent.iterdir():
            if f.is_file() and (f.stem == stem or f.stem.startswith(stem + "_")):
                if f.suffix.lower() in (".png", ".dds"):
                    return True
    return False


def path_exists(tex_path: str) -> bool:
    return any(exists_under_root(r, tex_path) for r in TEXTURE_ROOTS)


def is_likely_mod_owned(xml_path: Path, def_name: str, tex_path: str) -> bool:
    low = tex_path.lower()
    if any(low.startswith(p) for p in VANILLA_PREFIXES):
        # Still check if it's clearly a BodyFluid/Cumpilation/S16/KCD/LL/RDF asset path
        markers = ("BodyFluid", "Cumpilation", "S16", "KCD", "Latex", "LivingLatex", "HumanMilk", "GirlCum", "Cum", "WetStain", "Plug", "Pump", "Nano", "Chastity", "Bukkake")
        if not any(m in tex_path for m in markers):
            return False
    return True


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
            if child.tag in ("texPath", "wornGraphicPath", "iconPath") and child.text:
                val = child.text.strip()
                if val:
                    out.append((def_name, child.tag, val))
    return out


def main():
    missing, rag = [], []
    skip_dirs = {"Build", "obj", ".git", "CompatStubs", "协同工作"}
    for xml in sorted(ROOT.rglob("*.xml")):
        if any(part in skip_dirs for part in xml.parts):
            continue
        if "Languages" in xml.parts and "DefInjected" in xml.parts:
            continue
        rel = xml.relative_to(ROOT)
        for def_name, kind, tex in collect_paths(xml):
            if "Rag" in tex:
                rag.append((str(rel), def_name, kind, tex))
            if path_exists(tex):
                continue
            if not is_likely_mod_owned(xml, def_name, tex):
                continue
            missing.append((str(rel), def_name, kind, tex))
    print("=== MISSING ===")
    for row in missing:
        print("\t".join(row))
    print("Total missing:", len(missing))
    print("=== RAG ===")
    for row in rag:
        print("\t".join(row))


if __name__ == "__main__":
    main()
