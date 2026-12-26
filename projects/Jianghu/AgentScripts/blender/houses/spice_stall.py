"""향료 좌판 — 바랜 차양 아래 고깔로 쌓은 가루와 자루, 놋저울."""
import numpy as np

import kit
from houses.parts_west import RUG, rug, sack

TALL = 2.3
THRIFTY = False
kit.RAMPS['turmeric'] = [(132, 74, 14), (184, 112, 18), (222, 152, 30), (242, 186, 48), (252, 214, 88), (255, 238, 150)]
kit.RAMPS['paprika'] = [(92, 20, 12), (138, 34, 18), (184, 54, 24), (214, 80, 38), (236, 116, 66), (250, 164, 112)]
kit.RAMPS['cumin'] = [(56, 40, 20), (88, 66, 34), (122, 96, 52), (152, 124, 72), (182, 156, 98), (212, 190, 134)]


def heap(m, x, y, z, r, ramp, bowl='bronze'):
    """그릇에 고깔로 쌓은 가루."""
    m.lathe(x, z, [(y, r * .70), (y + .10, r), (y + .13, r * 1.04)], bowl, kit.lacquer, 10)
    m.lathe(x, z, [(y + .12, r * .95), (y + .12 + r * .75, r * .42), (y + .12 + r * 1.35, .012)], ramp, lambda q, h, w: 3.2 + (q.random((h, w)) - .5) * 1.6, 10)


def build(m):
    for x in (-1.36, 1.36):
        m.log((x, 0, .36), (x, 1.98, .36), .055, 'log', kit.pole, 7)
        m.log((x, 0, 1.28), (x, 2.26, 1.28), .055, 'log', kit.pole, 7)
        m.log((x, 1.98, .36), (x, 2.26, 1.28), .04, 'wood', kit.pole, 6, False)

    def shade(u, v):
        return -1.50 + 3.0 * u, 1.92 + .36 * v - .09 * np.sin(np.pi * u * 2) ** 2 + .015 * np.cos(u * 40), .16 + 1.22 * v
    m.drape(shade, 14, 5, 3.0, 1.3, 'indigo|sand', kit.stripes(12, 2, 3.2))
    for j in range(15):
        x = -1.40 + j * .2
        y = shade((x + 1.5) / 3, 0)[1]
        m.quad([(x - .09, y, .15), (x - .09, y + .01, .15), (x + .09, y + .01, .15), (x + .09, y, .15)], (0, 0, -1), 'indigo', kit.flat(2))
        m.quad([(x, y - .16, .15), (x - .095, y, .15), (x + .095, y, .15), (x, y - .16, .15)], (0, 0, -1), 'indigo' if j % 2 else 'sand', kit.folds(1, 3))
    # 두 단의 상. 앞은 낮고 뒤는 높다
    m.box(-1.24, 1.24, 0, .46, .22, .66, 'wood', lambda r, h, w: kit.planks(r, h, w, 8, 2.7, False))
    m.box(-1.24, 1.24, .46, .74, .66, 1.12, 'wood', lambda r, h, w: kit.planks(r, h, w, 8, 2.9, False))

    def cloth(u, v):
        return -.62 + 1.24 * u, .10 + .38 * v, .19 - .012 * np.sin(u * 22) * (1 - v)
    m.drape(cloth, 10, 2, 1.24, .4, RUG, rug(12), False)
    for i, ramp in enumerate(('turmeric', 'paprika', 'cumin', 'green', 'rose', 'turmeric', 'brick')):
        heap(m, -1.05 + i * .35, .46, .43, .15, ramp, 'bronze' if i % 2 else 'wood')
    for i, ramp in enumerate(('paprika', 'cumin', 'turmeric', 'log', 'paprika', 'green')):
        heap(m, -1.02 + i * .36, .74, .87, .15, ramp, 'wood' if i % 2 else 'bronze')
    m.lathe(1.06, .88, [(.74, .12), (.86, .15), (1.0, .07), (1.12, .05), (1.16, .08)], 'gold', kit.lacquer, 10)
    # 앞에 놓은 자루
    for x, z, r, ramp in ((-1.62, .30, .22, 'paprika'), (-1.52, .78, .20, 'cumin'), (1.62, .28, .23, 'turmeric'), (1.66, .80, .20, 'brick')):
        m.lathe(x, z, [(0, r * .86), (.20, r), (.40, r * .92)], 'sand', kit.folds(5, 3, 1), 10)
        m.lathe(x, z, [(.36, r * 1.04), (.44, r * 1.06), (.44, r * .88)], 'sand', kit.flat(4), 10)
        m.lathe(x, z, [(.42, r * .88), (.50, r * .5), (.55, .012)], ramp, lambda q, h, w: 3.2 + (q.random((h, w)) - .5) * 1.8, 10)
    # 매단 고추와 마늘
    for x, ramp in ((-1.12, 'red'), (-.96, 'paper'), (1.0, 'red'), (1.16, 'red')):
        for k in range(6):
            m.ball(x + .03 * (-1) ** k, 1.74 - k * .075, .42, .042, ramp, kit.flat(3 + k % 2), 6)
