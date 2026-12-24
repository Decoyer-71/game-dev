"""청하진의 작은 기와집 — 오른쪽에 장작을 쌓은 너와 헛간이 붙었다."""
import numpy as np

import kit

TALL = 4.4


def build(m):
    X, Y = kit.draft(299, TALL)
    front = 0.40
    low, rise, middle = kit.fit(2.20, 3.86, -0.30, 0.70)
    back = middle * 2 - front
    head = 2.7
    left, mid, right = X(30), X(112), X(177)
    m.box(left, right, 0, 0.24, front - 0.08, back, 'wood', kit.beam)
    for x in (left, mid, right):
        m.box(x - 0.18, x + 0.18, 0, 0.30, front - 0.20, front + 0.16, 'wood', kit.beam)
        m.post(x, front - 0.02, 0.30, head, 0.14, False)
    hole = (X(52), X(93), 0.78, 1.74)
    m.wall(left, mid, 0.24, head, front, hole)
    m.window(*hole, front, 1, 'wood', 'wood', 'paper|dark', kit.grille(11, thick=2))
    m.box(X(47), X(97), 0.66, 0.82, front - 0.15, front, 'wood', kit.beam, 'b')
    m.wall(X(162), right, 0.24, head, front)
    m.wall(mid, X(162), 1.8, head, front)
    m.door(X(121), X(159), 0.26, 1.72, front, 1, 'wood', None, 'dark', ring='gold')
    m.box(left, right, 1.86, 2.01, front - 0.09, front, 'wood', kit.beam, 'b')
    m.box(left - 0.12, right + 0.12, 2.24, 2.42, front - 0.15, front, 'wood', kit.beam, 'b')
    wide = (X(200) - X(2)) / 2
    shift = (X(200) + X(2)) / 2
    m.quad([(left, 0.2, back), (left, head, back), (left, head, front), (left, 0.2, front)], (-1, 0, 0), 'plaster', kit.plaster)
    m.quad([(right, 0.2, front), (right, head, front), (right, head, back), (right, 0.2, back)], (1, 0, 0), 'plaster', kit.plaster)
    for z in (middle, back):
        m.post(left, z, 0.2, head, 0.09, False)
    with m.moved(shift):
        y = m.roof(wide - 0.12, wide - 0.52, -0.30, middle, middle, low, rise, 0.24, 'blue', 0.44, 0.34, radius=0.145, hip=(0.12, 0.19))
        m.ridge(wide - 0.52, y + 0.03, middle, 'blue')

    # 헛간
    a, b, deep = X(190), X(272), 2.3
    m.box(a, b, 0, 0.12, front - 0.1, deep, 'wood', kit.beam)
    m.quad([(right, 0.1, deep), (right, 1.9, deep), (b, 1.7, deep), (b, 0.1, deep)], (0, 0, -1), 'night', kit.planks)
    for x, top in ((a, 1.66), (b, 1.42)):
        m.box(x - 0.16, x + 0.16, 0, 0.28, front - 0.2, front + 0.12, 'wood', kit.beam)
        m.post(x, front - 0.02, 0.28, top, 0.10, False)
    m.post(b, deep, 0.1, 1.42, 0.09, False)
    m.log((a - 0.1, 1.68, front - 0.05), (b + 0.12, 1.42, front - 0.05), 0.08, 'wood')
    for sign, x, y0 in ((1, a + 0.1, 1.60), (-1, b - 0.1, 1.42)):
        m.brace(x, y0, front - 0.03, sign, 0.22, 0.24, 'wood', 0.05, 3)
    for row in range(5):                                                      # 장작
        count = 5 - row // 3
        for k in range(count):
            x = a + 0.28 + (b - a - 0.5) * (k + (0.5 if row % 2 else 0.25)) / count
            if x < b - 0.18:
                m.log((x, 0.26 + row * 0.235, front + 0.12 + m.rng.random() * 0.1), (x, 0.26 + row * 0.235, deep - 0.1), 0.118, 'log', sides=6)
    boards = 8
    x0, x1 = X(178), X(297)
    for k in range(boards):                                                   # 너와 지붕 — 오른쪽 아래로 처진다
        p, q = x0 + (x1 - x0) * k / boards, x0 + (x1 - x0) * (k + 1) / boards
        def high(x, t):
            u = (x - x0) / (x1 - x0)
            return 1.86 - 0.34 * u ** 1.6 + 0.62 * t
        lift = 0.05 * (k % 2)
        near, far = -0.22, deep + 0.1
        tone = kit.shake(2.7 + m.rng.random() * 0.9)
        for t0, t1 in ((0, 0.36), (0.34, 0.70), (0.68, 1.0)):
            z0, z1, bump = near + (far - near) * t0, near + (far - near) * t1, 0.06
            m.quad([(p, high(p, t0) + lift + bump, z0), (p, high(p, t1) + lift, z1), (q, high(q, t1) + lift, z1), (q, high(q, t0) + lift + bump, z0)], (0.15, 1, -0.3), 'log', tone)
            m.quad([(p, high(p, t0) + lift - 0.03, z0), (p, high(p, t0) + lift + bump, z0), (q, high(q, t0) + lift + bump, z0), (q, high(q, t0) + lift - 0.03, z0)], (0, 0, -1), 'log', kit.flat(1.3))
    m.quad([(x1, high(x1, 0) - 0.05, near), (x1, high(x1, 0) + 0.1, near), (x1, high(x1, 1) + 0.05, far), (x1, high(x1, 1) - 0.08, far)], (1, 0, 0), 'log', kit.flat(1.6))
