#!/usr/bin/env python3
"""Generate KCD botched piercing + jewelry thought DefInjected stubs (zh)."""
from __future__ import annotations

import re
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

SITE_ZH = {
    "earlobe": "耳垂",
    "helix": "耳廓",
    "conch": "耳蜗",
    "tragus": "耳屏",
    "daith": "耳拱",
    "rook": "耳轮脚",
    "nostril": "鼻翼",
    "septum": "鼻中隔",
    "labret": "下唇",
    "philtrum": "人中",
    "snake bites": "蛇咬",
    "tongue": "舌",
    "navel": "肚脐",
    "corset": "束腰",
    "nipple": "乳头",
    "prince albert": "王子阿尔伯特",
    "PA": "王子阿尔伯特",
    "vch": "阴蒂包皮",
    "VCH": "阴蒂包皮",
    "albertina": "公主阿尔贝蒂娜",
    "Albertina": "公主阿尔贝蒂娜",
    "frenum": "系带",
    "guiche": "会阴",
    "clitoral glans": "阴蒂头",
    "ClitGlans": "阴蒂头",
    "clit glans": "阴蒂头",
    "prostate": "前列腺",
    "hood": "阴蒂包皮",
}


def zh_botched(label: str) -> str:
    m = re.match(r"botched (.+) piercing", label, re.I)
    if not m:
        return label
    site = m.group(1).lower()
    for en, z in SITE_ZH.items():
        if en.lower() == site or site.endswith(en.lower()):
            return f"打歪的{SITE_ZH.get(en, site)}穿刺"
    return f"打歪的{site}穿刺"


def hediff_botched_lines() -> list[str]:
    path = ROOT / "Integrations/KCD/Defs/HediffDefs/Hediffs_Piercings.xml"
    text = path.read_text(encoding="utf-8")
    out: list[str] = []
    for block in re.split(r"(?=<HediffDef)", text):
        if "_Botched" not in block or "<defName>" not in block:
            continue
        dn = re.search(r"<defName>([^<]+)</defName>", block).group(1)
        label = re.search(r"<label>([^<]+)</label>", block).group(1)
        ln = re.search(r"<labelNoun>([^<]+)</labelNoun>", block)
        desc = re.search(r"<description>([^<]+)</description>", block).group(1)
        zl = zh_botched(label)
        zln = zl.replace("打歪的", "一处打歪的") if ln else zl
        zd = desc  # keep English desc pattern -> zh short
        if "torn" in desc.lower() or "lumpy" in desc.lower():
            zd = "穿刺时弄坏了，愈合凹凸不平。"
        elif "cartilage" in desc.lower():
            zd = "软骨穿刺失误，愈合成硬疤结。"
        elif "gone wrong" in desc.lower():
            zd = "穿刺失败，留下难看的愈合痕迹。"
        else:
            zd = "穿刺打歪，愈合不良。"
        out.append(f"  <{dn}.label>{zl}</{dn}.label>")
        if ln:
            out.append(f"  <{dn}.labelNoun>{zln}</{dn}.labelNoun>")
        out.append(f"  <{dn}.description>{zd}</{dn}.description>")
        for i, stag in enumerate(re.finditer(r"<li>\s*<label>([^<]+)</label>", block)):
            sl = stag.group(1)
            zs = {"fresh": "新鲜", "healing badly": "恶化愈合", "botched": "打歪"}.get(sl.lower(), sl)
            out.append(f"  <{dn}.stages.{i}.label>{zs}</{dn}.stages.{i}.label>")
    return out


PIERCING_SITE_ZH = {
    "Lobe": "耳垂",
    "Helix": "耳廓",
    "Conch": "耳蜗",
    "Tragus": "耳屏",
    "Daith": "耳拱",
    "Rook": "耳轮脚",
    "Nostril": "鼻翼",
    "Septum": "鼻中隔",
    "Labret": "下唇",
    "Philtrum": "人中",
    "SnakeBites": "蛇咬",
    "Tongue": "舌",
    "Navel": "肚脐",
    "Corset": "束腰",
    "Nipple": "乳头",
    "PA": "王子阿尔伯特",
    "VCH": "阴蒂包皮",
    "Albertina": "公主阿尔贝蒂娜",
    "Frenum": "系带",
    "Guiche": "会阴",
    "ClitGlans": "阴蒂头",
    "Prostate": "前列腺",
}

CARTILAGE_SITES = {"Helix", "Conch", "Tragus", "Daith", "Rook"}


