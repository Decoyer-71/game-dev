"""이미 구운 도트 인물에게 새 옷을 입힌다. 자세는 그대로 두고 옷만 갈아입히므로 동작을 새로 짜지 않는다.

  python AgentScripts/dots/redress.py page <모습> <폴더> [시트 …]       모든 시트에서 서로 다른 장을 골라 큰 그림 몇 장(page_1.png …)에 늘어놓는다. 시트(Run · Acts …)를 적으면 그것만
  python AgentScripts/dots/redress.py fold <폴더> <새 옷 폴더> <새 모습>   GPT 가 옷을 갈아입힌 그림(같은 이름)을 도트로 되돌려 시트마다 제자리에 넣는다

(projects/Jianghu 에서) 자리는 <폴더>/pages.json 이 기억한다. 새 그림의 사람이 조금 밀려 있으면 본래 몸에 맞춰 끌어온다.
fold 뒤에 give_relief.py 로 굴곡을 다시 뽑는다.
"""
import hashlib
import json
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

R = "Assets/Resources/"
SHEETS = ["Dots/%s", "Dots/Talk/%s", "Dots/Acts/%s", "Dots/Defend/%s", "Dots/Strike/%s", "Dots/Lotus/%s", "Fishing/%s", "Dots/Run/%s", "Dots/Swing/%s"]
CELL_W, CELL_H = 256, 176
BIG, PAGE_W, PAGE_H, GAP = 3, 512, 340, 16       # 도트 하나를 세 배로. 한 장이 1536×1020 이다
GREEN = (0, 255, 0)


def cells(sheet):
    for y in range(0, sheet.shape[0], CELL_H):
        for x in range(0, sheet.shape[1], CELL_W):
            if sheet[y:y + CELL_H, x:x + CELL_W, 3].any():
                yield y, x, sheet[y:y + CELL_H, x:x + CELL_W]


def page(look, folder, *only):
    os.makedirs(folder, exist_ok=True)
    seen, frames = {}, []
    for pattern in SHEETS:
        name = pattern % look
        if only and not any("/%s/" % each in pattern for each in only) or not os.path.exists(R + name + ".png"):
            continue
        for y, x, cell in cells(np.array(Image.open(R + name + ".png").convert("RGBA"))):
            key = hashlib.md5(cell.tobytes()).hexdigest()
            if key not in seen:
                ys, xs = np.where(cell[..., 3] > 0)
                seen[key] = len(frames)
                frames.append({"from": [int(ys.min()), int(xs.min())], "size": [int(np.ptp(ys)) + 1, int(np.ptp(xs)) + 1], "uses": [], "cell": cell})
            frames[seen[key]]["uses"].append([pattern, y, x])
    # 키가 비슷한 것끼리 줄을 세워야 자리가 덜 남는다
    order = sorted(range(len(frames)), key=lambda i: -frames[i]["size"][0])
    at, top, left, tall = 0, GAP, GAP, 0
    for i in order:
        h, w = frames[i]["size"]
        if left + w + GAP > PAGE_W:
            top, left, tall = top + tall + GAP, GAP, 0
        if top + h + GAP > PAGE_H:
            at, top, left, tall = at + 1, GAP, GAP, 0
        frames[i]["page"], frames[i]["at"] = at, [top, left]
        left, tall = left + w + GAP, max(tall, h)
    for n in range(at + 1):
        out = np.zeros((PAGE_H, PAGE_W, 3), "uint8") + np.array(GREEN, "uint8")
        for f in frames:
            if f["page"] != n:
                continue
            (y, x), (h, w), (t, l) = f["from"], f["size"], f["at"]
            piece = f["cell"][y:y + h, x:x + w]
            out[t:t + h, l:l + w][piece[..., 3] > 0] = piece[..., :3][piece[..., 3] > 0]
        Image.fromarray(out).resize((PAGE_W * BIG, PAGE_H * BIG), Image.Resampling.NEAREST).save("%s/page_%d.png" % (folder, n + 1))
    json.dump({"look": look, "pages": at + 1, "frames": [{k: v for k, v in f.items() if k != "cell"} for f in frames]}, open(folder + "/pages.json", "w", encoding="utf-8"))
    print(len(frames), "장 →", at + 1, "쪽")


def shrink(picture):
    """바탕을 빼고 도트 하나에 색 하나씩 고른다."""
    a = np.array(picture.convert("RGBA").resize((PAGE_W * BIG, PAGE_H * BIG), Image.Resampling.NEAREST)).astype(int)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    solid = (a[..., 3] > 127) & ~((g > 110) & (g - np.maximum(r, b) > 45))
    seen = a[..., :3][solid].astype("uint8")
    side = int(np.sqrt(len(seen)))
    palette = Image.fromarray(seen[:side * side].reshape(side, side, 3)).quantize(96, method=Image.Quantize.MEDIANCUT)
    index = np.array(Image.fromarray(np.where(solid[..., None], a[..., :3], 0).astype("uint8")).quantize(palette=palette, dither=Image.Dither.NONE))
    table = np.array(palette.getpalette()[:288]).reshape(-1, 3)
    return solid, index, table


