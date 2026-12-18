import re
from pathlib import Path

path = Path(__file__).resolve().parents[1] / "Integrations/KCD/Defs/HediffDefs/Hediffs_Piercings.xml"
text = path.read_text(encoding="utf-8")
pat = r'\s*<li Class="HediffCompProperties_SeverityPerDay">.*?</li>\s*'
new, n = re.subn(pat, "\n", text, flags=re.DOTALL)
path.write_text(new, encoding="utf-8", newline="\n")
print("removed", n)