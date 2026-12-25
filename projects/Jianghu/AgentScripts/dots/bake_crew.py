"""한 사람의 동작 한 벌을 굽는다 — 싸움 · 걷기 · 막기 · 이야기 몸짓 · 마을 모습과 굴곡까지. 다시 돌려도 같은 결과다.

  python AgentScripts/dots/bake_crew.py <이름> [모습] [한눈에 볼 그림.png]      (projects/Jianghu 에서. 모습을 안 적으면 이름과 같다)

원본은 ArtDrafts/raw/crew/<이름>/ — stand guard slash thrust hurt leap walk(8) pose · walk6 · defend/{block,evade} · talk · life/{work,walk}.
없는 그림은 건너뛴다. pack.json 의 "body" 는 선 몸의 키(기본 98), 줄마다 {"tall": 도트} 를 적으면 그것이 이긴다.

⚠ 키는 창끝과 칼끝을 뺀 몸으로 잰다. 겨눔의 키는 본(model/<이름>.png)의 두 사람을 견주어 정하므로 자세마다 머리 크기가 같다.
"""
import json
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bake_people as bp
import pack_dots as pd

CREW = "ArtDrafts/raw/crew/"
CROUCH = {"leap": 0.78, "pose": 0.72, "hurt": 1.0}      # 겨눔에 견준 첫 사람의 몸. 웅크림 · 무릎 꿇음


def body(cut, tall):
    """그림(원본 화소)에서 창끝을 뺀 몸의 높이. tall 은 몸의 키가 대략 몇 도트인가."""
    top, bottom = pd.rows_of(cut)
    solid = cut[top:bottom, :, 3] > 127
    need = max(3, int((bottom - top) * 9.0 / tall))
    run = np.cumsum(np.pad(solid.astype(np.int32), ((0, 0), (1, 0))), axis=1)
    wide = np.where(((run[:, need:] - run[:, :-need]) == need).any(1))[0]
    return bottom - top - wide[0]


def split(path, count):
    return pd.split(pd.load(path), count, 0.1)


def main(name, look):
    folder = CREW + name
    notes = folder + "/pack.json"
    own = json.load(open(notes, encoding="utf-8")) if os.path.exists(notes) else {}
    stand_body = own.get("body", 98)
    model = split(CREW + "model/" + name + ".png", 2)
    guard_body = stand_body * body(model[1], 90) / float(body(model[0], 100))
    note = {}
    for row, count in (("stand", 1), ("guard", 4), ("slash", 6), ("thrust", 6), ("hurt", 3), ("leap", 4), ("walk", 8), ("pose", 2)):
        path = "%s/%s.png" % (folder, row)
        if not os.path.exists(path):
            continue
        first = split(path, count)[0]
        want = stand_body if row == "stand" else stand_body * 0.98 if row == "walk" else guard_body * CROUCH.get(row, 1.0)
        top, bottom = pd.rows_of(first)
        note[row] = {"tall": want * (bottom - top) / float(body(first, want))}
        note[row].update(own.get(row, {}))
    json.dump(note, open(folder + "/pack.json.tmp", "w"))
    kept = open(notes, encoding="utf-8").read() if os.path.exists(notes) else None
    fighting = bp.DOTS + look + ".png"
    try:
        json.dump(note, open(notes, "w"))
        pd.sheet(folder, fighting)
    finally:
        os.remove(folder + "/pack.json.tmp")
        os.remove(notes)
        if kept is not None:
            open(notes, "w", encoding="utf-8").write(kept)
    bp.keep(pd.load(fighting), fighting)

    def by_body(source, target, count, ruler, want):
        cuts = split(source, count)
        bp.keep(bp.row(pd.load(source), count, lambda _: want / float(body(cuts[ruler], want))), target)

    if os.path.exists(folder + "/defend/block.png"):
        lines = []
        for way in pd.DEFENDS:
            source = "%s/defend/%s.png" % (folder, way)
            ruler = split(source, 5)[0]
            scale = guard_body / float(body(ruler, guard_body))
            lines.append(bp.row(pd.load(source), 5, lambda _: scale)[:, pd.CELL_W:])
        bp.keep(np.concatenate(lines), bp.DOTS + "Defend/" + look + ".png")
    if os.path.exists(folder + "/talk.png"):
        by_body(folder + "/talk.png", bp.DOTS + "Talk/" + look + ".png", 6, 2, stand_body)
    if os.path.exists(folder + "/walk6.png"):
        by_body(folder + "/walk6.png", bp.DOTS + "Walk/" + look + ".png", 6, 0, stand_body * 0.98)
    if os.path.exists(folder + "/life/work.png"):
        lines = []
        for part in ("work", "walk"):
            source = "%s/life/%s.png" % (folder, part)
            if not os.path.exists(source):
                lines.append(np.zeros((pd.CELL_H, pd.CELL_W * 6, 4), "uint8"))
                continue
            cuts = split(source, 6)
            tall = own.get(part, {}).get("tall", stand_body * 0.98)
            lines.append(bp.row(pd.load(source), 6, lambda _: tall / float(body(cuts[0], tall))))
        bp.keep(np.concatenate(lines), bp.DOTS + "Life/" + look + ".png")


def line(look, target):
    """동작마다 한두 칸씩 놓는다 — 머리 크기가 같은지 눈으로 본다."""
    parts = []
    for path, cells in ((look, [(5, 0), (0, 0), (1, 0), (1, 2), (1, 6), (1, 11), (2, 2), (2, 7), (3, 0), (3, 4), (4, 0), (4, 2), (4, 4), (4, 6), (6, 0), (6, 2), (6, 4), (6, 6), (7, 0), (7, 1)]),
                        ("Defend/" + look, [(r, c) for r in range(2) for c in range(4)]), ("Talk/" + look, [(0, c) for c in range(6)]),
                        ("Walk/" + look, [(0, c) for c in range(0, 6, 2)]), ("Life/" + look, [(r, c) for r in range(2) for c in range(0, 6, 2)])):
        if not os.path.exists(bp.DOTS + path + ".png"):
            continue
        a = Image.open(bp.DOTS + path + ".png").convert("RGBA")
        parts += [a.crop((c * pd.CELL_W, r * pd.CELL_H, (c + 1) * pd.CELL_W, (r + 1) * pd.CELL_H)) for r, c in cells]
    wide, side = 12, 164
    out = Image.new("RGBA", (wide * side, -(-len(parts) // wide) * 150), (60, 62, 72, 255))
    for i, part in enumerate(parts):
        out.alpha_composite(part.crop((46, 26, 46 + side, 176)), (i % wide * side, i // wide * 150))
    out.convert("RGB").save(target)


if __name__ == "__main__":
    who = sys.argv[2] if len(sys.argv) > 2 else sys.argv[1]
    main(sys.argv[1], who)
    if len(sys.argv) > 3:
        line(who, sys.argv[3])
