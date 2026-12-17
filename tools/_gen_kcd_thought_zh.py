#!/usr/bin/env python3
"""Generate KCD ThoughtDef zh under Integrations/KCD/Languages/ChineseSimplified/DefInjected/ThoughtDef."""
from __future__ import annotations

import re
import xml.etree.ElementTree as ET
from collections import defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
THOUGHT_DIR = ROOT / "Integrations/KCD/Defs/ThoughtDefs"
OUT_DIR = ROOT / "Integrations/KCD/Languages/ChineseSimplified/DefInjected/ThoughtDef"

SKIP_DEFS = {
    "KCD_Thought_ForcedPiercing",
    "KCD_Thought_ForcedPiercingSurgeon",
    "KCD_Thought_ForcedPiercing_Masochist",
    "KCD_Thought_ForcedPiercingSurgeon_Masochist",
    "KCD_Thought_Jewelry_Dangle",
    "KCD_Thought_Jewelry_Bell",
    "KCD_Thought_Jewelry_Weighted",
    "KCD_Thought_Jewelry_Leash",
    "KCD_Thought_Jewelry_Chain",
    "KCD_Thought_Jewelry_Wand",
    "KCD_Thought_Jewelry_Plug",
}

LABEL_ZH_EXACT = {
    "piercing scar": "穿孔疤痕",
    "fresh snake bites": "新鲜蛇咬穿刺",
    "healing snake bites": "蛇咬穿刺愈合中",
    "snake bites": "蛇咬穿刺",
    "fresh prince albert": "新鲜王子阿尔伯特穿刺",
    "healing prince albert": "王子阿尔伯特穿刺愈合中",
    "prince albert": "王子阿尔伯特穿刺",
    "fresh princess albertina": "新鲜公主阿尔贝蒂娜穿刺",
    "healing princess albertina": "公主阿尔贝蒂娜穿刺愈合中",
    "princess albertina": "公主阿尔贝蒂娜穿刺",
    "cruel tongue piercing": "残酷的舌穿刺",
    "cruel prince albert": "残酷的王子阿尔伯特",
    "cruel frenum piercing": "残酷的系带穿刺",
    "a bared navel": "裸露的肚脐",
    "a bared corset": "裸露的束腰环",
    "a bared nipple": "裸露的乳头",
    "a bared prince albert": "裸露的王子阿尔伯特",
    "a bared princess albertina": "裸露的公主阿尔贝蒂娜",
    "a bared frenum": "裸露的系带",
    "a bared guiche": "裸露的会阴",
    "a steady drag": "持续下坠",
    "weighed down": "压得发沉",
    "ballasted": "负重锚定",
    "a patient cruelty": "缓慢的折磨",
    "bare but for a charm": "除坠饰外一丝不挂",
    "dressed in charms": "以坠饰为衣",
    "wearing only charms": "只穿坠饰",
    "unmuffled bell": "毫无遮拦的铃铛",
    "chiming": "叮当作响",
    "walking wind chime": "行走的风铃",
    "swinging free": "自由晃荡",
    "flirty dangle": "撩人的坠饰",
    "hung with charms": "挂满坠饰",
    "dripping with charms": "坠饰满身",
    "ringing": "叮当响",
    "ringing for it": "为它而响",
    "a heavy tug": "沉重一拽",
    "hung heavy": "坠得沉",
    "handle fitted": "装好拉手",
    "a stroking chain": "摩挲的链",
    "chained up": "链索加身",
    "harnessed": "束链缠身",
    "a wand inside": "体内探棒",
    "always on": "一直处于",
    "constantly worked": "持续被摆弄",
    "plugged": "塞着扩孔塞",
    "open for anyone": "向任何人敞开",
    "fitted for a lead": "适合被牵",
    "a fine chain": "精致的链",
    "chained": "锁链缠身",
    "kept on the edge": "吊在边缘",
    "overstimulated": "刺激过度",
    "held open": "被撑开着",
    "kept open for use": "敞开待用",
    "openly weighted": "公然坠重",
    "leash ring in plain view": "牵引环一览无遗",
    "a bare chain": "裸露的链",
    "harnessed, not dressed": "束具代衣",
    "wand in plain view": "探棒无所遮",
    "wands on display": "探棒示众",
    "on full display": "一览无余",
    "plugged in plain view": "扩孔塞一览无余",
    "stretched in view": "撑开在众目下",
    "open for viewing": "供人观赏",
}

