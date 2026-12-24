"""재질 그림과 잎뭉치 그림을 organic.py 가 읽는 한 꾸러미로 묶는다. 블렌더 밖의 파이썬에서 돌린다.

  python AgentScripts/blender/cook_grown.py            (projects/Jianghu 에서)   → AgentScripts/blender/grown.npz

원본은 ArtDrafts/raw/grown/<이름>.png (1536×1024, 도트 한 칸 6px). mat_ 은 화면을 채운 재질, 나머지는 3×2 로 늘어놓은 뭉치다.
"""
import glob
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "dots"))

RAW, WIDE, TALL = "ArtDrafts/raw/grown", 256, 170


def cells(a):
    """칸마다 가장 많은 색 하나. 색은 먼저 줄여 두어 흐린 가장자리가 섞이지 않는다."""
    h, w = a.shape[:2]
    few = Image.fromarray(a).quantize(28, dither=0)
    index, table = np.array(few), np.array(few.getpalette()[:28 * 3]).reshape(-1, 3)
    out = np.zeros((TALL, WIDE), int)
    ys, xs = np.linspace(0, h, TALL + 1).astype(int), np.linspace(0, w, WIDE + 1).astype(int)
    for r in range(TALL):
        for c in range(WIDE):
            y0, y1, x0, x1 = ys[r], ys[r + 1], xs[c], xs[c + 1]
            piece = index[y0 + (y1 - y0) // 4:max(y1 - (y1 - y0) // 4, y0 + 1), x0 + (x1 - x0) // 4:max(x1 - (x1 - x0) // 4, x0 + 1)]
            out[r, c] = np.bincount(piece.ravel()).argmax()
    return table[out].astype("uint8")


def sprites(a, key):
    """바탕색을 걷고, 이어진 덩어리들을 가까운 칸(3×2)끼리 모아 여섯 장으로 오린다."""
    from scipy import ndimage
    far = np.abs(a.astype(int) - key).sum(2)
    green, magenta = a[..., 1].astype(int), np.minimum(a[..., 0], a[..., 2]).astype(int)
    tint = green - np.maximum(a[..., 0], a[..., 2]).astype(int) if key[1] else magenta - green
    solid = (far > 150) & ~((far < 260) & (tint > 90))
    label, count = ndimage.label(solid, np.ones((3, 3)))
    out = []
    owner = np.full(solid.shape, -1)
    for k, box in enumerate(ndimage.find_objects(label)):
        mine = label[box] == k + 1
        if mine.sum() < 5:
            continue
        cy, cx = ndimage.center_of_mass(mine)
        cell = min(int((box[0].start + cy) / (TALL / 2)), 1) * 3 + min(int((box[1].start + cx) / (WIDE / 3)), 2)
        owner[box][mine] = cell
    for cell in range(6):
        mine = owner == cell
        if not mine.any():
            continue
        ys, xs = np.where(mine.any(1))[0], np.where(mine.any(0))[0]
        cut = np.zeros((ys[-1] - ys[0] + 1, xs[-1] - xs[0] + 1, 4), "uint8")
        part = (slice(ys[0], ys[-1] + 1), slice(xs[0], xs[-1] + 1))
        cut[..., :3], cut[..., 3] = a[part], mine[part] * 255
        cut[cut[..., 3] == 0] = 0
        out.append(cut)
    return out


def main():
    made = {}
    for path in sorted(glob.glob(RAW + "/*.png")):
        name = os.path.splitext(os.path.basename(path))[0]
        a = cells(np.array(Image.open(path).convert("RGB")))
        if name.startswith("mat_"):
            made[name] = a
            continue
        corner = a[0, 0].astype(int)
        key = np.array((0, 255, 0) if corner[1] > corner[0] else (255, 0, 255))
        cuts = sprites(a, key)
        for i, cut in enumerate(cuts):
            made["%s/%d" % (name, i)] = cut
        print(name, len(cuts), [c.shape[:2] for c in cuts])
    np.savez_compressed(os.path.join(os.path.dirname(os.path.abspath(__file__)), "grown.npz"), **made)
    print("묶음", len(made))


if __name__ == "__main__":
    main()
