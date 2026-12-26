"""생선 좌판 — 돛천을 기운 차양, 기운 널에 늘어놓은 생선, 가로대에 꿴 마른 생선, 게를 담은 통, 매단 등."""
from math import cos, pi, sin

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 2.2
THRIFTY = False


def even(m, tall):
    """가로세로를 늘이지 않고 키만 맞춘다."""
    points = np.vstack([f[0] for f in m.faces])
    finish(m, tall, np.ptp(points[:, 0]) / np.ptp(points @ [0, kit.COS, kit.SIN]))


def fish(m, x, y, z, long=0.42, back='slate', turn=0.0):
    """누운 생선 한 마리. 머리가 왼쪽이고 turn 만큼 비스듬하다."""
    def at(u, up=0.0):
        return (x + u * long * cos(turn), y + up, z + u * long * sin(turn))
    r = long * 0.13
    m.log(at(-0.5), at(-0.42), r * 0.5, 'white', kit.flat(4), 6, True, 1.9)
    m.log(at(-0.42), at(0.0), r, 'white', kit.flat(4), 6, False, 1.1)
    m.log(at(0.0), at(0.34), r * 1.1, 'iron', kit.flat(4), 6, False, 0.35)
    m.log(at(-0.40, r * 0.55), at(0.30, r * 0.45), r * 0.55, back, kit.pole, 5, False, 0.6)
    for s in (-1, 1):
        m.log(at(0.33), (at(0.5)[0], y + 0.02, at(0.5)[2] + s * r * 0.9), r * 0.42, back, kit.pole, 4, False, 0.2)
    m.block((at(-0.45)[0], y + r * 0.35, at(-0.45)[2] - r * 0.8), (r * .36, r * .36, r * .3), ramp='onyx', paint=kit.flat(0))


def hung(m, x, y, z, long=0.34, ramp='log'):
    """배를 갈라 말린 생선 한 마리. 꼬리로 매달린다."""
    m.log((x, y + 0.05, z), (x, y - 0.04, z), 0.012, 'straw', kit.flat(3), 5)
    m.log((x, y - 0.04, z), (x, y - long * 0.3, z), 0.022, ramp, kit.pole, 6, True, 2.0)
    m.log((x, y - long * 0.3, z), (x, y - long, z), 0.05, ramp, kit.folds(3), 6, True, 0.6)


def build(m):
    def box(x, y, z, w, h, d, c='wood', t=kit.beam):
        m.box(x - w / 2, x + w / 2, y, y + h, z - d / 2, z + d / 2, c, t, '')

    for s in (-1, 1):
        box(1.12 * s, 0, .10, .13, .52, .13)
        box(1.12 * s, 0, .92, .13, 2.0, .13)
        m.log((1.12 * s, 0, .12), (1.12 * s, 1.62, .06), .045, 'log', kit.pole, 8)
        box(1.12 * s, .62, .5, .09, .09, .8)
    box(0, .14, .14, 2.24, .09, .09)
    box(0, .40, .52, 2.36, .14, .90, 'dark')
    # 앞으로 기운 널 둘과 턱
    for k in range(3):
        box(0, .54 + k * .11, .22 + k * .28, 2.42, .07, .30, 'log', kit.planks)
    box(0, .54, .06, 2.46, .13, .05, 'wood')
    for k, (row, back) in enumerate(((5, 'slate'), (5, 'iron'), (4, 'rose'))):
        for j in range(row):
            fish(m, -.92 + j * 1.86 / (row - 1), .66 + k * .11, .22 + k * .28, .40 if k < 2 else .46, back, .35 - .12 * (j % 2))
    # 차양 — 돛천 조각을 이어 기웠다
    m.log((-1.28, 1.98, .92), (1.28, 1.98, .92), .05, 'log', kit.pole, 8)
    m.log((-1.28, 1.60, .02), (1.28, 1.60, .02), .04, 'log', kit.pole, 8)

    def patched(rng, h, w):
        y, x = np.mgrid[:h, :w]
        tone = 3 + kit.smooth(rng, h, w, 5) + np.where((x // 22) % 2 == 0, 10, 0)
        seam = (x % 22 == 0) | ((y == h // 2) & (x % 3 < 2))
        return np.where(seam, tone - 1.6, tone)

    def shade(u, v):
        return (2.52 * (u - .5), 1.62 + .38 * v - .07 * sin(pi * v) + .02 * cos(8 * pi * u), .0 + .92 * v)
    m.drape(shade, 24, 5, 2.52, 1.0, 'door|paper', patched)
    for j in range(12):
        x = (j - 5.5) * .208
        box(x, 1.47 - .02 * (j % 2), .01, .2, .16, .03, 'paper' if j % 2 else 'door', kit.folds(2))
    # 안쪽 가로대의 마른 생선
    m.log((-1.1, 1.50, .60), (1.1, 1.50, .60), .03, 'wood', kit.pole, 7)
    for j in range(7):
        if j != 3:
            hung(m, -.9 + j * .3, 1.47, .60, .36, 'log' if j % 2 else 'bronze')
    m.lamp(0, 1.30, .30, .15, 'red', 'gold', 'red')
    # 옆의 게 통
    m.lathe(1.52, .30, [(0, .23), (.16, .27), (.34, .29)], 'wood', kit.planks, 14)
    m.lathe(1.52, .30, [(.10, .262), (.14, .272)], 'straw', kit.knurl, 14)
    m.coin((1.52, .30, .30), (0, 1, 0), .27, 'teal', kit.flat(2), 14)
    for a, b in ((-.09, .04), (.09, -.05), (.03, .13)):
        m.ball(1.52 + a, .34, .30 + b, .075, 'red', kit.flat(3), 8, .5)
        for s in (-1, 1):
            m.log((1.52 + a + s * .06, .35, .30 + b - .03), (1.52 + a + s * .13, .39, .28 + b - .06), .02, 'red', kit.flat(4), 5)
    even(m, TALL)
