# -*- coding: utf-8 -*-
"""흉상마다 얼굴이 어디 있는지 재어 Resources/Ui/faces.txt 에 적는다. 마름모 액자(Gem)가 그 자리를 가운데로 자른다.

  python AgentScripts/dots/find_faces.py [확인할 그림.png]      (projects/Jianghu 에서) 새 흉상을 넣을 때마다 다시 돌린다

살빛이 가장 많이 모인 덩어리의 한가운데를 쓰고, 목과 가슴이 섞이는 만큼 조금 위 · 앞으로 민다. 어깨나 짐에 속는 그림은 HAND 에 적는다.
"""
import glob
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

HAND = {"대장장이": (.64, .65), "산채주": (.62, .70), "사공": (.62, .67), "장꾼": (.70, .64), "자객": (.65, .53), "곰치": (.63, .67),
        "북잡이": (.58, .77), "혈인": (.70, .77), "솔밭어른": (.62, .61), "분타주": (.66, .56), "붉은북잡이": (.58, .78),
        "떠돌이상인": (.70, .60), "마적두목": (.62, .66), "마칠": (.64, .62), "웅일": (.62, .68), "팽목수": (.62, .72),
        "붉은손": (.62, .70), "갈고리두령": (.62, .69), "이야기꾼": (.62, .62),
        "독고한": (.60, .65), "석태중": (.63, .66)}
TALL = 0.46


def face_of(path):
    name = os.path.basename(path)[:-4]
    if name in HAND:
        return HAND[name]
    a = np.asarray(Image.open(path).convert("RGBA")).astype(int)
    h, w = a.shape[:2]
    r, g, b, solid = a[..., 0], a[..., 1], a[..., 2], a[..., 3] > 127
    skin = solid & (r > 95) & (r - b > 25) & (r > g) & (g > b - 6) & (r - g < 95) & (r - b < 125)
    skin[int(h * 0.6):] = False
    skin = ndimage.binary_opening(skin, iterations=max(1, w // 200))
    marks, count = ndimage.label(ndimage.binary_dilation(skin, iterations=max(1, w // 120)))
    if count == 0:
        return .6, .62
    biggest = int(np.argmax(ndimage.sum(skin, marks, range(1, count + 1)))) + 1
    ys, xs = np.where(skin & (marks == biggest))
    return xs.mean() / w + .035, 1 - ys.mean() / h + .05


lines, tiles = [], []
for path in sorted(glob.glob("Assets/Resources/Portraits/*.png")):
    x, y = face_of(path)
    lines.append("%s %.3f %.3f" % (os.path.basename(path)[:-4], x, y))
    im = Image.open(path).convert("RGBA")
    w, h = im.size
    side = TALL * h
    back = Image.new("RGBA", (w * 2, h * 2), (20, 20, 24, 255))
    back.alpha_composite(im, (w // 2, h // 2))
    left, top = w / 2 + x * w - side / 2, h / 2 + (1 - y) * h - side / 2
    tile = np.array(back.crop((int(left), int(top), int(left + side), int(top + side))).convert("RGB").resize((110, 110)))
    yy, xx = np.mgrid[:110, :110]
    tile[abs(yy - 55) + abs(xx - 55) > 55] = 70
    tiles.append(tile)
open("Assets/Resources/Ui/faces.txt", "w", encoding="utf-8", newline="\n").write("\n".join(lines) + "\n")
if len(sys.argv) > 1:
    out = Image.new("RGB", (13 * 112, (len(tiles) + 12) // 13 * 112))
    for i, tile in enumerate(tiles):
        out.paste(Image.fromarray(tile), (i % 13 * 112, i // 13 * 112))
    out.save(sys.argv[1])
print(len(lines), "명")
