import re
from pathlib import Path

root = Path(__file__).resolve().parents[1]
apparel: dict[str, str] = {}
for p in root.rglob("*.xml"):
    if "Languages" in p.parts or "Patches" in p.parts:
        continue
    try:
        t = p.read_text(encoding="utf-8")
    except OSError:
        continue
    if "<apparel>" not in t and "Apparel" not in p.as_posix():
        continue
    for m in re.finditer(r"<defName>([^<]+)</defName>", t):
        dn = m.group(1)
        start = max(0, m.start() - 500)
        chunk = t[start : m.end() + 2000]
        if (
            "<apparel>" in chunk
            or "bondage_gear_def" in chunk
            or "anal_plug_def" in chunk
            or dn.startswith(("BodyFluid_", "S16"))
        ):
            if 'Abstract="True"' in chunk[:400]:
                continue
            apparel[dn] = p.relative_to(root).as_posix()

zh_keys: set[str] = set()
for p in root.rglob("Languages/ChineseSimplified/DefInjected/**/*.xml"):
    t = p.read_text(encoding="utf-8")
    for m in re.finditer(r"<([A-Za-z0-9_]+)\.label>", t):
        zh_keys.add(m.group(1))

missing = sorted(k for k in apparel if k not in zh_keys)
print("apparel defs", len(apparel))
print("zh label keys", len(zh_keys))
print("missing", len(missing))
for k in missing:
    print(k, apparel[k])