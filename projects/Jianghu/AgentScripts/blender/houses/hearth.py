"""여럿이 둘러 쬐는 돌화덕. 통나무 토막이 걸상이다."""
import numpy as np

import kit

TALL = 1.0
THRIFTY = False


def build(m):
    n = 13
    for i in range(n):
        a = 2 * np.pi * i / n
        w = .30 + .06 * (i * 7 % 3)
        m.block((np.sin(a) * .74, .13 + .02 * (i % 2), 1.05 - np.cos(a) * .62), (w, .28 + .05 * (i * 5 % 3), .26), turn=-np.degrees(a), lean=(i * 11 % 9) - 4, ramp='onyx' if i % 3 else 'tomb', paint=kit.smoothstone(3.0))
    m.coin((0, .03, 1.05), (0, 1, 0), .66, 'night', kit.flat(1), 14)
    m.coin((0, .08, 1.05), (0, 1, 0), .40, 'fire', lambda r, h, w: 1 + r.random((h, w)) * 2.4, 12)
    for i in range(7):
        a = i * 2 * np.pi / 7 + .3
        m.log((np.sin(a) * .52, .10, 1.05 - np.cos(a) * .46), (np.sin(a + .3) * .07, .50, 1.05 - np.cos(a + .3) * .07), .065, 'wood' if i % 2 else 'dark', kit.pole, 6)
    m.blaze(0, .14, .98, .95)
    m.blaze(-.20, .10, .92, .55)
    m.blaze(.21, .10, .94, .50)
    for x, z, r, tall in ((-1.42, .70, .22, .40), (1.45, .78, .24, .38), (-1.12, 1.92, .22, .42)):        # 걸상 토막
        m.lathe(x, z, [(0, r * 1.04), (tall, r)], 'wood', kit.pole, 10)
        m.coin((x, tall, z), (0, 1, 0), r, 'log', kit.rings, 10)
