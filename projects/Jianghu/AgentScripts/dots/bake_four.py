"""4등신으로 다시 그린 사람 한 벌을 굽는다 — 싸움 · 걷기 · 달리기 · 절초 · 막기 · 이야기 몸짓 · 먹기 · 가부좌 · 낚시와 굴곡까지.

  python AgentScripts/dots/bake_four.py <원본 폴더> <모습> [한눈에 볼 그림.png]      (projects/Jianghu 에서)

원본 폴더의 짜임은 ArtDrafts/raw/hero4 와 같다. 줄마다 키는 pack.json 이 정하고, 없으면 아래 값이다. 없는 그림은 건너뛴다.
"""
import json
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bake_people as bp
import pack_dots as pd

STAND = 110          # 상투까지. 몸은 100칸이고 상투가 그 위로 솟는다
TALLS = {"stand": STAND, "guard": 99, "slash": STAND, "thrust": STAND, "hurt": 98, "leap": 73, "walk": 109, "pose": 72,
         "walk_front": STAND, "walk_back": STAND, "walk_front34": STAND, "walk_back34": STAND}


def main(folder, look):
    notes = folder + "/pack.json"
    own = json.load(open(notes, encoding="utf-8")) if os.path.exists(notes) else {}
    for name, tall in TALLS.items():
        own.setdefault(name, {}).setdefault("tall", tall)
    json.dump(own, open(notes, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    fighting = bp.DOTS + look + ".png"
    pd.TALL = STAND
    pd.sheet(folder, fighting)

    def through(kind, source, target, *more):
        if os.path.exists(source):
            getattr(pd, kind)(source, target, *more)
            bp.keep(pd.load(target), target)
            print("구움", target)

    bp.keep(pd.load(fighting), fighting)
    through("run", folder + "/run", bp.DOTS + "Run/" + look + ".png", fighting)
    through("acts", folder + "/acts", bp.DOTS + "Acts/" + look + ".png", fighting)
    through("acts", folder + "/defend", bp.DOTS + "Defend/" + look + ".png", fighting, pd.DEFENDS)
    through("talk", folder + "/talk.png", bp.DOTS + "Talk/" + look + ".png", fighting)
    through("strip", folder + "/lotus.png", bp.DOTS + "Lotus/" + look + ".png", 6, 70, 0)
    if os.path.exists(folder + "/eat.png"):
        seated = pd.rows_of(pd.load(bp.DOTS + "Talk/" + look + ".png")[:, :pd.CELL_W])
        bp.keep(bp.row(pd.load(folder + "/eat.png"), 4, lambda cuts: (seated[1] - seated[0]) / float(bp.tallest(cuts))), bp.DOTS + "Eat/" + look + ".png")
    if os.path.exists(folder + "/fish.png"):
        pd.strip(folder + "/fish.png", "Assets/Resources/Fishing/" + look + ".png", 7, STAND, 0)


def line(look, target):
    """동작마다 한두 칸씩 한 줄로 놓는다 — 머리 크기가 같은지 눈으로 본다."""
    parts = []
    for path, cells in ((look, [(5, 0), (0, 0), (1, 4), (1, 6), (2, 6), (3, 2), (4, 0), (4, 2), (6, 0), (6, 2), (7, 0), (8, 1), (9, 1), (10, 1), (11, 1)]),
                        ("Run/" + look, [(r, c) for r in range(5) for c in (0, 2)]), ("Acts/" + look, [(r, c) for r in range(8) for c in range(4)]),
                        ("Defend/" + look, [(r, c) for r in range(2) for c in range(4)]), ("Talk/" + look, [(0, c) for c in range(6)]), ("Eat/" + look, [(0, 0), (0, 2)]), ("Lotus/" + look, [(0, 0)])):
        a = Image.open(bp.DOTS + path + ".png").convert("RGBA")
        parts += [a.crop((c * pd.CELL_W, r * pd.CELL_H, (c + 1) * pd.CELL_W, (r + 1) * pd.CELL_H)) for r, c in cells]
    wide = 10
    out = Image.new("RGBA", (wide * 200, -(-len(parts) // wide) * pd.CELL_H), (60, 62, 72, 255))
    for i, p in enumerate(parts):
        out.alpha_composite(p.crop((28, 0, 228, pd.CELL_H)), (i % wide * 200, i // wide * pd.CELL_H))
    out.convert("RGB").save(target)


if __name__ == "__main__":
    main(*sys.argv[1:3])
    if len(sys.argv) > 3:
        line(sys.argv[2], sys.argv[3])