def sample(solid, index, table, dy, dx):
    """(dy, dx) 만큼 민 격자로 도트를 뽑는다."""
    s = np.roll(solid, (-dy, -dx), (0, 1)).reshape(PAGE_H, BIG, PAGE_W, BIG).transpose(0, 2, 1, 3).reshape(PAGE_H, PAGE_W, -1)
    i = np.roll(index, (-dy, -dx), (0, 1)).reshape(PAGE_H, BIG, PAGE_W, BIG).transpose(0, 2, 1, 3).reshape(PAGE_H, PAGE_W, -1)
    out = np.zeros((PAGE_H, PAGE_W, 4), "uint8")
    full = s.mean(-1) >= 0.5
    same = (i[..., :, None] == i[..., None, :]) & s[..., None, :]
    votes = np.where(s, same.sum(-1), -1)
    pick = np.take_along_axis(i, votes.argmax(-1)[..., None], -1)[..., 0]
    out[..., :3] = table[np.minimum(pick, len(table) - 1)]
    out[..., 3] = 255
    out[~full] = 0
    return out


def fold(folder, dressed, look):
    book = json.load(open(folder + "/pages.json", encoding="utf-8"))
    sheets = {}
    for f in book["frames"]:
        for pattern, _, _ in f["uses"]:
            if pattern not in sheets:
                old = np.array(Image.open(R + pattern % book["look"] + ".png").convert("RGBA"))
                sheets[pattern] = (old, np.zeros_like(old))
    for n in range(book["pages"]):
        ours = [f for f in book["frames"] if f["page"] == n]
        body = np.array(Image.open("%s/page_%d.png" % (folder, n + 1)).convert("RGB"))[1::BIG, 1::BIG].astype(int)
        body = ~((body[..., 1] > 200) & (body[..., 0] < 60) & (body[..., 2] < 60))
        solid, index, table = shrink(Image.open("%s/page_%d.png" % (dressed, n + 1)))
        dots = sample(solid, index, table, 0, 0)
        marks, count = ndimage.label(dots[..., 3] > 0, structure=np.ones((3, 3)))
        # 떨어진 조각은 가장 가까운 사람의 것이다
        room = np.zeros((PAGE_H, PAGE_W), int)
        for k, f in enumerate(ours):
            (t, l), (h, w) = f["at"], f["size"]
            room[t:t + h, l:l + w][body[t:t + h, l:l + w]] = k + 1
        near = ndimage.distance_transform_edt(room == 0, return_distances=False, return_indices=True)
        whose = room[near[0], near[1]]
        owner = np.zeros(count + 1, int)
        for m in range(1, count + 1):
            owner[m] = np.bincount(whose[marks == m]).argmax()
        for k, f in enumerate(ours):
            (t, l), (h, w), (y, x) = f["at"], f["size"], f["from"]
            mine = owner[marks] == k + 1
            if not mine.any():
                raise SystemExit("빈 자리: %d쪽 %d번째" % (n + 1, k + 1))
            old = np.zeros_like(mine)
            old[t:t + h, l:l + w] = body[t:t + h, l:l + w]
            # 본래 몸에 가장 많이 겹치는 자리로 끌어온다. 발밑은 바닥에 맞춘다
            best, move = -1, (0, 0)
            for dy in range(-5, 6):
                for dx in range(-6, 7):
                    over = (np.roll(mine, (dy, dx), (0, 1)) & old).sum()
                    if over > best + (2 if (dy, dx) != (0, 0) else 0):
                        best, move = over, (dy, dx)
            gone = 1 - best / float(old.sum())
            if gone > 0.14 or max(map(abs, move)) > 3:
                print("  살필 것: %d쪽 %s 옮김 %s 빠진 몸 %.0f%%" % (n + 1, f["uses"][0], move, gone * 100))
            piece = np.zeros_like(dots)
            piece[mine] = dots[mine]
            piece = np.roll(piece, move, (0, 1))
            # 쪽의 자리에서 칸의 자리로
            cell = np.zeros((CELL_H, CELL_W, 4), "uint8")
            ys, xs = np.where(piece[..., 3] > 0)
            cy, cx = ys - t + y, xs - l + x
            inside = (cy >= 0) & (cy < CELL_H) & (cx >= 0) & (cx < CELL_W)
            cell[cy[inside], cx[inside]] = piece[ys[inside], xs[inside]]
            for pattern, sy, sx in f["uses"]:
                sheets[pattern][1][sy:sy + CELL_H, sx:sx + CELL_W] = cell
    for pattern, (_, new) in sheets.items():
        Image.fromarray(new).save(R + pattern % look + ".png")
    print(look, "시트", len(sheets))


if __name__ == "__main__":
    {"page": page, "fold": fold}[sys.argv[1]](*sys.argv[2:])
