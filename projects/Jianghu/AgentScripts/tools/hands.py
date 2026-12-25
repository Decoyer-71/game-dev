"""그림에서 손을 네 배로 키워 한 장에 늘어놓는다. 사용자에게 보내기 전에 손을 검수할 때 쓴다.

python AgentScripts/tools/hands.py <낼 그림.png> <그림> <가운데 x,y> [x,y ...] [<그림> <x,y> ...]
자리는 원본의 픽셀. 한 칸은 원본의 170x170 이다.
"""
import sys
from PIL import Image

SIDE, TIMES = 170, 4


def main():
    out, rest = sys.argv[1], sys.argv[2:]
    cells, sheet = [], None
    for word in rest:
        if "," in word and word.replace(",", "").isdigit():
            x, y = map(int, word.split(","))
            box = (x - SIDE // 2, y - SIDE // 2, x + SIDE // 2, y + SIDE // 2)
            cells.append(sheet.crop(box).resize((SIDE * TIMES, SIDE * TIMES), Image.NEAREST))
        else:
            sheet = Image.open(word).convert("RGB")
    board = Image.new("RGB", (len(cells) * (SIDE * TIMES + 10), SIDE * TIMES), (90, 94, 104))
    for i, cell in enumerate(cells):
        board.paste(cell, (i * (SIDE * TIMES + 10), 0))
    board.save(out)


if __name__ == "__main__":
    main()
