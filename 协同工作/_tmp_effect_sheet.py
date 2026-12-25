# -*- coding: utf-8 -*-
"""Preview-only compositor. Does not write game textures."""
from math import atan2, ceil, hypot, pi, sin
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(r"C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods\rjw-cummilk-main")
OUT = ROOT / "协同工作" / "活塞与液位效果对照.png"
FONT = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 18)
FONT_S = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 14)
FONT_T = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 26)

BG = (16, 16, 18)
CARD = (28, 28, 32)
FLOOR = (58, 62, 54)
GRID = (72, 76, 68)
WHITE = (230, 230, 230)
MUTED = (170, 170, 170)
AMBER = (220, 180, 80)
CELL = 110
PAWN_DRAW = 1.5


def load(path):
    return Image.open(path).convert("RGBA")


def crop_opaque(im, pad=2):
    px = im.load()
    xs, ys = [], []
    for y in range(im.size[1]):
        for x in range(im.size[0]):
            if px[x, y][3] > 16:
                xs.append(x)
                ys.append(y)
    box = (
        max(0, min(xs) - pad),
        max(0, min(ys) - pad),
        min(im.size[0], max(xs) + 1 + pad),
        min(im.size[1], max(ys) + 1 + pad),
    )
    return im.crop(box)


def tint(im, color):
    r, g, b, a = color
    out = im.copy()
    px = im.load()
    opx = out.load()
    for y in range(im.size[1]):
        for x in range(im.size[0]):
            pr, pg, pb, pa = px[x, y]
            opx[x, y] = (pr * r // 255, pg * g // 255, pb * b // 255, pa * a // 255)
    return out


class Scene:
    def __init__(self, cells_w, cells_h, pad=16):
        self.cells_w = cells_w
        self.cells_h = cells_h
        self.pad = pad
        self.w = int(cells_w * CELL) + pad * 2
        self.h = int(cells_h * CELL) + pad * 2
        self.im = Image.new("RGBA", (self.w, self.h), FLOOR + (255,))
        d = ImageDraw.Draw(self.im)
        for i in range(int(cells_w) + 1):
            x = pad + i * CELL
            d.line((x, pad, x, pad + cells_h * CELL), fill=GRID + (255,))
        for j in range(int(cells_h) + 1):
            y = pad + j * CELL
            d.line((pad, y, pad + cells_w * CELL, y), fill=GRID + (255,))

    def world_to_px(self, x, z):
        cx = self.pad + self.cells_w * CELL / 2
        cy = self.pad + self.cells_h * CELL / 2
        return cx + x * CELL, cy - z * CELL

    def paste_centered(self, tex, x, z, draw_w, draw_h=None):
        if draw_h is None:
            draw_h = draw_w
        pw = max(1, int(round(draw_w * CELL)))
        ph = max(1, int(round(draw_h * CELL)))
        sprite = tex.resize((pw, ph), Image.Resampling.NEAREST)
        sx, sy = self.world_to_px(x, z)
        self.im.alpha_composite(sprite, (int(round(sx - pw / 2)), int(round(sy - ph / 2))))

    def draw_billboard(self, tex, x, z, size_x, size_z, yaw_deg, color=(255, 255, 255, 255)):
        sprite = tint(tex, color) if color != (255, 255, 255, 255) else tex
        pw = max(1, int(round(size_x * CELL)))
        ph = max(1, int(round(size_z * CELL)))
        sprite = sprite.resize((pw, ph), Image.Resampling.NEAREST)
        rotated = sprite.rotate(-yaw_deg, expand=True, resample=Image.Resampling.NEAREST)
        sx, sy = self.world_to_px(x, z)
        self.im.alpha_composite(
            rotated,
            (int(round(sx - rotated.size[0] / 2)), int(round(sy - rotated.size[1] / 2))),
        )

    def crop_world(self, x0, z0, x1, z1, scale=3):
        sx0, sy0 = self.world_to_px(x0, z1)
        sx1, sy1 = self.world_to_px(x1, z0)
        box = (
            max(0, int(sx0)),
            max(0, int(sy0)),
            min(self.w, int(sx1)),
            min(self.h, int(sy1)),
        )
        crop = self.im.crop(box).convert("RGB")
        return crop.resize((crop.size[0] * scale, crop.size[1] * scale), Image.Resampling.NEAREST)

    def rgb(self):
        return self.im.convert("RGB")


PISTON = load(ROOT / "Textures/Things/Misc/MilkCumVisual/PistonRod.png")
HOSE = load(ROOT / "Textures/Things/Misc/MilkCumVisual/HoseSegment.png")
GAUGE_FRAME = load(ROOT / "Textures/Things/Misc/MilkCumVisual/TankGaugeEmpty.png")
GAUGE_FILL = load(ROOT / "Textures/Things/Misc/MilkCumVisual/TankGaugeFill.png")
ELEC = load(ROOT / "Textures/Things/Building/Production/MilkingPumpElectric.png")
MANUAL = load(ROOT / "Textures/Things/Building/Production/MilkingPump.png")
BEDSIDE = load(ROOT / "Textures/Things/Building/Production/BedsidePumpStation_south.png")
ANIMAL = load(ROOT / "Textures/Things/Building/Production/AnimalMilkingStation.png")
CHAIR = load(ROOT / "Integrations/RjwExBondage/Textures/Buildings/FuckMachines/AutoChair/FMAutoChair_south.png")
WOOD = load(ROOT / "Integrations/RjwExBondage/Textures/Buildings/FuckMachines/Wooden/FMWooden_south.png")
PAWN = load(ROOT / "协同工作/纳米衣贴图/身形/Naked_Female_BaseBody_south.png")
BREAST = load(ROOT / "协同工作/纳米衣贴图/乳房/Breasts_Female_3_south.png")


def pawn_sprite():
    canvas = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    canvas.alpha_composite(PAWN)
    canvas.alpha_composite(BREAST)
    return canvas


PAWN_FULL = pawn_sprite()
# 活塞原图是竖杆；软管原图是横管。裁边后把活塞转成横杆，才能按代码的 (长度, 宽度) 去画。
PISTON_CROP = crop_opaque(PISTON).rotate(90, expand=True, resample=Image.Resampling.NEAREST)
GAUGE_FRAME_CROP = crop_opaque(GAUGE_FRAME)
GAUGE_FILL_CROP = crop_opaque(GAUGE_FILL)
HOSE_CROP = crop_opaque(HOSE)


def draw_piston(scene, machine, tip):
    mx, mz = machine
    tx, tz = tip
    dx, dz = tx - mx, tz - mz
    length = hypot(dx, dz)
    if length < 0.02:
        return
    dirx, dirz = dx / length, dz / length
    yaw = atan2(dirx, dirz) * 180 / pi
    scene.draw_billboard(PISTON, (mx + tx) * 0.5, (mz + tz) * 0.5, length * 0.55, 0.16, yaw)


def draw_hose(scene, a, b, wiggle=0.0, width=0.14):
    ax, az = a
    bx, bz = b
    dx, dz = bx - ax, bz - az
    length = hypot(dx, dz)
    if length < 0.02:
        return
    dirx, dirz = dx / length, dz / length
    perpx, perpz = -dirz, dirx
    yaw = atan2(dirx, dirz) * 180 / pi
    n = max(1, ceil(length / 0.2))
    step = length / n
    for i in range(n):
        along = (i + 0.5) / n
        sway = sin(wiggle + i * 1.15) * 0.024 * (0.35 + 0.65 * sin(along * pi))
        mx = ax + dirx * (step * (i + 0.5)) + perpx * sway
        mz = az + dirz * (step * (i + 0.5)) + perpz * sway
        scene.draw_billboard(HOSE, mx, mz, length / n * 1.05, width, yaw)


def draw_gauge(scene, x, z, fill01, fill_color=None):
    fill01 = max(0.0, min(1.0, fill01))
    scene.draw_billboard(GAUGE_FRAME, x, z, 0.11, 0.34, 0)
    if fill01 > 0.01:
        if fill_color is None:
            t = fill01
            fill_color = (
                int(255 * (0.9 + 0.05 * t)),
                int(255 * (0.88 + 0.05 * t)),
                int(255 * (0.82 + 0.06 * t)),
                int(255 * (0.85 + 0.10 * t)),
            )
        fz = z - 0.15 * (1 - fill01)
        scene.draw_billboard(GAUGE_FILL, x, fz, 0.09, 0.3 * fill01, 0, fill_color)


def draw_mini(scene, x, z, fill01):
    fill01 = max(0.0, min(1.0, fill01))
    if fill01 < 0.01:
        return
    scene.draw_billboard(GAUGE_FRAME, x, z, 0.045, 0.12, 0, (255, 255, 255, 217))
    fz = z - 0.05 * (1 - fill01)
    scene.draw_billboard(GAUGE_FILL, x, fz, 0.038, 0.1 * fill01, 0, (235, 230, 214, 230))


def make_electric(progress, fill, working, cropped=False):
    sc = Scene(3.2, 3.4)
    sc.paste_centered(ELEC, 0, 0, 1.0)
    piston_tex = PISTON_CROP if cropped else PISTON
    hose_tex = HOSE_CROP if cropped else HOSE
    frame_tex = GAUGE_FRAME_CROP if cropped else GAUGE_FRAME
    fill_tex = GAUGE_FILL_CROP if cropped else GAUGE_FILL

    def piston(machine, tip):
        mx, mz = machine
        tx, tz = tip
        dx, dz = tx - mx, tz - mz
        length = hypot(dx, dz)
        if length < 0.02:
            return
        yaw = atan2(dx / length, dz / length) * 180 / pi
        if cropped:
            sc.draw_billboard(piston_tex, (mx + tx) * 0.5, (mz + tz) * 0.5, length * 0.55, 0.16, yaw - 90)
        else:
            sc.draw_billboard(piston_tex, (mx + tx) * 0.5, (mz + tz) * 0.5, length * 0.55, 0.16, yaw)

    def hose(a, b, wiggle=0.0, width=0.14):
        ax, az = a
        bx, bz = b
        dx, dz = bx - ax, bz - az
        length = hypot(dx, dz)
        if length < 0.02:
            return
        dirx, dirz = dx / length, dz / length
        perpx, perpz = -dirz, dirx
        yaw = atan2(dirx, dirz) * 180 / pi
        if cropped:
            yaw -= 90
        n = max(1, ceil(length / 0.2))
        step = length / n
        for i in range(n):
            along = (i + 0.5) / n
            sway = sin(wiggle + i * 1.15) * 0.024 * (0.35 + 0.65 * sin(along * pi))
            mx = ax + dirx * (step * (i + 0.5)) + perpx * sway
            mz = az + dirz * (step * (i + 0.5)) + perpz * sway
            sc.draw_billboard(hose_tex, mx, mz, length / n * 1.05, width, yaw)

    fill01 = max(0.0, min(1.0, fill))
    sc.draw_billboard(frame_tex, -0.18, 0.14, 0.11, 0.34, 0)
    if fill01 > 0.01:
        t = fill01
        c = (
            int(255 * (0.9 + 0.05 * t)),
            int(255 * (0.88 + 0.05 * t)),
            int(255 * (0.82 + 0.06 * t)),
            int(255 * (0.85 + 0.10 * t)),
        )
        sc.draw_billboard(fill_tex, -0.18, 0.14 - 0.15 * (1 - fill01), 0.09, 0.3 * fill01, 0, c)

    if working:
        user = (0.0, -1.0)
        sc.paste_centered(PAWN_FULL, user[0], user[1], PAWN_DRAW)
        to_user = (0.0, -1.0)
        phase = sin(progress * pi * 2 * 7)
        tip = (to_user[0] * (0.11 + phase * 0.085), to_user[1] * (0.11 + phase * 0.085))
        chest = (user[0] + to_user[0] * 0.1, user[1] + to_user[1] * 0.1)
        piston((0, 0), tip)
        piston(tip, chest)
        hook_l, hook_r = (-0.1, -0.08), (0.1, -0.08)
        cup_l = (chest[0] - 0.09, chest[1])
        cup_r = (chest[0] + 0.09, chest[1])
        hose(cup_l, hook_l, progress * 7 * pi * 2)
        hose(cup_r, hook_r, progress * 7 * pi * 2 + 1.7)
        draw_mini(sc, cup_l[0], cup_l[1] + 0.05, progress)
        draw_mini(sc, cup_r[0], cup_r[1] + 0.05, progress)
    return sc


def make_manual(fill, working):
    sc = Scene(3.2, 3.4)
    sc.paste_centered(MANUAL, 0, 0, 1.0)
    draw_gauge(sc, -0.18, 0.14, fill)
    if working:
        sc.paste_centered(PAWN_FULL, 0.0, -1.0, PAWN_DRAW)
        draw_hose(sc, (-0.15, 0.16), (0.0, -1.1), 0.4)
    return sc


def make_bedside(fill):
    sc = Scene(2.6, 2.6)
    sc.paste_centered(BEDSIDE, 0, 0, 1.0)
    draw_gauge(sc, -0.18, 0.14, fill)
    return sc


def make_animal(fill, working):
    sc = Scene(3.4, 3.4)
    sc.paste_centered(ANIMAL, 0, 0, 2.0)
    draw_gauge(sc, -0.35, 0.2, fill)
    if working:
        draw_hose(sc, (0.9, -0.9), (0.2, -0.1), 0.6)
    return sc


def make_chair(stroke, fill, pawn_on_top=True):
    sc = Scene(3.0, 3.2)
    sc.paste_centered(CHAIR, 0, 0, 1.0)
    facing = (0.0, -1.0)
    piston = (facing[0] * (0.11 + stroke * 0.085), facing[1] * (0.11 + stroke * 0.085))
    seat = (facing[0] * 0.06, facing[1] * 0.06)
    if not pawn_on_top:
        sc.paste_centered(PAWN_FULL, 0, 0, PAWN_DRAW)
    draw_piston(sc, (0, 0), piston)
    draw_piston(sc, piston, seat)
    draw_gauge(sc, -0.18, 0.14, fill)
    if pawn_on_top:
        sc.paste_centered(PAWN_FULL, 0, 0, PAWN_DRAW)
    return sc


def make_wood(stroke, pawn_on_top=True):
    sc = Scene(3.0, 3.2)
    sc.paste_centered(WOOD, 0, 0, 1.0)
    facing = (0.0, -1.0)
    piston = (facing[0] * (0.11 + stroke * 0.085), facing[1] * (0.11 + stroke * 0.085))
    seat = (facing[0] * 0.06, facing[1] * 0.06)
    if not pawn_on_top:
        sc.paste_centered(PAWN_FULL, 0, 0, PAWN_DRAW)
    draw_piston(sc, (0, 0), piston)
    draw_piston(sc, piston, seat)
    if pawn_on_top:
        sc.paste_centered(PAWN_FULL, 0, 0, PAWN_DRAW)
    return sc


def gauge_closeup(fill, fill_color=None):
    sc = Scene(1.2, 1.4, pad=8)
    draw_gauge(sc, 0, 0, fill, fill_color)
    return sc.crop_world(-0.22, -0.28, 0.22, 0.28, scale=4)


def cookie_cut(src):
    im = load(src)
    px = im.load()
    for y in range(im.size[1]):
        for x in range(im.size[0]):
            r, g, b, a = px[x, y]
            if a < 8:
                continue
            mx, mn = max(r, g, b), min(r, g, b)
            if mx - mn < 18 and 90 <= mx <= 230:
                px[x, y] = (r, g, b, 0)
            elif mx - mn < 12 and mx >= 230:
                px[x, y] = (r, g, b, 0)
            elif mx <= 50:
                px[x, y] = (r, g, b, 0)
    return im


def item_thumb(im, size=148):
    if not isinstance(im, Image.Image):
        im = load(im)
    canvas = Image.new("RGBA", im.size, (92, 92, 96, 255))
    canvas.alpha_composite(im.convert("RGBA"))
    canvas = canvas.convert("RGB")
    canvas.thumbnail((size, size), Image.Resampling.LANCZOS)
    out = Image.new("RGB", (size, size), (92, 92, 96))
    out.paste(canvas, ((size - canvas.size[0]) // 2, (size - canvas.size[1]) // 2))
    return out


def mech_piston_preview():
    im = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((232, 70, 280, 150), radius=8, fill=(90, 96, 104, 255), outline=(40, 44, 48, 255), width=4)
    d.rectangle((246, 150, 266, 390), fill=(168, 174, 182, 255), outline=(70, 74, 80, 255), width=3)
    d.ellipse((214, 372, 298, 456), fill=(120, 126, 134, 255), outline=(40, 44, 48, 255), width=4)
    d.ellipse((236, 394, 276, 434), fill=(188, 194, 200, 255))
    return im


elec_idle = make_electric(0.0, 0.40, False)
elec_in = make_electric(0.25, 0.55, True)
elec_out = make_electric(0.00, 0.70, True)
elec_in_crop = make_electric(0.25, 0.55, True, cropped=True)
elec_out_crop = make_electric(0.00, 0.70, True, cropped=True)
manual = make_manual(0.45, True)
bedside = make_bedside(0.62)
animal = make_animal(0.50, True)
chair_game = make_chair(0.85, 0.48, pawn_on_top=True)
chair_over = make_chair(0.85, 0.48, pawn_on_top=False)
wood_game = make_wood(0.20, pawn_on_top=True)
wood_over = make_wood(0.20, pawn_on_top=False)

map_cards = [
    ("电动挤奶泵 · 通电空闲", "液位条约 40%。活塞和软管只在机挤进行时出现。", elec_idle.rgb()),
    ("电动挤奶泵 · 工作收回", "活塞收回。两段往复杆从泵心拉向胸口。", elec_in.rgb()),
    ("电动挤奶泵 · 工作伸出", "同一套活塞伸出。软管连到左右杯。", elec_out.rgb()),
    ("挤奶泵 · 手动工作", "只有液位条和一根软管，没有活塞。", manual.rgb()),
    ("床边集液站 · 通电", "站旁液位条跟站内 12 堆储存走。", bedside.rgb()),
    ("动物挤奶站 · 工作", "2×2 站上液位条加软管，没有人形活塞。", animal.rgb()),
    ("高潮椅 · 按游戏层序", "小人画在活塞上面，椅和杆大部分被挡住。", chair_game.rgb()),
    ("木马 · 按游戏层序", "同样被骑手挡住。木马没有液位条。", wood_game.rgb()),
]

zoom_cards = [
    ("电动挤奶泵 · 收回近看", "现在贴图四周透明边很大，杆在地图上只剩细线。", elec_in.crop_world(-0.45, -1.25, 0.45, 0.35, 3)),
    ("电动挤奶泵 · 伸出近看", "伸出时仍是细线。代码尺寸没问题，是贴图有效像素太少。", elec_out.crop_world(-0.45, -1.25, 0.45, 0.35, 3)),
    ("优化预览 · 收回裁边", "未写入游戏。裁掉透明边后，同一代码尺寸能看清杆。", elec_in_crop.crop_world(-0.45, -1.25, 0.45, 0.35, 3)),
    ("优化预览 · 伸出裁边", "未写入游戏。液位条同样会变粗。", elec_out_crop.crop_world(-0.45, -1.25, 0.45, 0.35, 3)),
    ("高潮椅 · 活塞提到小人上", "对照用，未改代码。骑手会挡住现在这层活塞。", chair_over.crop_world(-0.55, -0.85, 0.55, 0.55, 3)),
    ("木马 · 活塞提到小人上", "对照用，未改代码。木马工作时同样画这两段杆。", wood_over.crop_world(-0.55, -0.85, 0.55, 0.55, 3)),
]

gauge_cards = [
    ("液位 0%", "空罐只画框。", gauge_closeup(0.0)),
    ("液位 35%", "奶油色填充从底部涨。", gauge_closeup(0.35)),
    ("液位 70%", "奶和精液现在共用这一色。", gauge_closeup(0.70)),
    ("液位 100%", "满罐。", gauge_closeup(1.0)),
    ("优化预览 · 奶白色", "未写入游戏。挤奶相关可改成乳白。", gauge_closeup(0.70, (245, 242, 232, 235))),
    ("优化预览 · 精液色", "未写入游戏。精液罐可改成更暖的乳白。", gauge_closeup(0.70, (236, 220, 186, 235))),
]

cookie_cards = [
    ("爱心曲奇 · 现在 a", "心形能认，灰底不透明。", item_thumb(ROOT / "Integrations/S16/Textures/Things/Food/LoveCookie/S16_LoveCookie_a.png")),
    ("爱心曲奇 · 现在 b", "两块心，同样灰底。", item_thumb(ROOT / "Integrations/S16/Textures/Things/Food/LoveCookie/S16_LoveCookie_b.png")),
    ("爱心曲奇 · 现在 c", "三块心，同样灰底。", item_thumb(ROOT / "Integrations/S16/Textures/Things/Food/LoveCookie/S16_LoveCookie_c.png")),
    ("优化预览 · a 去灰底", "未写入游戏。只去掉灰托盘和深色框。", item_thumb(cookie_cut(ROOT / "Integrations/S16/Textures/Things/Food/LoveCookie/S16_LoveCookie_a.png"))),
    ("优化预览 · b 去灰底", "未写入游戏。", item_thumb(cookie_cut(ROOT / "Integrations/S16/Textures/Things/Food/LoveCookie/S16_LoveCookie_b.png"))),
    ("优化预览 · c 去灰底", "未写入游戏。", item_thumb(cookie_cut(ROOT / "Integrations/S16/Textures/Things/Food/LoveCookie/S16_LoveCookie_c.png"))),
    ("活塞 · 现在", "外形接近假阳具。电动挤奶泵工作时也会画它。", item_thumb(PISTON)),
    ("优化预览 · 机械杆", "未写入游戏。挤奶台可改金属活塞，工位仍可用现在这根。", item_thumb(mech_piston_preview())),
]

cols = 4
card_w = 360
margin = 24
header_h = 86
section_gap = 36


def paste_fit(sheet, img, x, y, max_w, max_h):
    thumb = img.copy()
    thumb.thumbnail((max_w, max_h), Image.Resampling.NEAREST)
    sheet.paste(thumb, (x + (max_w - thumb.size[0]) // 2, y + (max_h - thumb.size[1]) // 2))


def section_h(n, h):
    return 34 + ((n + cols - 1) // cols) * h


W = margin * 2 + cols * card_w
H = (
    header_h
    + section_h(len(map_cards), 390)
    + section_gap
    + section_h(len(zoom_cards), 340)
    + section_gap
    + section_h(len(gauge_cards), 280)
    + section_gap
    + section_h(len(cookie_cards), 230)
    + 28
)
sheet = Image.new("RGB", (W, H), BG)
draw = ImageDraw.Draw(sheet)
draw.text((margin, 16), "活塞与液位效果对照", font=FONT_T, fill=WHITE)
draw.text((margin, 50), "按当前代码叠层尺寸重画 · 小人站在泵南侧一格 · 优化预览未写入游戏贴图", font=FONT_S, fill=MUTED)

y = header_h
draw.text((margin, y), "地图全貌", font=FONT, fill=WHITE)
y += 34
for i, (title, note, img) in enumerate(map_cards):
    r, c = divmod(i, cols)
    x = margin + c * card_w
    yy = y + r * 390
    draw.rounded_rectangle((x, yy, x + card_w - 16, yy + 374), radius=10, fill=CARD)
    paste_fit(sheet, img, x + 12, yy + 10, card_w - 40, 300)
    draw.text((x + 12, yy + 318), title, font=FONT, fill=WHITE)
    draw.text((x + 12, yy + 344), note, font=FONT_S, fill=MUTED)

y += ((len(map_cards) + cols - 1) // cols) * 390 + section_gap
draw.text((margin, y), "活塞近看", font=FONT, fill=WHITE)
y += 34
for i, (title, note, img) in enumerate(zoom_cards):
    r, c = divmod(i, cols)
    x = margin + c * card_w
    yy = y + r * 340
    draw.rounded_rectangle((x, yy, x + card_w - 16, yy + 324), radius=10, fill=CARD)
    paste_fit(sheet, img, x + 12, yy + 10, card_w - 40, 250)
    draw.text((x + 12, yy + 268), title, font=FONT, fill=WHITE)
    draw.text((x + 12, yy + 294), note, font=FONT_S, fill=MUTED)

y += ((len(zoom_cards) + cols - 1) // cols) * 340 + section_gap
draw.text((margin, y), "液位条近看，以及分色预览", font=FONT, fill=WHITE)
y += 34
for i, (title, note, img) in enumerate(gauge_cards):
    r, c = divmod(i, cols)
    x = margin + c * card_w
    yy = y + r * 280
    draw.rounded_rectangle((x, yy, x + card_w - 16, yy + 264), radius=10, fill=CARD)
    paste_fit(sheet, img, x + 12, yy + 10, card_w - 40, 190)
    draw.text((x + 12, yy + 208), title, font=FONT, fill=WHITE)
    draw.text((x + 12, yy + 234), note, font=FONT_S, fill=MUTED)

y += ((len(gauge_cards) + cols - 1) // cols) * 280 + section_gap
draw.text((margin, y), "爱心曲奇与活塞优化预览（未改游戏文件）", font=FONT, fill=AMBER)
y += 34
for i, (title, note, img) in enumerate(cookie_cards):
    r, c = divmod(i, cols)
    x = margin + c * card_w
    yy = y + r * 230
    draw.rounded_rectangle((x, yy, x + card_w - 16, yy + 214), radius=10, fill=CARD)
    sheet.paste(img, (x + (card_w - 16 - img.size[0]) // 2, yy + 12))
    draw.text((x + 12, yy + 168), title, font=FONT, fill=WHITE)
    draw.text((x + 12, yy + 194), note, font=FONT_S, fill=MUTED)

sheet.save(OUT, "PNG")
print(OUT, sheet.size)
