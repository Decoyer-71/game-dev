"""부두 앞 — 굵은 말뚝에 밧줄과 그물이 걸려 있다."""
import numpy as np

import kit
from houses.parts_near import DUSK, FINE, Near

TALL, SEED, FIT = 3.0 * FINE, 17, False


def grow(g):
    n = Near(g, 115, 3.0, 0)
    n.turn(40, [(200, 38), (150, 36), (60, 35), (12, 37), (6, 35), (5.9, 0.5)], 'old', lambda r, h, w: kit.planks(r, h, w, 11, 3.2) if h > 12 else kit.flat(4)(r, h, w), 0, 20)
    x, y, z = n.at(40, 5.6)
    n.m.coin((x, y, z), (0, 1, 0), 34 * n.unit, 'log', kit.rings, 20)
    for v, slope in ((44, 3), (54, -2), (64, 3), (73, -2)):
        n.coil(40, v, 39, 5, 'straw', 0, slope)
    n.ball(66, 52, 9, 'straw', -30)
    n.rod([(64, 58, -34), (58, 84, -38), (54, 108, -38)], 4, 'straw')

    def net(i, j):                                               # 말뚝에서 늘어져 배가 부른 그물
        a, b = i / 6, j / 9
        half = 6 + 22 * np.sin(np.pi * min(b * 0.62 + 0.05, 1))
        return (70 + 20 * b + (a - 0.5) * 2 * half, 54 + 132 * b - 10 * (2 * a - 1) ** 2 * b, -30 - 12 * np.sin(np.pi * a))
    for i in range(7):
        for j in range(9):
            for di in (-1, 1):
                if 0 <= i + di <= 6:
                    n.rod([net(i, j), net(i + di, j + 1)], 1.3, 'jade', kit.flat(3), 4)
    for u, v in ((90, 86), (102, 128), (108, 168)):
        n.turn(u, [(v + 9, 5), (v + 5, 7), (v - 5, 7), (v - 8, 4)], 'gold', kit.pole, -40, 10)