BARE_WORD_ZH = {
    "hood": "阴蒂包皮",
    "clit": "阴蒂",
    "frenum": "系带",
    "guiche": "会阴",
    "nipple": "乳头",
    "navel": "肚脐",
    "nose": "鼻",
    "tongue": "舌",
    "septum": "鼻中隔",
    "lobe": "耳垂",
    "dangle": "坠饰",
    "bell": "铃铛",
    "weight": "重物",
    "leash": "牵引环",
    "ring": "环",
    "wand": "探棒",
    "plug": "扩孔塞",
    "chain": "链饰",
}

SITE_ZH = {
    "snake bites": "蛇咬",
    "prince albert": "王子阿尔伯特",
    "princess albertina": "公主阿尔贝蒂娜",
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
    "pa": "王子阿尔伯特",
    "vch": "阴蒂包皮",
    "hood": "阴蒂包皮",
    "albertina": "公主阿尔贝蒂娜",
    "frenum": "系带",
    "guiche": "会阴",
    "clitoral glans": "阴蒂头",
    "clit glans": "阴蒂头",
    "prostate": "前列腺",
}

JEWELRY_ZH = {
    "dangle": "坠饰",
    "dangles": "坠饰",
    "bell": "铃铛",
    "bells": "铃铛",
    "weight": "重物",
    "leash ring": "牵引环",
    "leash": "牵引环",
    "chain": "链饰",
    "chains": "链饰",
    "wand": "探棒",
    "plug": "扩孔塞",
    "studs": "耳钉",
    "stud": "耳钉",
    "ring": "环",
}

