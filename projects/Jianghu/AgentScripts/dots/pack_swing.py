# -*- coding: utf-8 -*-
"""이미 구운 동작 사이에 새로 그린 사이 장을 끼워 두 배로 촘촘한 시트를 만든다.

  python AgentScripts/dots/pack_swing.py swing <모습 …>      베기 · 찌르기 → Dots/Swing/<모습>.png (두 줄, 열두 장)
  python AgentScripts/dots/pack_swing.py acts <모습 …>       절초의 몸짓 → Dots/Acts/<모습>.png 를 네 장에서 여덟 장으로
  python AgentScripts/dots/pack_swing.py strike <모습 …>     안팎으로 베기 → Dots/Strike/<모습>.png 를 여덟 장으로
  python AgentScripts/dots/pack_swing.py page <모습>         사이 장만 모아 옷을 갈아입힐 쪽(page_1.png …)을 만든다 → ArtDrafts/raw/swing/<모습>/pages/
  python AgentScripts/dots/pack_swing.py dress <모습> <차림 모습>   GPT 가 갈아입힌 ArtDrafts/raw/swing/<차림 모습>/page_*.png 를 그 차림의 시트에 끼운다

(projects/Jianghu 에서) 사이 장의 원화는 ArtDrafts/raw/swing/<모습>/<줄>.png — 초록 바탕, 첫 사람은 크기를 재는 자, 그 뒤가 1과 2 사이 · 2와 3 사이 … · 마지막 다음.
굽기 전의 네 장짜리 시트는 ArtDrafts/raw/swing/<모습>/<Acts|Strike>.png 에 남겨 두고 언제나 거기서 다시 굽는다.
빛깔은 그 사람의 시트에 있는 색으로만 칠하고, 자리는 앞뒤 장의 몸과 가장 많이 겹치는 곳에 놓는다. 끝나면 give_relief.py <모습> 을 돌린다.
같은 폴더의 pack.json 으로 고친다: {"slash": {"scale": 1.0, "shift": [0, 0, 0, 0, 0, 0], "lift": [0, …], "skip": [2], "tone": [1]}}  skip 은 쓰지 않을 사이 장(앞 장을 그대로 쓴다), tone 은 옷 빛깔이 튀는 원래 장(겨눔의 색으로 칠한다)
"""
import json
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pack_dots import ACTS, CELL_H, CELL_W, FOOT, regrid, rows_of, split  # noqa: E402
import redress  # noqa: E402
from unscreen import unscreen  # noqa: E402

DOTS, RAW = "Assets/Resources/Dots/", "ArtDrafts/raw/swing/"
SWINGS = (("slash", 1, (0, 1, 4, 5, 6, 10)), ("thrust", 2, (0, 1, 4, 5, 7, 10)))
STRIKES = ("strike_front", "strike_back")


def cell_of(sheet, row, column):
    return sheet[row * CELL_H:(row + 1) * CELL_H, column * CELL_W:(column + 1) * CELL_W].copy()


def paint(piece, colors):
    """가장 가까운 시트의 색으로 바꾼다. 장마다 옷 빛깔이 흔들리지 않는다."""
    solid = piece[..., 3] > 0
    seen = piece[solid][:, :3].astype(int)
    far = ((seen[:, None, :] - colors[None, :, :]) ** 2 * (3, 5, 2)).sum(-1)
    piece[solid, :3] = colors[far.argmin(1)]
    return piece


def palette_of(cells):
    dots = np.concatenate([c[c[..., 3] > 0][:, :3] for c in cells])
    return np.unique(dots, axis=0).astype(int)


