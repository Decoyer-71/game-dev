"""은휴의 납검 그림책에서 칼날을 코등이까지 잇는다 → Resources/Cutin/제천주인공_sheathe_film.png (그 자리에서 고친다)

  python AgentScripts/dots/mend_blade.py        (projects/Jianghu 에서. film_sheet.py 로 sheathe 를 다시 구웠으면 뒤이어 한 번 돌린다)

영상이 칼집 위에 칼을 얹는 장(25~35)에서 칼날의 자루 쪽 끝을 칼끝처럼 뾰족하게 그려, 자루와 칼이 떨어져 보였다(2026-12-26 사용자).
아직 너비가 온전한 자리의 칼날 한 줄을 떠서, 날의 기울기대로 옮겨 가며 코등이까지 채운다.
"""
import numpy as np
from PIL import Image

SHEET, CELL, COLUMNS = "Assets/Resources/Cutin/제천주인공_sheathe_film.png", (640, 360), 6
PAGES = range(25, 36)
WHOLE = (296, 308)                    # 너비가 온전한 칼날. 이 구간을 되풀이한다 — 한 번 되풀이할 때마다 날이 꼭 한 칸 오른다
BAND = 5                              # 칼날의 가운데에서 위아래로 옮길 높이


def guard(cell):
    """코등이의 왼쪽 가장자리 — 칼날 높이보다 위까지 밝은 첫 줄."""
    for x in range(312, 340):
        column = cell[246:254, x, :3].astype(int)
        if (column.min(axis=1) > 95).sum() >= 5 and np.ptp(column, axis=1).mean() < 45:
            return x
    raise ValueError("코등이가 없다")


def middle(cell, x):
    column = cell[252:276, x, :3].astype(int)
    bright = np.flatnonzero(column.min(axis=1) > 120)
    return 252 + (bright[0] + bright[bright < bright[0] + 9][-1]) / 2


def main():
    sheet = np.array(Image.open(SHEET).convert("RGBA"))
    for index in PAGES:
        x, y = index % COLUMNS * CELL[0], index // COLUMNS * CELL[1]
        cell = sheet[y:y + CELL[1], x:x + CELL[0]]
        end, start = guard(cell), WHOLE[1]
        base = middle(cell, 300)
        old = cell.copy()
        for to in range(start, end):
            again, source = divmod(to - WHOLE[0], WHOLE[1] - WHOLE[0])
            source, a = source + WHOLE[0], round(base)
            b = a - again
            cell[b - BAND:b + BAND + 1, to] = old[a - BAND:a + BAND + 1, source]
        print(index, "코등이", end, "가운데", base)
    Image.fromarray(sheet).save(SHEET, optimize=True)


if __name__ == "__main__":
    main()