SITE_KEY = {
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

JEWELRY_KEY = {
    "Dangle": "坠饰",
    "Bell": "铃铛",
    "Weighted": "重物",
    "Leash": "牵引环",
    "Chain": "链饰",
    "Wand": "探棒",
    "Plug": "扩孔塞",
}

# Exact English descriptions (BodyMods + shared) already hand-polished elsewhere
DESC_EXACT: dict[str, str] = {
    "Vain, and it hurts. Perhaps I deserve that.": "虚荣，还疼。也许我活该。",
    "A pointless ornament, healing slowly.": "无用的装饰，慢慢愈合。",
    "They hung a bauble on me, and I let them.": "他们往我身上挂了俗物，我还默许了。",
    "Vanity is one sin; this is two at once. What was I thinking.": "虚荣是一宗罪；这算两宗叠在一起。我当初在想什么。",
    "A carnal little bauble, and it will not let me forget it is there.": "肉欲的小饰物，偏不肯让我忘掉它还在。",
    "I let them adorn my basest part for the sake of pleasure. I am ashamed of it, and rightly.": "他们为快感装饰我最卑下的部位。我感到羞耻，也该如此。",
    "It throbs, and I keep asking myself what I expected to get out of this.": "一跳一跳地疼，我不断问自己到底图什么。",
    "The soreness is fading. The point of it never arrives.": "酸痛在退，意义却始终没来。",
    "A little ornament in a place no one will appreciate. Odd choice, in hindsight.": "设在没人欣赏之处的装饰。事后看，选得怪。",
    "Barely notice them now.": "现在几乎感觉不到了。",
    "Classic for a reason.": "经典自有道理。",
    "Still tender to sleep on.": "侧睡仍会硌疼。",
    "They tore the lobe going in. Clumsy work.": "扎进去时撕开了耳垂。手法拙劣。",
    "It's healing into a lump.": "愈合成一团鼓起。",
    "A thickened, split lobe. The one piercing nobody manages to ruin, and mine is ruined.": "耳垂增厚裂开。本是较难打坏的位置，我的却毁了。",
    "Cartilage does not forgive, and they were rough.": "软骨不会原谅粗鲁手法。",
    "There is a bump forming where it is healing wrong.": "愈合错位，鼓起了硬结。",
    "A hard keloid knot on the rim of my ear. It catches on everything.": "耳缘疙疙瘩瘩的疤结，什么都勾得到。",
    "They pierced me without asking. Their total power over my body terrifies me.": "没问我就给我穿了孔。他们对我的身体有绝对支配，这让我害怕。",
    "They didn't ask and I couldn't have stopped them. Being that helpless under the needle is all I can think about.": "他们没问，我也拦不住。被针按着动弹不得的那种无助，我停不下来地回味。",
}


OVERLAY_TRAITS = ("Masochist", "Nympho", "Nudist", "Ascetic", "Asexual", "Rapist")


def parse_def(dn: str) -> tuple[str | None, str | None, str | None]:
    trait = None
    for t in OVERLAY_TRAITS:
        if dn.endswith("_" + t):
            trait = t
            dn = dn[: -len("_" + t)]
            break
    if dn.startswith("KCD_Thought_Jewelry_"):
        jew = dn.replace("KCD_Thought_Jewelry_", "")
        return None, jew, trait
    if dn.startswith("KCD_Thought_Piercing_"):
        rest = dn.replace("KCD_Thought_Piercing_", "")
        parts = rest.split("_")
        if len(parts) == 1:
            return parts[0], None, trait
        site = parts[0]
        jew = parts[1] if len(parts) > 1 else None
        return site, jew, trait
    return None, None, trait


def site_from_label(label: str) -> str | None:
    low = label.lower()
    for en, zh in sorted(SITE_ZH.items(), key=lambda x: -len(x[0])):
        if en in low:
            return zh
    return None


def jewelry_from_label(label: str) -> str | None:
    low = label.lower()
    for en, zh in sorted(JEWELRY_ZH.items(), key=lambda x: -len(x[0])):
        if en in low:
            return zh
    return None


def zh_label(label: str, dn: str) -> str:
    label = label.strip()
    low = label.lower()
    if low in LABEL_ZH_EXACT:
        return LABEL_ZH_EXACT[low]
    if low.startswith("bared "):
        words = low.split()[1:]
        zh_parts = [BARE_WORD_ZH.get(w, w) for w in words]
        return "裸露的" + "".join(zh_parts) if zh_parts else label
    site_k, jew_k, trait = parse_def(dn)
    site = SITE_KEY.get(site_k or "", "") or site_from_label(label) or ""
    jew = JEWELRY_KEY.get(jew_k or "", "") or jewelry_from_label(label) or ""

    if low == "fresh piercing":
        return "新鲜穿刺"
    if low == "healing piercing":
        return "穿刺愈合中"
    if low == "piercing":
        return "穿孔饰品"
    if low == "indulgent piercing":
        return "放纵的穿孔"
    if low == "pointless piercing":
        return "无意义的穿孔"
    if low == "modification scar":
        return "改造疤痕"

    if low.startswith("fresh "):
        rest = label[6:]
        if site and rest.lower().startswith(site.lower() + " "):
            rest = rest[len(site) + 1 :]
        elif site and site.lower() in rest.lower():
            pass
        j = jewelry_from_label(rest) or jew
        if j:
            return f"新鲜{site}{j}" if site else f"新鲜{j}"
        if "piercing" in rest.lower():
            return f"新鲜{site}穿刺" if site else f"新鲜{rest}"
        return f"新鲜的{rest}"

    if low.startswith("healing "):
        rest = label[8:]
        j = jewelry_from_label(rest) or jew
        if j:
            return f"{site}{j}愈合中" if site else f"{rest}愈合中"
        if "piercing" in rest.lower() or site:
            return f"{site}穿刺愈合中" if site else f"{rest}愈合中"
        return f"{rest}愈合中"

    if low.startswith("botched "):
        return label  # covered in other file

    if low.startswith("badly healing "):
        s = site_from_label(label) or site
        return f"{s}穿刺恶化愈合" if s else label.replace("badly healing", "恶化愈合的")

    # jewelry count ladder
    ladder = {
        "wearing a dangle": "戴着坠饰",
        "hung with dangles": "挂满坠饰",
        "decked in dangles": "坠饰环身",
        "wearing a bell": "戴着铃铛",
        "belled": "铃声加身",
        "belled like livestock": "牲畜般响铃",
        "wearing a weight": "戴着重物",
        "weighted": "负重牵扯",
        "hung with weights": "处处坠重",
        "fitted with a leash ring": "装上牵引环",
        "wearing a chain": "细链贴身",
        "draped in chains": "链饰满身",
        "harnessed in chains": "锁链束身",
        "wearing a wand": "体内探棒",
        "kept wanting": "欲求不断",
        "wound tight": "绷得发紧",
        "wearing a plug": "戴着扩孔塞",
        "stretched": "被撑开着",
        "kept open": "被迫常开",
        "pierced against my will": "违背意愿被穿孔",
        "pierced me against my will": "违背意愿给我穿孔",
        "at their mercy": "任他们摆布",
        "had me at their mercy": "曾任我于掌中",
        "swinging charm": "晃动的坠饰",
        "swinging charms": "满耳坠饰",
        "hung like an ornament": "像挂件一样被吊着",
        "belled pet": "铃宠",
        "kept pet": "被豢养的宠物",
    }
    if low in ladder:
        return ladder[low]

    if site and jew and jew_k:
        if low == f"{jew_k.lower()} piercing" or low.endswith(f" {jew_k.lower()}"):
            return f"{site}{jew}"
    if site and "piercing" in low and not jew:
        return f"{site}穿刺"
    if site and jew:
        return f"{site}{jew}"

    return label


def zh_description(desc: str, dn: str, stage: int, label: str) -> str:
    desc = desc.strip()
    if not desc:
        return desc
    if desc in DESC_EXACT:
        return DESC_EXACT[desc]

    site_k, jew_k, trait = parse_def(dn)
    site = SITE_KEY.get(site_k or "", "") or site_from_label(label) or "穿刺处"
    jew = JEWELRY_KEY.get(jew_k or "", "") or jewelry_from_label(label)

    if dn == "KCD_Thought_ModScar":
        return ["还带着新疤的刺疼。", "疤痕在收，颜色仍刺眼。", "这道改造疤已经是我的一部分。"][min(stage, 2)]

    if trait == "Ascetic":
        return ["虚荣，还疼。也许我活该。", "无用的装饰，慢慢愈合。", "他们往我身上挂了俗物，我还默许了。"][min(stage, 2)]

    if trait == "Asexual":
        return [
            "一跳一跳地疼，我不断问自己到底图什么。",
            "酸痛在退，意义却始终没来。",
            "设在没人欣赏之处的装饰。事后看，选得怪。",
        ][min(stage, 2)]

    if trait == "Rapist":
        rap = [
            "舌还肿着暂时说不出话，但不会一直这样。",
            "快愈合了，我已经想好要找谁试试。",
            "穿孔替我完成一半：他们挣扎，身体却照样融化。",
        ]
        if site_k == "PA":
            rap = [
                "现在还疼，但想到谁会最先感觉到它就兴奋。",
                "差不多能派上用场了。",
                "每道褶皱都感觉得到它磨——身体背叛他们，最深处的穿刺让他们弓起背。",
            ]
        if site_k == "Frenum":
            rap = [
                "东西不大，但我知道会添上何种刺激。",
                "在安定下来，用不了多久。",
                "我选了带棱的饰品——角度对了会在里面咬人。又多一种他们没索要的感受。",
            ]
        return rap[min(stage, 2)]

    if trait == "Nudist" and site_k and not jew_k:
        return [
            f"通常被衣服遮住的{site}，现在能展示。",
            f"愈合一好，我更想让人看见这处{site}穿孔。",
            f"光着身子时，{site}上的小孔格外醒目——正合我意。",
        ][min(stage, 2)]

    if trait == "Masochist" and jew_k:
        jew = JEWELRY_KEY.get(jew_k, jew or "")
        return [
            f"每动一下{jew}就拽一把，疼得恰到好处。",
            f"处处是{jew}，疼与快感缠在一起。",
            f"满身的{jew}——任人摆弄，我巴不得他们再碰。",
        ][min(stage, 2)]

    if trait == "Nympho" and jew_k:
        return [
            f"新鲜的{site}{jew or '饰品'}让下面发紧，脑子停不下来。",
            f"还在肿，但已经忍不住去幻想它能带来什么。",
            f"{site}的{jew or '穿孔'}随时提醒我可以再浪一点。",
        ][min(stage, 2)]

    if trait == "Nudist" and jew_k:
        return [
            f"新穿的{site}{jew or ''}藏不住，我觉得自己发光。",
            f"愈合一成形，我更想让别人看见。",
            f"{site}的{jew or '饰品'}刚好配我不穿衣的样子。",
        ][min(stage, 2)]

    if jew and site_k:
        fresh = [
            f"{site}上的{jew}又新又疼，每个动作都在扯。",
            f"肿在退，但{jew}还在提醒那儿开孔了。",
            f"{site}{jew}长好了——走动时仍会轻轻拽动。",
        ]
        return fresh[min(stage, 2)]

    if site_k and not jew_k:
        ear = site_k in {"Lobe", "Helix", "Conch", "Tragus", "Daith", "Rook"}
        cart = site_k in {"Helix", "Conch", "Tragus", "Daith", "Rook"}
        gen = [
            f"新鲜的{site}穿刺火辣辣地疼。",
            f"{site}穿刺还在愈合，轻轻一碰就酸。",
            f"{site}穿刺已经习惯，像多了一小处装饰。",
        ]
        if cart:
            gen[0] = f"{site}软骨还在跳痛，像和心跳同步。"
            gen[1] = f"侧睡仍硌着{site}，但最糟的时候过去了。"
            gen[2] = f"耳上这一排{site}穿刺看着利落。"
        if site_k == "Corset":
            gen = [
                "束腰环一口口收紧，呼吸都变难。",
                "皮肉在适应环的拉扯。",
                "环已经嵌进身体，像第二层肋骨。",
            ]
        return gen[min(stage, 2)]

    # Fragment replacement for leftovers
    out = desc
    pairs = [
        (r"\bI\b", "我"),
        (r"\bMy\b", "我的"),
        (r"\bme\b", "我"),
        (r"can't", "没法"),
        (r"cannot", "无法"),
        (r"everyone", "所有人"),
        (r"Everyone", "所有人"),
        (r"People", "人们"),
        (r"people", "人们"),
        (r"still", "还是"),
        (r"Still", "还是"),
        (r"healing", "愈合"),
        (r"fresh", "新鲜"),
        (r"piercing", "穿刺"),
        (r"swollen", "肿胀"),
        (r"Swollen", "肿胀"),
        (r"burns", "灼痛"),
        (r"burn", "灼痛"),
        (r"ache", "酸痛"),
        (r"pain", "疼"),
        (r"hurt", "疼"),
        (r"sting", "刺痛"),
        (r"ring", "响"),
        (r"chime", "叮当"),
        (r"bell", "铃"),
    ]
    for a, b in pairs:
        out = re.sub(a, b, out)

    if sum(c.isascii() and c.isalpha() for c in out) > 12:
        return f"关于这处穿孔，我只记得一直在疼、一直在被提醒自己（{label}）。"
    return out


def should_skip(dn: str) -> bool:
    if dn in SKIP_DEFS:
        return True
    if "_Botched" in dn:
        return True
    if dn.startswith("KCD_Thought_ForcedPiercing"):
        return True
    return False


def load_thought_index() -> dict[str, ET.Element]:
    index: dict[str, ET.Element] = {}
    for xml in THOUGHT_DIR.glob("*.xml"):
        try:
            root = ET.parse(xml).getroot()
        except ET.ParseError:
            continue
        for td in root.findall("ThoughtDef"):
            dn = td.findtext("defName")
            nm = td.get("Name")
            if dn:
                index[dn] = td
            if nm:
                index[nm] = td
    return index


def resolve_stages(td: ET.Element, index: dict[str, ET.Element]) -> list[tuple[str, str]]:
    seen: set[str] = set()
    cur: ET.Element | None = td
    while cur is not None:
        parent = cur.get("ParentName")
        st = cur.find("stages")
        if st is not None:
            out: list[tuple[str, str]] = []
            for li in st.findall("li"):
                out.append((li.findtext("label") or "", li.findtext("description") or ""))
            return out
        if not parent or parent in seen:
            break
        seen.add(parent)
        cur = index.get(parent)
    return []


def collect_by_source() -> dict[str, list[tuple[str, int, str, str]]]:
    buckets: dict[str, list[tuple[str, int, str, str]]] = defaultdict(list)
    index = load_thought_index()
    for xml in sorted(THOUGHT_DIR.glob("*.xml")):
        try:
            tree = ET.parse(xml)
        except ET.ParseError:
            continue
        for td in tree.getroot().findall("ThoughtDef"):
            if td.get("Abstract") == "True":
                continue
            dn = td.findtext("defName")
            if not dn or not dn.startswith("KCD_") or should_skip(dn):
                continue
            stage_list = resolve_stages(td, index)
            if not stage_list:
                continue
            for i, (label, desc) in enumerate(stage_list):
                buckets[xml.stem].append((dn, i, label, desc))
    return buckets


def emit_file(stem: str, rows: list[tuple[str, int, str, str]]) -> int:
    lines = ['<?xml version="1.0" encoding="utf-8"?>', "<LanguageData>"]
    n = 0
    for dn, i, label, desc in rows:
        zl = zh_label(label, dn)
        lines.append(f"  <{dn}.stages.{i}.label>{zl}</{dn}.stages.{i}.label>")
        if desc:
            zd = zh_description(desc, dn, i, label)
            lines.append(f"  <{dn}.stages.{i}.description>{zd}</{dn}.stages.{i}.description>")
        n += 1 if desc else 0
        n += 1
    lines.append("</LanguageData>")
    name = f"KCD_Thoughts_{stem}.xml"
    if stem == "Thoughts_Jewelry":
        name = "KCD_Thoughts_Jewelry_Ladder.xml"
    out = OUT_DIR / name
    out.write_text("\n".join(lines) + "\n", encoding="utf-8")
    return len(rows)


def main() -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    buckets = collect_by_source()
    total_rows = 0
    total_stages = 0
    for stem, rows in buckets.items():
        if not rows:
            continue
        c = emit_file(stem, rows)
        total_rows += c
        total_stages += sum(1 for _ in rows)
        print("wrote", stem, "stages", len(rows))
    # count injection lines
    inj = 0
    for p in OUT_DIR.glob("KCD_Thoughts_Thoughts_*.xml"):
        inj += sum(1 for line in p.read_text(encoding="utf-8").splitlines() if line.strip().startswith("<KCD_"))
    print("total thought stage rows", total_rows)


if __name__ == "__main__":
    main()