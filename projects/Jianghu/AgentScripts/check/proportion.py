"""사람의 비율을 강운 옆에 세워 눈으로 잰다 (docs/ART.md §2-0 — 어른 3.5등신, 머리 26~30칸).

  python AgentScripts/check/proportion.py <결과.png> [모습 …]      모습을 안 적으면 모두

서 있는 첫 칸(없으면 겨눔)을 게임에서 보이는 크기 그대로 늘어놓는다. 줄마다 첫 자리는 강운이다.
노란 띠가 강운의 머리(정수리~턱) 높이다. 똑바로 선 어른의 머리는 이 띠와 같은 두께여야 한다.
이름 옆의 수는 선 키(칸)다.
"""
import glob
import os
import sys

from PIL import Image, ImageDraw, ImageFont

DOTS, CELL_W, CELL_H, STAND = "Assets/Resources/Dots/", 256, 176, 5
MODEL, CROWN, CHIN = "주인공", 92, 64      # 강운의 정수리(상투 빼고)와 턱이 발바닥에서 몇 칸 위인가
ZOOM, COLUMNS, WIDTH, FLOOR, HEIGHT = 2, 11, 180, 300, 345


def standing(name):
    sheet = Image.open(DOTS + name + ".png").convert("RGBA")
    for row in (STAND, 0):
        cell = sheet.crop((0, row * CELL_H, CELL_W, (row + 1) * CELL_H))
        if cell.getbbox():
            return cell.crop(cell.getbbox())
    return None


def main():
    out, names = sys.argv[1], sys.argv[2:]
    if not names:
        names = [os.path.basename(p)[:-4] for p in sorted(glob.glob(DOTS + "*.png")) if "_" not in os.path.basename(p)]
    names = [n for n in names if n != MODEL]
    rows = [[MODEL] + names[i:i + COLUMNS - 1] for i in range(0, len(names), COLUMNS - 1)]
    font = ImageFont.truetype("Assets/Resources/Fonts/NotoSansKR-Medium.otf", 20)
    page = Image.new("RGB", (COLUMNS * WIDTH, len(rows) * HEIGHT), (52, 52, 60))
    draw = ImageDraw.Draw(page)
    for r, row in enumerate(rows):
        floor = r * HEIGHT + FLOOR
        draw.rectangle((0, floor - CROWN * ZOOM, page.width, floor - CHIN * ZOOM), fill=(96, 88, 52))
        for c, name in enumerate(row):
            body = standing(name)
            if body is None:
                continue
            tall = body.height
            body = body.resize((body.width * ZOOM, tall * ZOOM), Image.NEAREST)
            page.paste(body, (c * WIDTH + (WIDTH - body.width) // 2, floor - body.height), body)
            draw.text((c * WIDTH + 6, floor + 6), "%s %d" % (name, tall), font=font, fill="white")
    page.save(out)


if __name__ == "__main__":
    main()
