# -*- coding: utf-8 -*-
"""나뭇잎 사이로 드는 볕의 얼룩을 짓는다 → Resources/Stage/Dapple.png (16m × 16m, 1m = 32칸, 사방이 이어진다)

  python AgentScripts/fields/draw_dapple.py

흰 곳이 볕, 검은 곳이 그늘이다. 큰 가지의 그늘 덩이를 놓고, 가장자리를 잎사귀 크기로 뜯고, 안에 볕 구멍을 낸다.
JianghuDot.shader 가 해의 방향을 따라 땅과 집과 사람에게 함께 비춘다.
"""
import os
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(sys.argv[0]))
SIDE = 512
dice = np.random.RandomState(11)


def smooth(cells):
    grid = dice.uniform(-1, 1, (cells, cells))
    t = np.arange(SIDE) * cells / float(SIDE)
    i, f = t.astype(int) % cells, t - np.floor(t)
    f = f * f * (3 - 2 * f)
    a = grid[i][:, i] * (1 - f) + grid[i][:, (i + 1) % cells] * f
    b = grid[(i + 1) % cells][:, i] * (1 - f) + grid[(i + 1) % cells][:, (i + 1) % cells] * f
    return a * (1 - f[:, None]) + b * f[:, None]


def leaves(count, small, large):
    """기울어진 잎사귀 꼴의 점을 뿌린 판. 0~1"""
    out = np.zeros((SIDE, SIDE), bool)
    yy, xx = np.mgrid[-large:large + 1, -large:large + 1]
    for _ in range(count):
        r, turn = dice.uniform(small, large), dice.uniform(0, np.pi)
        u, v = xx * np.cos(turn) + yy * np.sin(turn), -xx * np.sin(turn) + yy * np.cos(turn)
        shape = (u / r) ** 2 + (v / (r * 0.5)) ** 2 < 1
        cx, cy = dice.randint(SIDE, size=2)
        ys, xs = np.where(shape)
        out[(ys + cy) % SIDE, (xs + cx) % SIDE] = True
    return out


broad = smooth(4) + smooth(9) * 0.55
shade = broad + smooth(40) * 0.34 + leaves(1500, 3, 8) * 0.34 > 0.34                       # 덩이와 잎으로 뜯긴 가장자리
holes = smooth(22) + leaves(900, 3, 9) * 0.55 > 0.62                                       # 잎 사이로 새는 볕
half = broad + smooth(40) * 0.34 > 0.12                                                    # 옅은 겹그늘
light = np.where(shade & ~holes, 0, np.where(half & leaves(1300, 3, 8), 128, 255)).astype("uint8")
Image.fromarray(light).save(os.path.join(HERE, "..", "..", "Assets", "Resources", "Stage", "Dapple.png"))
print("그늘 %d%%" % ((light < 60).mean() * 100))
