"""단전 문양과 특성망 문양을 게임의 판으로 묶는다. python AgentScripts/dots/cut_dantian.py

ArtDrafts/raw/dantian/meridian_3.png — 3x3: 남자 · 여자 · 은휴의 상 · 중 · 하단전. 침구동인처럼 혈도가 몸 위에 드러난다
ArtDrafts/raw/dantian/chest_woman.png — 여자의 중단전. 은휴도 이것을 쓴다
ArtDrafts/raw/dantian/belly_woman.png — 2x1: 여자 · 은휴의 하단전. 남자의 것과 같은 높이에서 잘랐다
ArtDrafts/raw/dantian/axis_1.png(4x4) · axis_2.png(2x2) — 특성망의 능력 문양. 차례는 Core 의 BloomStat 과 같다
"""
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


def main():
    bodies = Image.open(RAW + "meridian_3.png").convert("RGBA")
    cells = [cell_of(bodies, 3, i) for i in range(9)]
    cells[4] = cells[7] = Image.open(RAW + "chest_woman.png").convert("RGBA")
    bellies = Image.open(RAW + "belly_woman.png").convert("RGBA")
    cells[5], cells[8] = cell_of(bellies, 2, 0), cell_of(bellies, 2, 1)
    for name, picks in (("dantian", cells[:6]), ("dantian_제천주인공", cells[6:])):
        board = Image.new("RGBA", (3 * CELL, len(picks) // 3 * CELL))
        for i, pick in enumerate(picks):
            board.paste(fitted(pick, CELL, ROOM), (i % 3 * CELL, i // 3 * CELL))
        board.save(UI + name + ".png")

    axes = [cell_of(Image.open(RAW + "axis_1.png").convert("RGBA"), 4, i) for i in range(16)] + [cell_of(Image.open(RAW + "axis_2.png").convert("RGBA"), 2, i) for i in range(4)]
    board = Image.new("RGBA", (5 * MARK, 4 * MARK))
    for i, icon in enumerate(axes):
        board.paste(fitted(icon, MARK, MARK - 6), (i % 5 * MARK, i // 5 * MARK))
    board.save(UI + "bloom.png")


if __name__ == "__main__":
    main()
