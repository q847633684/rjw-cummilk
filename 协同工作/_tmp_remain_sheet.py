# -*- coding: utf-8 -*-
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(r"C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods\rjw-cummilk-main")
OUT = ROOT / "协同工作" / "剩余不符对照.png"
FONT = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 18)
FONT_S = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 14)
FONT_T = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 26)

BG = (16, 16, 18)
CARD = (28, 28, 32)
CELL = (92, 92, 96)
WHITE = (230, 230, 230)
MUTED = (170, 170, 170)
RED = (220, 90, 90)
AMBER = (220, 180, 80)


def load(path):
    return Image.open(path).convert("RGBA")


def thumb_item(path, size=148, tint=None):
    if path is None or not Path(path).exists():
        canvas = Image.new("RGB", (size, size), (180, 40, 180))
        d = ImageDraw.Draw(canvas)
        for y in range(0, size, 16):
            for x in range(0, size, 16):
                if (x // 16 + y // 16) % 2 == 0:
                    d.rectangle((x, y, x + 15, y + 15), fill=(20, 20, 20))
        return canvas
    im = load(path)
    if tint:
        px = im.load()
        tr, tg, tb = tint
        for y in range(im.size[1]):
            for x in range(im.size[0]):
                r, g, b, a = px[x, y]
                px[x, y] = (r * tr // 255, g * tg // 255, b * tb // 255, a)
    im.thumbnail((size, size), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (size, size), CELL + (255,))
    canvas.paste(im, ((size - im.size[0]) // 2, (size - im.size[1]) // 2), im)
    return canvas.convert("RGB")


def pair_plants():
    left = thumb_item(ROOT / "Integrations/Latex/Textures/Things/Plant/RubberTree_Immature/RubberTreeImmature.png")
    right = thumb_item(ROOT / "Integrations/Latex/Textures/Things/Plant/RubberTree/RubberTree.png")
    canvas = Image.new("RGB", (304, 148), CELL)
    canvas.paste(left, (0, 0))
    canvas.paste(right, (156, 0))
    return canvas


def pair_luci():
    left = thumb_item(ROOT / "Textures/Things/Item/Ingestible/Lucilactin/Lucilactin_b.png")
    right = thumb_item(ROOT / "Textures/Things/Item/Ingestible/Lucilactin/Lucilactin_c.png")
    canvas = Image.new("RGB", (304, 148), CELL)
    canvas.paste(left, (0, 0))
    canvas.paste(right, (156, 0))
    return canvas


cards = [
    ("不符", RED, "未成熟橡胶树 / 成树", "幼株与成树同一外形", pair_plants()),
    ("不符", RED, "催乳魔鬼素中堆 / 大堆", "Lucilactin_b 与 _c 同一张图", pair_luci()),
    ("不符", RED, "供体授精注射器", "Def 指向 1.7 已不存在的草药路径", thumb_item(None)),
    ("不符", RED, "冷冻母乳袋", "复用瓶装人奶图，只加蓝色染色",
     thumb_item(ROOT / "Textures/Things/Item/Ingestible/HumanMilk/HumanMilk_a.png", tint=(180, 220, 255))),
    ("不符", RED, "爱心蜜露", "画成矿泉水瓶",
     thumb_item(ROOT / "Integrations/S16/Textures/Things/Food/LoveNectar/S16_LoveNectar_a.png")),
    ("不符", RED, "精液桶", "1×1 建筑用物品小桶；Def 留给 Fluids 兼容",
     thumb_item(ROOT / "Textures/Things/Item/CumBucket.png")),
    ("不符", RED, "高级精液桶", "物品小桶加面板；Def 留给 Fluids 兼容",
     thumb_item(ROOT / "Textures/Things/Item/Advanced_CumBucket.png")),
    ("需优化", AMBER, "爱心曲奇", "心形能认，垫在不透明灰底上",
     thumb_item(ROOT / "Integrations/S16/Textures/Things/Food/LoveCookie/S16_LoveCookie_a.png")),
]

cols = 4
card_w, card_h = 340, 250
margin = 24
header_h = 78
rows = (len(cards) + cols - 1) // cols
W = margin * 2 + cols * card_w
H = header_h + rows * card_h + 36
sheet = Image.new("RGB", (W, H), BG)
draw = ImageDraw.Draw(sheet)
draw.text((margin, 16), "剩余不符对照", font=FONT_T, fill=WHITE)
draw.text((margin, 50), "你刚标符合的夹克、长裤、迪斯科上衣、乳链手铐已拿掉 · 活塞液位另图", font=FONT_S, fill=MUTED)

for i, (tag, color, title, note, img) in enumerate(cards):
    r, c = divmod(i, cols)
    x = margin + c * card_w
    y = header_h + r * card_h
    draw.rounded_rectangle((x, y, x + card_w - 16, y + card_h - 16), radius=10, fill=CARD)
    draw.text((x + 12, y + 10), tag, font=FONT_S, fill=color)
    ix = x + (card_w - 16 - img.size[0]) // 2
    sheet.paste(img, (ix, y + 32))
    draw.text((x + 12, y + 188), title, font=FONT, fill=WHITE)
    draw.text((x + 12, y + 212), note, font=FONT_S, fill=MUTED)

sheet.save(OUT, "PNG")
print(OUT, sheet.size)
