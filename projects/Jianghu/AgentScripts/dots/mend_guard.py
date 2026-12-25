"""은휴의 앉은 그림책에서 코등이를 제자리로 옮긴다 → Resources/Cutin/제천주인공_seat_film.png (그 자리에서 고친다)

  python AgentScripts/dots/mend_guard.py        (projects/Jianghu 에서. film_sheet.py 로 seat 를 다시 구웠으면 뒤이어 한 번 돌린다)

영상이 칼을 조금 뽑는 장(81·82)에서 코등이를 자루가 아니라 칼집 입에 그렸다. 넣는 장면에서 거꾸로 넘기면 칼끝이 자루에서 돋은 것처럼 보인다(2026-12-26 사용자).
닫힌 장(80)의 코등이를 떠서 자루 끝에 붙이고, 칼집 입에 남은 것은 짧은 쇠테로 깎는다.
"""
import numpy as np
from PIL import Image

SHEET, CELL = "Assets/Resources/Cutin/제천주인공_seat_film.png", (480, 270)
SHUT, OPEN = 80, (81, 82)
GUARD = (192, 154, 201, 175)          # 닫힌 장의 코등이
GRIP = (202, 151)                     # 뽑은 장에서 코등이가 놓일 왼쪽 위. 자루가 여기서 시작한다
MOUTH = (174, 156, 181, 174)          # 칼집 입에 잘못 그려진 코등이
RING = (160, 169)                     # 쇠테로 남길 높이


def main():
    sheet = np.array(Image.open(SHEET).convert("RGBA"))
    columns = sheet.shape[1] // CELL[0]

    def page(index):
        x, y = index % columns * CELL[0], index // columns * CELL[1]
        return sheet[y:y + CELL[1], x:x + CELL[0]]

    left, top, right, low = GUARD
    guard = page(SHUT)[top:low, left:right].copy()
    for index in OPEN:
        cell = page(index)
        x0, y0, x1, y1 = MOUTH
        for y in range(y0, y1):
            if RING[0] <= y < RING[1]:
                continue
            cell[y, x0:x1] = cell[y, x1 + 1]          # 쇠테 위아래는 바로 옆 옷 빛으로 메운다
        x, y = GRIP
        cell[y:y + guard.shape[0], x:x + guard.shape[1]] = guard
    Image.fromarray(sheet).save(SHEET)


if __name__ == "__main__":
    main()
