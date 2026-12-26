"""여자 하단전 문양의 몸을 다시 그린다. python AgentScripts/dots/belly_woman.py

belly_woman_3.png 의 테 · 띠 · 치마를 쓰고, 몸과 혈도만 새로 그려 belly_woman_4.png 로 낸다.
⚠ 옆선은 허리에서 띠까지 끊임없이 벌어진다. 띠 위에서 가장 넓었다가 말려 들어가면 띠에 눌린 옆구리살로 보인다(2026-12-26)
"""
import math
import numpy as np
from PIL import Image, ImageDraw

RAW = "ArtDrafts/raw/dantian/"
SKIN, SHADE, LIGHT = (255, 200, 87, 255), (212, 139, 22, 255), (255, 251, 220, 255)
CHEST, WAIST, HIP = 138, 103, 158         # 반폭. 가슴과 허리의 비는 여자 중단전 그림의 몸통과 같다(1.3)
TOP, NARROW, BELT = 104, 222, 352         # 옆선이 테에 닿는 곳 · 가장 잘록한 곳 · 띠의 끝
BUST = (74, 106, 71, 54)                  # 가슴의 가운데(x, y)와 반지름
MID, INNER = 256, 207                     # 가운데 · 테 안쪽 반지름


def ease(t):
    return t * t * (3 - 2 * t)


def half(y):
    """그 높이에서 몸의 반폭. 띠에 닿을 때에도 아직 벌어지는 중이다."""
    if y < NARROW:
        # 등의 선은 겨드랑이 쪽으로 계속 벌어지며 테에 닿는다. 넓어지다 멈추면 모래시계로 보인다
        return WAIST + (CHEST - WAIST) * ease(min(1.3, (NARROW - y) / (NARROW - TOP)) * 0.72) / ease(0.72)
    return WAIST + (HIP - WAIST) * ease(min(1.2, (y - NARROW) / (BELT - NARROW)) * 0.90) / ease(0.90)


def belt_top(x):
    return 361 - 19 * ((x - MID) / 148) ** 2


def drawn(cell):
    old = np.array(cell)
    ys, xs = np.mgrid[0:512, 0:512]
    disc = (xs - MID) ** 2 + (ys - MID) ** 2 < INNER ** 2
    out = old.copy()
    out[disc] = (0, 0, 0, 255)
    cx, cy, rx, ry = BUST
    edge = [cx + rx * math.sqrt(max(0, 1 - ((y - cy) / ry) ** 2)) if abs(y - cy) < ry else 0 for y in range(512)]
    width = np.array([max(half(y), edge[y]) for y in range(512)])[:, None]
    out[disc & (np.abs(xs - MID) <= width) & (ys < 380)] = SKIN

    # 띠와 치마는 골반의 폭을 이어받아 옆으로 편다
    stretch = HIP / 149
    from_x = np.clip(np.round(MID + (xs - MID) / stretch).astype(int), 0, 511)
    lower = disc & (ys >= belt_top(from_x) - 1)
    out[lower] = old[ys, from_x][lower]

    board = Image.fromarray(out)
    pen = ImageDraw.Draw(board)
    for side in (-1, 1):
        # 가슴 아래의 둥근 선. 바깥쪽 끝이 옆선의 굴곡과 이어진다. 가운데로 갈수록 옅고 가늘다
        cx, cy, rx, ry = BUST
        rim = [(MID + side * (cx + rx * math.cos(math.radians(a))), cy + ry * math.sin(math.radians(a))) for a in range(4, 153, 4)]
        for k, (x, y) in enumerate(rim):
            thick = 1.5 + 4.5 * math.sin(math.pi * min(1, (k + 3) / len(rim))) ** 0.7
            pen.ellipse((x - thick, y - thick * 1.6, x + thick, y + thick * 0.4), fill=SHADE)

    def curve(share, start, end, inward=0.0):
        return [(MID + share * (half(y) - inward * (y - start) / (end - start)), y) for y in range(start, end + 1, 3)]

    drop = 332
    roads, points = [[(MID, 62), (MID, drop)]], [(MID, 90), (MID, 222)]
    for side in (-1, 1):
        far, near = curve(side * 0.76, 82, 280, 18), curve(side * 0.36, 78, 314, 14)
        roads += [far + [near[-1]], near + [(MID, drop)]]
        points += [min(far, key=lambda p: abs(p[1] - 118)), far[-1], min(near, key=lambda p: abs(p[1] - 124)), min(near, key=lambda p: abs(p[1] - 200)), near[-1]]
    for color, more in ((SHADE, 4), (LIGHT, 0)):
        for road in roads:
            pen.line(road, fill=color, width=10 + more * 2, joint="curve")
            for x, y in (road[0],):
                pen.ellipse((x - 5 - more, y - 5 - more, x + 5 + more, y + 5 + more), fill=color)
        for x, y in points:
            pen.ellipse((x - 11 - more, y - 11 - more, x + 11 + more, y + 11 + more), fill=color)
        pen.ellipse((MID - 22 - more, drop - 22 - more, MID + 22 + more, drop + 22 + more), fill=color)
    pen.ellipse((MID - 5, 256, MID + 5, 266), fill=(0, 0, 0, 255), outline=SHADE)
    # 손으로 찍은 도트처럼 굵기를 맞춘다
    whole = np.array(board.resize((192, 192), Image.LANCZOS).resize((512, 512), Image.NEAREST))
    ring = ~disc
    whole[ring] = old[ring]
    return Image.fromarray(whole)


def main():
    sheet = Image.open(RAW + "belly_woman_3.png").convert("RGBA")
    fresh = Image.new("RGBA", sheet.size)
    for i in range(2):
        fresh.paste(drawn(sheet.crop((i * 512, 0, i * 512 + 512, 512))), (i * 512, 0))
    fresh.save(RAW + "belly_woman_4.png")


if __name__ == "__main__":
    main()
