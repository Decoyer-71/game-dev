"""양탄자 좌판 — 걸어 놓은 석 장, 세워 둔 말이, 바닥에 펼친 한 장."""
import numpy as np

import kit
from houses.parts_west import RUG, roll, rug

TALL = 2.3
THRIFTY = False
KINDS = (RUG, 'indigo|door|paper|gold', 'jade|red|paper|gold', 'gold|door|indigo|paper')


def build(m):
    back = 1.35
    for x in (-1.72, -.02, 1.72):
        m.log((x, 0, back), (x, 2.24, back), .065, 'log', kit.pole, 7)
        m.log((x, .02, back + .5), (x, 1.5, back), .045, 'wood', kit.pole, 5, False)
    m.log((-1.92, 2.12, back - .04), (1.92, 2.12, back - .04), .055, 'log', kit.pole, 7)
    for x, wide, low, ramp in ((-1.19, .98, .30, KINDS[1]), (-.06, 1.12, .16, KINDS[0]), (1.13, 1.02, .34, KINDS[2])):
        def hung(u, v, x=x, wide=wide, low=low):
            return x + (u - .5) * wide, low + (2.17 - low) * v, back - .13 - .03 * np.sin(u * 9 + x) * (1 - v)
        m.drape(hung, 8, 3, wide, 2.17 - low, ramp, rug(18), False)
        for k in range(13):
            px = x + (k / 12 - .5) * wide * .96
            m.log((px, low + .01, back - .14), (px, low - .08, back - .14), .014, 'paper', kit.flat(3 + k % 2), 4, False, .5)
        m.log((x - wide / 2, 2.17, back - .10), (x + wide / 2, 2.17, back - .10), .062, ramp, rug(18), 8, False)
    # 바닥에 펼친 것
    m.box(-1.05, .85, 0, .035, .02, .86, KINDS[3], rug(20), 'bd')
    for k in range(9):
        for x, s in ((-1.05, -1), (.85, 1)):
            m.log((x, .02, .08 + k * .09), (x + s * .07, .012, .08 + k * .09), .012, 'paper', kit.flat(3), 4, False)
    # 개어 쌓은 더미
    y = 0
    for k, ramp in enumerate((KINDS[2], KINDS[0], KINDS[1], KINDS[3])):
        m.box(1.10 + .03 * (k % 2), 1.86 - .02 * k, y, y + .13, .30 + .02 * k, .86, ramp, rug(12), 'bd')
        m.box(1.10 + .03 * (k % 2), 1.86 - .02 * k, y + .055, y + .075, .29 + .02 * k, .31 + .02 * k, 'night', kit.flat(1), 'bdlr')
        y += .13
    roll(m, 1.16, 1.80, y + .10, .52, .10, KINDS[2])
    # 세워 둔 말이
    for x, z, tall, lean, ramp in ((-1.72, .62, 1.12, .10, KINDS[0]), (-1.50, .72, 1.28, .04, KINDS[2]), (-1.28, .60, 1.0, -.04, KINDS[3])):
        m.log((x, .02, z), (x + lean, tall, z + .16), .105, ramp, rug(12), 9, False)
        m.coin((x + lean, tall, z + .16), (lean, tall, .16), .105, ramp, kit.rings, 9)
        m.log((x + lean * .5, tall * .5, z + .08), (x + lean * .54, tall * .54, z + .086), .112, 'straw', kit.flat(2.6), 9, False)
