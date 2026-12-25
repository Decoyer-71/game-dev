"""던지는 병기의 도트 — Resources/Stage/Thrown.png. 한 칸 48×16, 위에서부터 비도 · 표창 · 침. 날이 오른쪽을 본다.
python AgentScripts/fx/draw_thrown.py"""
from PIL import Image

W, H = 48, 16
INK, STEEL, PALE, SHADE = (24, 20, 26, 255), (196, 206, 220, 255), (250, 252, 255, 255), (112, 124, 146, 255)
RED, DEEP, WOOD, GOLD = (206, 44, 40, 255), (128, 22, 30, 255), (92, 60, 40, 255), (216, 166, 72, 255)


def outline(cell):
    src = cell.copy()
    for y in range(H):
        for x in range(W):
            if src.getpixel((x, y))[3]:
                continue
            if any(0 <= x + a < W and 0 <= y + b < H and src.getpixel((x + a, y + b))[3] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                cell.putpixel((x, y), INK)
    return cell


def rows(text):
    """글자로 찍은 도트를 칸 가운데에 놓는다. 날끝이 오른쪽이다."""
    ink = {"s": STEEL, "w": PALE, "d": SHADE, "r": RED, "R": DEEP, "b": WOOD, "g": GOLD}
    lines = text.strip("\n").split("\n")
    cell, left, top = Image.new("RGBA", (W, H)), (W - max(map(len, lines))) // 2, (H - len(lines)) // 2
    for y, line in enumerate(lines):
        for x, c in enumerate(line):
            if c in ink:
                cell.putpixel((left + x, top + y), ink[c])
    return outline(cell)


# 비도 — 손가락 셋으로 쥐는 얇은 칼. 고리 하나에 가는 자루, 버들잎 날.
KNIFE = """
.gg........sssssss.......
g..gbRbRbwwwwwwwwwwwwwwww
.gg........ddddddddd.....
"""
# 표창 — 짧고 단단한 송곳날에 붉은 수실 한 가닥.
DART = """
r..........sss.......
.rr.r.gggwwwwwwwwwwww
...r.r.....ddd.......
"""
NEEDLE = """
wwwwwwwwwwwwww
"""

sheet = Image.new("RGBA", (W, H * 3))
for row, made in enumerate((rows(KNIFE), rows(DART), rows(NEEDLE))):
    sheet.paste(made, (0, row * H))
sheet.save("Assets/Resources/Stage/Thrown.png")
