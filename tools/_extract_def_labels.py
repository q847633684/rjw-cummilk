"""Extract defName, label, description from ThingDef blocks."""
import re
import sys
from pathlib import Path

path = Path(sys.argv[1])
text = path.read_text(encoding="utf-8")
# split crude by ThingDef / bondage / apparel roots
chunks = re.split(r"<(?:ThingDef|rjw\.\w+|rjwex\.\w+)[^>]*>", text)
for chunk in chunks[1:]:
    dn = re.search(r"<defName>([^<]+)</defName>", chunk)
    if not dn:
        continue
    name = dn.group(1)
    lb = re.search(r"<label>([^<]*)</label>", chunk)
    desc = re.search(r"<description>([^<]*)</description>", chunk)
    if not lb:
        continue
    print(name)
    print("  L:", lb.group(1))
    if desc:
        print("  D:", desc.group(1)[:120])