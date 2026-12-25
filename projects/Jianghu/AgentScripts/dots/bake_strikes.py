"""앞(카메라)과 뒤(화면 안쪽)를 보고 베는 몸짓을 묶는다 → Resources/Dots/Strike/<시트 이름>.png 와 그 굴곡.

  python AgentScripts/dots/bake_strikes.py [영문 이름 …]        처음 차림을 굽고, 갈아입힌 그림이 있는 차림까지 접는다
  python AgentScripts/dots/bake_strikes.py page [영문 이름 …]   차림을 갈아입힐 쪽(<영문 이름>/dress/page_N.png)을 구운 시트에서 뽑는다

(projects/Jianghu 에서) 원본은 ArtDrafts/raw/strike/<영문 이름>/{front,back}.png — 한 줄에 다섯 사람, 첫 사람은 그쪽을 보고 선 모습(크기를 재는 자, 버린다),
나머지는 당김 · 휘두름 · 끝까지 뻗음 · 거둠. 차림은 <영문 이름>/dress_<차림>/page_N.png 에 GPT 가 옷만 갈아입혀 둔다(redress.py 와 같은 방식).
칸과 발 자리는 Defend 와 같다. 첫 줄이 앞, 둘째 줄이 뒤. 어긋난 장은 <영문 이름>/pack.json 에 {"front": {"scale": 1.0, "shift": [0, 0, 0, 0], "lift": [0, 0, 0, 0]}}
"""
import json
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import give_relief
import pack_dots as pd
import redress

RAW, DOTS, RELIEF = "ArtDrafts/raw/strike/", "Assets/Resources/Dots/", "Assets/Resources/Relief/Strike/"
WHO = {"kangwoon": "주인공", "dokyung": "사파주인공", "jiheon": "마교주인공", "eunhyu": "제천주인공"}
ROWS = (("front", 8), ("back", 9))       # 싸움 시트의 앞걸음 · 뒷걸음 줄. 둘째 장이 발을 모으고 선 모습이다


def feet(piece):
    """발바닥의 높이와 두 발의 가운데. 가는 칼날은 깎아 내고 몸만 본다."""
    body = ndimage.binary_opening(piece[..., 3] > 0, np.ones((6, 6)))
    marks, _ = ndimage.label(body)
    body = marks == np.bincount(marks.ravel())[1:].argmax() + 1
    low = np.where(body.any(1))[0][-1] + 1
    xs = np.where(body[low - 14:low].any(0))[0]
    return low, (xs[0] + xs[-1] + 1) / 2.0


def bake(name):
    look, folder = WHO[name], RAW + name + "/"
    notes = json.load(open(folder + "pack.json", encoding="utf-8")) if os.path.exists(folder + "pack.json") else {}
    fighting = pd.load(DOTS + look + ".png")
    out = np.zeros((pd.CELL_H * len(ROWS), pd.CELL_W * 4, 4), "uint8")
    for row, (side, line) in enumerate(ROWS):
        note = notes.get(side, {})
        stand = pd.rows_of(fighting[line * pd.CELL_H:(line + 1) * pd.CELL_H, pd.CELL_W:pd.CELL_W * 2])
        cuts = pd.split(pd.load(folder + side + ".png"), 5, 0.1)
        ruler = pd.rows_of(cuts[0])
        scale = (stand[1] - stand[0]) / float(ruler[1] - ruler[0]) * note.get("scale", 1.0)
        for i, cut in enumerate(cuts[1:]):
            piece = pd.regrid(pd.trim(cut), scale, 48)
            low, middle = feet(piece)
            top = pd.CELL_H - pd.FOOT - low - note.get("lift", [0] * 4)[i]
            left = int(round(pd.CELL_W / 2 - middle)) + note.get("shift", [0] * 4)[i]
            h, w = piece.shape[:2]
            if top < 0 or left < 0 or top + h > pd.CELL_H or left + w > pd.CELL_W:
                raise SystemExit("칸을 넘는다: %s %s %d — 위 %d 왼쪽 %d 크기 %d×%d" % (name, side, i + 1, top, left, w, h))
            out[row * pd.CELL_H + top:row * pd.CELL_H + top + h, i * pd.CELL_W + left:i * pd.CELL_W + left + w] = piece
            print(name, side, i + 1, "키", low, "너비", w, "발밑", h - low)
    save(out, look)


def save(sheet, look):
    Image.fromarray(sheet).save(DOTS + "Strike/" + look + ".png")
    give_relief.relief(DOTS + "Strike/" + look + ".png").save(RELIEF + look + ".png")


def dress(name):
    folder = RAW + name + "/"
    for each in sorted(os.listdir(folder)):
        if each.startswith("dress_"):
            look = WHO[name] + each[5:]
            redress.fold(folder + "dress", folder + each, look)
            save(pd.load(DOTS + "Strike/" + look + ".png"), look)


def main(*words):
    os.makedirs(DOTS + "Strike", exist_ok=True)
    os.makedirs(RELIEF, exist_ok=True)
    paging = words[:1] == ("page",)
    for name in words[paging:] or WHO:
        if paging:
            redress.page(WHO[name], RAW + name + "/dress", "Strike")
        else:
            bake(name)
            dress(name)


if __name__ == "__main__":
    main(*sys.argv[1:])
