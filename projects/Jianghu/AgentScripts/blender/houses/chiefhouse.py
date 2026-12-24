"""흑풍채 두령의 집 — 통나무 벽에 너와지붕, 문 위에 쇠뿔과 붉은 천."""
import math

import numpy as np

import kit

TALL = 6.4


def horn(m, x, y, z, sign, size=1.0):
    path = [(0.14, 0.0, .13), (0.42, -0.10, .15), (0.72, -0.02, .14), (0.92, 0.22, .11), (0.98, 0.50, .07), (0.90, 0.72, .02)]
    for (a, b, r), (c, d, q) in zip(path, path[1:]):
        m.log((x + sign * a * size, y + b * size, z), (x + sign * c * size, y + d * size, z), r * size, 'paper', lambda r_, h, w: kit.beam(r_, h, w, 2.6, False), 8, False, q / r)


def build(m):
    X, Y = kit.draft(414, TALL)
    front = 0.50
    low, rise, middle = kit.fit(2.92, 5.66, -0.32, 0.78)
    back = middle * 2 - front
    head = 3.55
    posts = [X(p) for p in (44, 139, 281, 370)]
    m.box(posts[0] - 0.1, posts[3] + 0.1, 0, 0.12, front - 0.15, back, 'dark', kit.beam)

    def logs(a, b, y0, y1):
        n = max(1, round((y1 - y0) / 0.30))
        for k in range(n):
            y = y0 + (y1 - y0) * (k + 0.5) / n
            m.log((a, y, front), (b, y, front), (y1 - y0) / n / 2 + 0.012, 'log' if k % 3 else 'wood', lambda r, h, w: kit.beam(r, h, w, 2.2, False), 8, False)
    for a, b in (posts[:2], posts[2:]):
        c = (a + b) / 2
        w0, w1 = c - 0.56, c + 0.56
        logs(a, b, 0.12, 1.02)
        logs(a, b, 2.30, head)
        logs(a, w0, 1.02, 2.30)
        logs(w1, b, 1.02, 2.30)
        m.window(w0, w1, 1.02, 2.30, front - 0.10, 1, 'wood', 'wood', 'night|log', kit.grille(9, thick=3))
        m.box(w0 - 0.1, w1 + 0.1, 2.20, 2.34, front - 0.24, front, 'wood', kit.beam, 'b')
    m.quad([(posts[1], 2.3, front), (posts[1], head, front), (posts[2], head, front), (posts[2], 2.3, front)], (0, 0, -1), 'dark', kit.planks)
    m.door(X(171), X(250), 0.12, 2.24, front, 2, 'wood', lambda r, h, w: kit.planks(r, h, w, 12, 2.7), 'dark', ring='iron')
    for x in (X(162), X(259)):                                                     # 문설주의 막돌
        for k in range(8):
            m.box(x - 0.16 - 0.03 * (k % 2), x + 0.16 + 0.03 * ((k + 1) % 2), 0.10 + k * 0.29, 0.37 + k * 0.29, front - 0.14, front + 0.05, 'stone', kit.smoothstone(2.4), 'b')
    for x in posts:
        m.box(x - 0.28, x + 0.28, 0, 0.40, front - 0.34, front + 0.25, 'stone', kit.smoothstone(2.8))
        m.log((x, 0.38, front - 0.05), (x, head, front - 0.05), 0.21, 'log', lambda r, h, w: kit.beam(r, h, w, 2.4, False), 10, False)
        for y in (0.50, 0.58, 0.66):                                                # 새끼줄
            m.lathe(x, front - 0.05, [(y - 0.04, 0.20), (y, 0.24), (y + 0.04, 0.20)], 'paper', kit.flat(1.6), 10)
        m.coin((x, 2.74, front - 0.32), (0, 0, -1), 0.20, 'log', kit.rings, 8)
        m.log((x, 2.74, front - 0.32), (x, 2.74, front), 0.20, 'log', sides=8, caps=False)
    m.log((posts[0] - 0.35, 2.98, front - 0.12), (posts[3] + 0.35, 2.98, front - 0.12), 0.15, 'log')
    for k in range(13):                                                             # 처마 밑으로 나온 서까래 마구리
        x = -3.7 + 7.4 * k / 12
        m.log((x, 3.16, -0.02), (x, 3.22, 0.5), 0.10, 'log', sides=7)

    # 붉은 천과 쇠뿔
    a, b = X(150), X(272)

    def swag(u, v):
        x = a + (b - a) * u
        dip = math.sin(math.pi * u)
        torn = 0.05 * math.sin(u * 40) + 0.04 * math.sin(u * 17)
        return x, 2.92 - 0.30 * dip * v - (0.34 + 0.62 * dip + torn) * (1 - v), front - 0.36 - 0.10 * dip * (1 - v) - 0.03 * math.sin(v * 12)

    def cloth(rng, h, w):
        x, y = np.linspace(-1, 1, w)[None], np.linspace(0, 1, h)[:, None]
        return np.clip(2.7 + 1.1 * np.sin((y + (1 - x * x) * 0.5) * 17) + (kit.smooth(rng, h, w, 7) - 0.5) * 1.2, 0.3, 4.3)
    m.drape(swag, 24, 6, b - a, 1.1, 'red', cloth)
    for x in posts[1:3]:
        def strip(u, v, x=x):
            return x + (u - 0.5) * 0.34, 1.02 + 0.10 * abs(math.sin(u * 11)) * (1 - v) + 1.56 * v, front - 0.30 - 0.03 * math.sin(u * 6 + v * 3)
        m.drape(strip, 6, 5, 0.34, 1.56, 'red', kit.folds(2, 2.6, 0.9))
    for x in (posts[0], posts[3]):
        for lean in (-1, 1):
            m.log((x - lean * 0.17, 1.58, front - 0.25), (x + lean * 0.17, 2.10, front - 0.25), 0.045, 'red', sides=5, caps=False)
        m.lathe(x, front - 0.05, [(1.78, 0.225), (1.88, 0.235), (1.98, 0.225)], 'red', kit.flat(2.4), 10)
    y, z = 3.06, front - 0.86
    m.ball(X(208), y, z + 0.04, 0.22, 'wood', kit.pole, 8, 0.7)
    for sign in (-1, 1):
        horn(m, X(208), y, z, sign)
        m.log((X(208) + sign * 0.20, y + 0.05, z - 0.03), (X(208) + sign * 0.36, y - 0.40, z - 0.05), 0.05, 'paper', kit.flat(3), 6, True, 0.4)
    m.log((X(208), y, z), (X(208), y, front), 0.08, 'wood', sides=6)

    for sign in (-1, 1):
        n = 9
        for k in range(n):
            y = 0.12 + (head - 0.12) * (k + 0.5) / n
            m.log((sign * posts[3], y, front), (sign * posts[3], y, back), 0.19, 'log' if k % 3 else 'wood', lambda r, h, w: kit.beam(r, h, w, 2.2, False), 8, False)
        m.log((sign * posts[3], 0.1, back), (sign * posts[3], head, back), 0.21, 'log', sides=8, caps=False)
    y = m.roof(4.05, X(318), -0.32, middle, middle, low, rise, 0.36, 'old', trim='old', wood='wood', cover='shingle', patch=('log', 0.10), gable=0.52, hip=(0.15, 0.22), horn=1.1)
    m.ridge(X(318), y, middle, 'old', ends='block', size=1.15)
