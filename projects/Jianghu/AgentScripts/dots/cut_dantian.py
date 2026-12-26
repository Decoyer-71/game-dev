"""단전 문양과 특성망 문양을 게임의 판으로 묶는다. python AgentScripts/dots/cut_dantian.py

ArtDrafts/raw/dantian/meridian_3.png — 3x3: 남자 · 여자 · 은휴의 상 · 중 · 하단전. 침구동인처럼 혈도가 몸 위에 드러난다
ArtDrafts/raw/dantian/chest_woman.png — 여자의 중단전. 은휴도 이것을 쓴다
ArtDrafts/raw/dantian/belly_woman_4.png — 2x1: 여자 · 은휴의 하단전(belly_woman.py 가 그린다). 허리에서 띠까지 끊임없이 벌어진다
ArtDrafts/raw/dantian/axis_1.png(4x4) · axis_2.png(2x2) — 특성망의 능력 문양. 차례는 Core 의 BloomStat 과 같다
"""
import math

from PIL import Image

RAW, UI = "ArtDrafts/raw/dantian/", "Assets/Resources/Ui/"
CELL, MARK, ROOM = 192, 96, 178


def cell_of(sheet, across, index):
    side = sheet.width // across
    return sheet.crop((index % across * side, index // across * side, (index % across + 1) * side, (index // across + 1) * side))


def fitted(icon, side, room):
    """테두리를 잘라 내고 한 칸의 room 만큼으로 줄여 가운데에 놓는다."""
    icon = icon.crop(icon.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox())
    scale = room / max(icon.size)
    icon = icon.resize((round(icon.width * scale), round(icon.height * scale)), Image.LANCZOS)
    square = Image.new("RGBA", (side, side))
    square.paste(icon, ((side - icon.width) // 2, (side - icon.height) // 2))
    return square


def sealed(icon, deep):
    """둥근 테와 몸의 맨 위 사이에 남은 검은 틈을 살빛으로 채운다. 몸이 테에 잘려 위로 이어지는 것으로 보인다. deep 은 틈의 깊이다."""
    dot, mid, skin = icon.load(), icon.width / 2 - 0.5, (255, 200, 87, 255)

    def at(angle, far):
        return round(mid + math.cos(angle) * far), round(mid - math.sin(angle) * far)

    def flesh(c):
        return c[0] > 200 and c[1] > 125

    # 테의 안쪽 반지름 — 위쪽 반원에서 밖에서 안으로 가며 처음 검어지는 자리
    edges = []
    for step in range(20, 161, 2):
        far = next((r / 2 for r in range(178, 130, -1) if sum(dot[at(math.radians(step), r / 2)][:3]) < 120), None)
        if far:
            edges.append(far)
    ring = sorted(edges)[len(edges) // 2] + 1.6
    old = icon.copy().load()
    for y in range(icon.height // 5):
        for x in range(icon.width):
            far = math.hypot(x - mid, y - mid)
            if not ring - deep < far <= ring or old[x, y][2] > 150:
                continue
            angle = math.atan2(mid - y, x - mid)
            if any(flesh(old[at(angle, far - k)]) for k in range(1, deep) if math.hypot(*(a - mid for a in at(angle, far - k))) < ring - 2.5):
                dot[x, y] = skin
    return icon


def main():
    bodies = Image.open(RAW + "meridian_3.png").convert("RGBA")
    cells = [cell_of(bodies, 3, i) for i in range(9)]
    cells[4] = cells[7] = Image.open(RAW + "chest_woman.png").convert("RGBA")
    bellies = Image.open(RAW + "belly_woman_4.png").convert("RGBA")
    cells[5], cells[8] = cell_of(bellies, 2, 0), cell_of(bellies, 2, 1)
    for name, picks in (("dantian", cells[:6]), ("dantian_제천주인공", cells[6:])):
        board = Image.new("RGBA", (3 * CELL, len(picks) // 3 * CELL))
        for i, pick in enumerate(picks):
            icon = fitted(pick, CELL, ROOM)
            board.paste(icon if i % 3 == 0 else sealed(icon, 9 if name == "dantian" and i < 3 else 4), (i % 3 * CELL, i // 3 * CELL))
        board.save(UI + name + ".png")

    axes = [cell_of(Image.open(RAW + "axis_1.png").convert("RGBA"), 4, i) for i in range(16)] + [cell_of(Image.open(RAW + "axis_2.png").convert("RGBA"), 2, i) for i in range(4)]
    board = Image.new("RGBA", (5 * MARK, 4 * MARK))
    for i, icon in enumerate(axes):
        board.paste(fitted(icon, MARK, MARK - 6), (i % 5 * MARK, i // 5 * MARK))
    board.save(UI + "bloom.png")


if __name__ == "__main__":
    main()