def settle(piece, before, after, bottom):
    """바닥 줄을 맞추고, 앞뒤 장의 몸과 가장 많이 겹치는 가로 자리를 찾는다."""
    h, w = piece.shape[:2]
    body = piece[..., 3] > 0
    want = (before[..., 3] > 0).astype(float) + (after[..., 3] > 0)
    top = bottom - h
    sy = max(0, -top)
    best, at = -1.0, 0
    for left in range(-w // 3, CELL_W - w * 2 // 3):
        a, b = max(0, left), min(CELL_W, left + w)
        score = (want[top + sy:bottom, a:b] * body[sy:, a - left:b - left]).sum()
        if score > best:
            best, at = score, left
    return at


def put(piece, left, bottom):
    cell = np.zeros((CELL_H, CELL_W, 4), "uint8")
    h, w = piece.shape[:2]
    top = bottom - h
    sy, a, b = max(0, -top), max(0, left), min(CELL_W, left + w)
    if piece[:sy, :, 3].any() or piece[:, :a - left, 3].any() or piece[:, b - left:, 3].any():
        print("  잘림", sy, a - left, left + w - b)
    cell[top + sy:bottom, a:b] = piece[sy:, a - left:b - left]
    return cell


def weave(look, name, keys, ruler, colors):
    """keys: 이미 있는 장들. 그 사이와 마지막 다음에 새 장을 넣어 두 배로 돌려준다."""
    folder = RAW + look + "/"
    notes = json.load(open(folder + "pack.json", encoding="utf-8")) if os.path.exists(folder + "pack.json") else {}
    note = notes.get(name, {})
    drawn = np.array(unscreen(folder + name + ".png"))
    cuts = split(drawn, len(keys) + 1, 0.1)
    head = rows_of(cuts[0])
    guard = rows_of(ruler)
    scale = (guard[1] - guard[0]) / float(head[1] - head[0]) * note.get("scale", 1.0)
    for i in note.get("tone", []):
        keys[i] = paint(keys[i], palette_of([ruler]))
    out = []
    for i, key in enumerate(keys):
        after = keys[i + 1] if i + 1 < len(keys) else ruler
        out.append(key)
        if i in note.get("skip", []):
            out.append(key)
            continue
        low = rows_of(cuts[i + 1])[1]
        piece = paint(regrid(cuts[i + 1][:low], scale, 48), colors)
        ys = np.where(piece[..., 3].any(1))[0]
        piece = piece[ys[0]:ys[-1] + 1]
        # 뜬 몸은 앞뒤 장의 바닥 사이에 둔다. 둘 다 디뎠으면 디딘다
        bottom = int(round((rows_of(key)[1] + rows_of(after)[1]) / 2.0)) - note.get("lift", [0] * 9)[i]
        left = settle(piece, key, after, bottom) + note.get("shift", [0] * 9)[i]
        out.append(put(piece, left, bottom))
        print(name, i + 1, "키", piece.shape[0], "앞", int(np.ptp(rows_of(key))), "뒤", int(np.ptp(rows_of(after))), "왼쪽", left)
    return out


def swing(look):
    sheet = np.array(Image.open(DOTS + look + ".png").convert("RGBA"))
    ruler = cell_of(sheet, 1, 0)
    colors = palette_of([sheet[:5 * CELL_H]])
    rows = [weave(look, name, [cell_of(sheet, row, c) for c in columns], ruler, colors) for name, row, columns in SWINGS]
    rows = [row[:10] + [row[11], row[10]] for row in rows]          # 마지막 사이 장은 '거두는 중'이라 겨눔으로 돌아온 여섯째 장보다 앞이다
    save(rows, DOTS + "Swing/" + look + ".png")


def denser(look, where, names):
    target, first = DOTS + where + "/" + look + ".png", RAW + look + "/" + where + ".png"
    if not os.path.exists(first):
        Image.open(target).save(first)
    sheet = np.array(Image.open(first).convert("RGBA"))
    fighting = np.array(Image.open(DOTS + look + ".png").convert("RGBA"))
    ruler, colors = cell_of(fighting, 0, 0), palette_of([sheet])
    rows = []
    for row, name in enumerate(names):
        keys = [cell_of(sheet, row, c) for c in range(4)]
        if os.path.exists(RAW + look + "/" + name + ".png"):
            rows.append(weave(look, name, keys, ruler, colors))
        else:
            print(name, "사이 장이 없다 — 네 장 그대로")
            rows.append([k for k in keys for _ in (0, 1)])
    save(rows, target)


LAYOUT = {"Swing": (2, 12, tuple(range(1, 10, 2)) + (10,)), "Acts": (8, 8, (1, 3, 5, 7)), "Strike": (2, 8, (1, 3, 5, 7))}          # 줄 · 장 · 새로 그린 장


def fresh(look):
    """새로 그린 장만 남긴 시트를 따로 둔다. 차림에는 원래의 장이 이미 있으므로 이것만 갈아입힌다."""
    root = RAW + look + "/fresh/"
    for where, (rows, columns, drawn) in LAYOUT.items():
        if not os.path.exists(DOTS + where + "/" + look + ".png"):
            continue
        sheet = np.array(Image.open(DOTS + where + "/" + look + ".png").convert("RGBA"))
        if sheet.shape[1] != CELL_W * columns:
            continue
        for column in set(range(columns)) - set(drawn):
            sheet[:, column * CELL_W:(column + 1) * CELL_W] = 0
        os.makedirs(root + "Dots/" + where, exist_ok=True)
        Image.fromarray(sheet).save(root + "Dots/" + where + "/" + look + ".png")
    return root


def cloth(cell):
    """푸르거나 보랏빛인 천의 칸 — 살과 머리와 바깥선은 뺀다."""
    r, g, b = (cell[..., i].astype(int) for i in range(3))
    return (cell[..., 3] > 0) & (b > g) & (b + 45 > r) & (r + g + b > 60) & (r + g + b < 620)


def cloth_of(cell):
    return cell[cloth(cell)][:, :3].astype(float).mean(0)


def dress(look, worn):
    redress.R = RAW + look + "/fresh/"
    redress.fold(RAW + look + "/pages", RAW + worn, worn)
    fighting = np.array(Image.open(DOTS + worn + ".png").convert("RGBA"))
    shy = True if os.path.exists(RAW + worn + "/even") else None          # 이 이름의 빈 파일이 있으면 천의 빛깔을 원래 장의 평균에 맞춘다
    for where, (count, columns, drawn) in LAYOUT.items():
        made = redress.R + "Dots/" + where + "/" + worn + ".png"
        if not os.path.exists(made):
            continue
        sheet = np.array(Image.open(made).convert("RGBA"))
        if where != "Swing":
            first = RAW + worn + "/" + where + ".png"
            if not os.path.exists(first):
                Image.open(DOTS + where + "/" + worn + ".png").save(first)
            own = np.array(Image.open(first).convert("RGBA"))
        for row in range(count):
            old = [c for c in range(columns) if c not in drawn]
            keys = [cell_of(fighting, SWINGS[row][1], c) for c in SWINGS[row][2]] if where == "Swing" else [cell_of(own, row, c) for c in range(4)]
            for column, key in zip(old, keys):
                sheet[row * CELL_H:(row + 1) * CELL_H, column * CELL_W:(column + 1) * CELL_W] = key
            if shy is not None:
                aim = cloth_of(np.concatenate(keys, 1))
                for column in drawn:
                    cell = sheet[row * CELL_H:(row + 1) * CELL_H, column * CELL_W:(column + 1) * CELL_W]
                    solid = cloth(cell)
                    cell[solid, :3] = np.clip(cell[solid][:, :3].astype(float) * aim / cloth_of(cell), 0, 255).astype("uint8")
        os.makedirs(DOTS + where, exist_ok=True)
        Image.fromarray(sheet).save(DOTS + where + "/" + worn + ".png")


def save(rows, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray(np.concatenate([np.concatenate(row, 1) for row in rows])).save(path)


if __name__ == "__main__":
    if sys.argv[1] == "page":
        redress.R = fresh(sys.argv[2])
        redress.page(sys.argv[2], RAW + sys.argv[2] + "/pages")
        raise SystemExit
    if sys.argv[1] == "dress":
        raise SystemExit(dress(sys.argv[2], sys.argv[3]))
    for each in sys.argv[2:]:
        print("==", each)
        swing(each) if sys.argv[1] == "swing" else denser(each, "Acts", ACTS) if sys.argv[1] == "acts" else denser(each, "Strike", STRIKES)
