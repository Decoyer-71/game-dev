"""GPT 가 초록 바탕에 그린 사람 동작을 전부 구워 넣는다. 다시 돌려도 같은 결과다.

  python AgentScripts/dots/bake_people.py [walk] [run] [eat] [nap]      (projects/Jianghu 에서. 안 적으면 전부)

  walk  ArtDrafts/raw/walk2/<이름>.png     여섯 장 옆걸음        → Resources/Dots/Walk/<이름>.png
  run   ArtDrafts/raw/runfront/<모습>/     앞 · 뒤 달리기 여섯 장  → Resources/Dots/Run/<모습>.png 의 둘째 · 셋째 줄
  eat   ArtDrafts/raw/eat/<이름>.png       앉아 먹는 네 장        → Resources/Dots/Eat/<이름>.png
  nap   ArtDrafts/raw/sleep/<이름>.png     누워 숨 쉬는 두 장(위아래) → Resources/Rest/nap_<이름>.png

⚠ 키는 언제나 싸움 시트의 서기(여섯째 줄 첫 칸)에서 잰다. 사람이 걷다가 커지거나 줄지 않게.
"""
import glob
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import give_relief
import pack_dots as pd
from unscreen import unscreen

DOTS, RAW = "Assets/Resources/Dots/", "ArtDrafts/raw/"


def standing(look):
    top, bottom = pd.rows_of(pd.load(DOTS + look + ".png")[5 * pd.CELL_H:6 * pd.CELL_H, :pd.CELL_W])
    return bottom - top


def drawn(path):
    return np.array(unscreen(path))


def row(picture, count, scale_of):
    """count 명을 칸에 앉힌다. scale_of(조각들) 이 크기를 정한다."""
    cuts, floor = pd.split(picture, count, 0.1), pd.rows_of(picture)[1]
    scale = scale_of(cuts)
    out = np.zeros((pd.CELL_H, pd.CELL_W * count, 4), "uint8")
    for i, cut in enumerate(cuts):
        pd.place(out[:, i * pd.CELL_W:(i + 1) * pd.CELL_W], pd.regrid(cut[:floor], scale, 40), pd.FOOT)
    return out


def keep(out, target, shaded=True):
    os.makedirs(os.path.dirname(target), exist_ok=True)
    Image.fromarray(out).save(target)
    if shaded:
        relief = target.replace("/Dots/", "/Relief/")
        os.makedirs(os.path.dirname(relief), exist_ok=True)
        give_relief.relief(target).save(relief)


def tallest(cuts):
    return max(np.ptp(pd.rows_of(cut)) for cut in cuts)


def names(folder):
    return sorted(os.path.basename(p)[:-4] for p in glob.glob(RAW + folder + "/*.png") if not p[:-4].endswith("_본"))


def walk():
    for look in names("walk2"):
        keep(row(drawn(RAW + "walk2/" + look + ".png"), 6, lambda cuts: standing(look) / float(tallest(cuts))), DOTS + "Walk/" + look + ".png")


def run():
    for folder in sorted(glob.glob(RAW + "runfront/*/")):
        look = os.path.basename(folder[:-1])
        sheet = pd.load(DOTS + "Run/" + look + ".png")
        for line, name in ((1, "front"), (2, "back")):
            sheet[line * pd.CELL_H:(line + 1) * pd.CELL_H] = row(drawn(folder + name + ".png"), 6, lambda cuts: standing(look) / float(tallest(cuts)))
        keep(sheet, DOTS + "Run/" + look + ".png")


def eat():
    for look in ("주인공", "사파주인공", "마교주인공"):
        seated = pd.rows_of(pd.load(DOTS + "Talk/" + look + ".png")[:, :pd.CELL_W])          # 걸상에 앉은 몸과 같은 키
        keep(row(drawn(RAW + "eat/" + look + ".png"), 4, lambda cuts: (seated[1] - seated[0]) / float(tallest(cuts))), DOTS + "Eat/" + look + ".png")


def nap(wide=172):
    for look in ("주인공", "사파주인공", "마교주인공"):
        a = drawn(RAW + "sleep/" + look + ".png")
        halves = [pd.trim(a[:a.shape[0] // 2]), pd.trim(a[a.shape[0] // 2:])]
        scale = (wide - 4) / float(max(h.shape[1] for h in halves))
        out = np.zeros((84, wide * 2, 4), "uint8")
        for i, half in enumerate(halves):
            piece = pd.regrid(half, scale, 40)
            out[84 - piece.shape[0]:, i * wide + 2:i * wide + 2 + piece.shape[1]] = piece[-84:]
        keep(out, "Assets/Resources/Rest/nap_" + look + ".png", False)


if __name__ == "__main__":
    for kind in sys.argv[1:] or ("walk", "run", "eat", "nap"):
        globals()[kind]()
        print("구움", kind)