def zh_botched_thought_stage(site_key: str, label: str, description: str, stage_i: int) -> tuple[str, str]:
    site = PIERCING_SITE_ZH.get(site_key, site_key)
    ll = label.lower()
    if "badly healing" in ll:
        zl = f"{site}穿刺恶化愈合"
    elif "botched" in ll:
        zl = f"打歪的{site}穿刺"
    else:
        zl = label

    if site_key in CARTILAGE_SITES:
        descs = [
            "软骨不好惹，他们下手又粗又急。",
            "愈合走偏，鼓出一坨不该在那里的硬包。",
            "耳缘硬结一顶就挂，像个难看的疙瘩。",
        ]
    elif site_key == "Lobe":
        descs = [
            "穿进去时扯裂了耳垂，手艺太糙。",
            "愈合成一坨肿块。",
            "耳垂增厚、裂开——连耳垂都能打歪，我的算是毁了。",
        ]
    elif site_key == "SnakeBites":
        descs = [
            "两边下唇都穿坏了，对称的灾难。",
            "结痂一碰就疼，位置还歪着。",
            "疤把嘴角往下拽，笑得不像笑。",
        ]
    elif site_key == "Tongue":
        descs = [
            "针扎得太深，舌根到现在还肿。",
            "说话含糊，像含着异物。",
            "愈合成一条硬条，想忘也忘不掉。",
        ]
    elif site_key in ("PA", "Frenum", "Guiche", "Prostate"):
        descs = [
            "穿刺失手，下面痛得我半天站不稳。",
            "愈合一碰就扯，位置明显不对。",
            "疤结卡在那里，走路都在提醒我。",
        ]
    elif site_key in ("VCH", "Albertina", "ClitGlans", "Nipple"):
        descs = [
            "最敏感的地方被弄坏了，火一样痛。",
            "肿胀盖过了本应有的感觉，只有钝痛。",
            "疤把那里的形状改了，我羞于看。",
        ]
    else:
        descs = [
            "穿刺打歪，愈合一塌糊涂。",
            "还在肿，还在疼，没有变好的迹象。",
            "永久性的丑疤，提醒我那场手术有多糟。",
        ]
    zd = descs[min(stage_i, len(descs) - 1)]
    if description and len(description) > 80:
        pass  # keep tailored text above
    return zl, zd


def botched_thought_lines() -> list[str]:
    path = ROOT / "Integrations/KCD/Defs/ThoughtDefs/Thoughts_BodyMods.xml"
    text = path.read_text(encoding="utf-8")
    out: list[str] = []
    for block in re.split(r"(?=<ThoughtDef)", text):
        if "_Botched" not in block or "<defName>" not in block:
            continue
        dn = re.search(r"<defName>([^<]+)</defName>", block).group(1)
        site_key = dn.replace("KCD_Thought_Piercing_", "").replace("_Botched", "")
        stages = re.findall(
            r"<li><label>([^<]+)</label><description>([^<]*)</description>",
            block,
        )
        for i, (label, desc) in enumerate(stages):
            zl, zd = zh_botched_thought_stage(site_key, label, desc, i)
            out.append(f"  <{dn}.stages.{i}.label>{zl}</{dn}.stages.{i}.label>")
            out.append(f"  <{dn}.stages.{i}.description>{zd}</{dn}.stages.{i}.description>")
    return out


def thought_stage_lines(path: Path) -> list[str]:
    text = path.read_text(encoding="utf-8")
    out: list[str] = []
    for m in re.finditer(
        r"<defName>(KCD_[^<]+)</defName>.*?<stages>(.*?)</stages>",
        text,
        re.S,
    ):
        dn = m.group(1)
        stages = m.group(2)
        for i, st in enumerate(re.finditer(r"<label>([^<]+)</label>\s*<description>([^<]+)</description>", stages)):
            label, desc = st.group(1), st.group(2)
            # Placeholder: keep English if no hand map — caller fills KEY file
            out.append(f"  <!-- {dn} stage {i} -->")
            out.append(f"  <{dn}.stages.{i}.label>{label}</{dn}.stages.{i}.label>")
            out.append(f"  <{dn}.stages.{i}.description>{desc}</{dn}.stages.{i}.description>")
    return out


if __name__ == "__main__":
    botched = hediff_botched_lines()
    out_path = ROOT / "Integrations/KCD/Languages/ChineseSimplified/DefInjected/HediffDef/KCD_BotchedPiercings.xml"
    out_path.parent.mkdir(parents=True, exist_ok=True)
    body = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<LanguageData>\n" + "\n".join(botched) + "\n</LanguageData>\n"
    out_path.write_text(body, encoding="utf-8")
    print("wrote", out_path, len(botched), "lines")

    thoughts = botched_thought_lines()
    t_path = ROOT / "Integrations/KCD/Languages/ChineseSimplified/DefInjected/ThoughtDef/KCD_Thoughts_BotchedPiercing.xml"
    t_body = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<LanguageData>\n" + "\n".join(thoughts) + "\n</LanguageData>\n"
    t_path.write_text(t_body, encoding="utf-8")
    print("wrote", t_path, len(thoughts), "lines")