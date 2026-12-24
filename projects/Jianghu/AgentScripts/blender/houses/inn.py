"""객잔 — 이층 기와집. 아래층은 가운데가 트여 안이 들여다보이고, 위층에는 난간이 둘렸다."""
import os

import numpy as np

import kit

THRIFTY = False        # 본보기라 면을 덜지 않는다
TALL = 7.4            # 지도에 적힌 높이. 이 값으로 나눠 그림 높이 1 로 맞춘다

HERE = os.path.dirname(os.path.abspath(__file__))


def build(m):
    wide, front, middle = 3.25, 0.42, 2.0

    # 기단과 디딤돌
    m.box(-wide - 0.25, wide + 0.25, 0, 0.22, 0.02, 3.75, 'stone', kit.stone)
    m.box(-1.25, 1.25, 0, 0.11, -0.28, 0.02, 'stone', kit.stone)

    # 아래층 — 안
    back, floor = 2.3, 0.22
    m.quad([(-1.0, floor + .01, front), (-1.0, floor + .01, back), (1.0, floor + .01, back), (1.0, floor + .01, front)], (0, 1, 0), 'dark', lambda r, h, w: kit.planks(r, h, w, 10, 2.6))
    m.quad([(-1.0, floor, back), (-1.0, 2.6, back), (1.0, 2.6, back), (1.0, floor, back)], (0, 0, -1), 'dark', lambda r, h, w: kit.planks(r, h, w, 12, 2.0))
    for sign in (-1, 1):
        m.quad([(sign * 1.0, floor, front), (sign * 1.0, 2.6, front), (sign * 1.0, 2.6, back), (sign * 1.0, floor, back)], (-sign, 0, 0), 'dark', lambda r, h, w: kit.planks(r, h, w, 11, 1.8))
        m.box(sign * 0.93 - 0.03, sign * 0.93 + 0.03, floor, 2.05, front + 0.05, front + 0.62, 'wood', lambda r, h, w: kit.planks(r, h, w, 9, 2.7))      # 안으로 열린 문짝
    m.box(-0.62, 0.62, floor, 0.92, 1.45, 1.8, 'wood', lambda r, h, w: kit.planks(r, h, w, 14, 2.8))              # 계산대
    m.box(-0.70, 0.70, 0.92, 1.0, 1.38, 1.86, 'wood', kit.beam)
    for x, r, tone in ((-0.42, 0.12, 'red'), (-0.12, 0.09, 'gold'), (0.36, 0.13, 'stone')):
        m.lathe(x, 1.6, [(1.0, r * .6), (1.0 + r, r), (1.0 + r * 2, r * .8), (1.0 + r * 2.4, r * .45)], tone, kit.flat(3))
    m.box(-0.95, 0.95, 1.45, 1.5, back - 0.25, back, 'wood', kit.beam)
    for k in range(6):
        m.lathe(-0.78 + k * 0.31, back - 0.13, [(1.5, .07), (1.62, .1), (1.74, .05)], ('stone', 'red', 'gold')[k % 3], kit.flat(3))

    # 아래층 — 벽과 창
    top = 2.62
    for sign in (-1, 1):
        a, b = sorted((sign * 1.12, sign * 3.12))
        hole = (a + 0.42, b - 0.42, 1.0, 2.12)
        m.wall(a, b, floor, top, front, hole)
        m.window(*hole, front)
        m.box(a, b, floor, floor + 0.16, front - 0.06, front, 'wood', kit.beam, 'b')
        m.quad([(sign * 3.12, floor, 3.55), (sign * 3.12, top, 3.55), (sign * 3.12, top, front), (sign * 3.12, floor, front)], (sign, 0, 0), 'plaster', kit.plaster)
        for z in (1.45, 2.5, 3.55):
            m.post(sign * 3.12, z, floor, top)
        m.box(*sorted((sign * 3.10, sign * 3.20)), 1.30, 1.42, front, 3.55, 'wood', kit.beam)
    for x in (-3.12, -1.12, 1.12, 3.12):
        m.post(x, front, floor, top)
    m.box(-3.3, 3.3, top - 0.30, top - 0.12, front - 0.15, front + 0.05, 'wood', kit.beam)                       # 창방
    m.box(-1.0, 1.0, 2.05, 2.32, front - 0.05, front + 0.05, 'wood', kit.beam)
    for sign in (-1, 1):                                                                                                # 문머리의 낙양
        for k, (w, h) in enumerate(((0.42, 0.09), (0.28, 0.09), (0.15, 0.09))):
            a, b = sorted((sign * 1.0, sign * (1.0 - w)))
            m.box(a, b, 1.96 - k * 0.09, 2.05 - k * 0.09, front - 0.04, front + 0.03, 'dark', kit.beam, 'bt')
    for x in np.linspace(-2.8, 2.8, 9):                                                                                   # 공포
        m.box(x - 0.08, x + 0.08, top - 0.12, top + 0.02, front - 0.30, front, 'wood', kit.beam, 'b')
        m.box(x - 0.14, x + 0.14, top + 0.02, top + 0.11, front - 0.42, front, 'wood', kit.beam, 'b')
    m.box(-3.4, 3.4, top + 0.1, top + 0.24, front - 0.2, front + 0.1, 'dark', kit.beam, 'b')

    # 눈썹지붕
    m.roof(3.86, 3.02, -0.32, 0.72, middle, 2.72, 0.50, 0.30)

    # 위층
    base, high, wall = 3.20, 5.02, 1.10
    m.box(-3.12, 3.12, base - 0.12, base, 0.62, 3.35, 'wood', lambda r, h, w: kit.planks(r, h, w, 10, 3.0) if h > 20 else kit.beam(r, h, w))
    m.rail(-3.02, 3.02, base, 0.72)
    for sign in (-1, 1):
        m.rail(0.72, 3.2, base, sign * 3.02, posts=4, across=False)
        m.quad([(sign * 2.8, base, 3.2), (sign * 2.8, high, 3.2), (sign * 2.8, high, wall), (sign * 2.8, base, wall)], (sign, 0, 0), 'plaster', kit.plaster)
        for z in (2.1, 3.1):
            m.post(sign * 2.8, z, base, high, 0.11, False)
    posts = (-2.8, -0.98, 0.98, 2.8)
    for a, b in zip(posts, posts[1:]):
        hole = (a + 0.36, b - 0.36, base + 0.42, high - 0.42)
        m.wall(a, b, base, high, wall, hole)
        m.window(*hole, wall)
    for x in posts:
        m.post(x, wall, base, high, 0.11, False)
    m.box(-2.95, 2.95, high - 0.30, high - 0.13, wall - 0.13, wall + 0.05, 'wood', kit.beam)
    for x in np.linspace(-2.7, 2.7, 10):
        m.box(x - 0.07, x + 0.07, high - 0.13, high, wall - 0.26, wall, 'wood', kit.beam, 'b')
        m.box(x - 0.13, x + 0.13, high, high + 0.09, wall - 0.38, wall, 'wood', kit.beam, 'b')
    m.box(-3.0, 3.0, high + 0.08, high + 0.22, wall - 0.18, wall + 0.1, 'dark', kit.beam, 'b')

    # 큰 지붕
    y = m.roof(3.86, 2.62, 0.28, middle, middle, 5.12, 1.52, 0.42)
    m.ridge(2.66, y, middle)

    # 현판과 등
    sign = np.load(os.path.join(HERE, 'sign_inn.npy'))
    board, face = (-0.86, 0.86, 2.62, 3.24), -0.50                                                                        # 눈썹지붕 처마 앞에 건다
    m.box(*board, face, face + 0.1, 'dark', kit.beam)
    m.quad([(-0.80, 2.68, face - .012), (-0.80, 3.18, face - .012), (0.80, 3.18, face - .012), (0.80, 2.68, face - .012)], (0, 0.1, -1), 'gold', kit.picture(sign))
    for x in (-1.12, 1.12, -3.12, 3.12):
        m.lamp(x, 2.30, front - 0.48)
