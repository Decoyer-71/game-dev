"""낙수나루 주막 — 이끼 낀 검은 기와, 걷어 올린 발과 '酒' 자 포렴, 문 앞의 술독."""
import numpy as np

import kit

TALL = 5.0


def jar(m, x, z, r, tall):
    glaze = lambda rng, h, w: kit.lacquer(rng, h, w) - 0.6 - np.linspace(0, 1, h)[:, None] * 0.5
    m.lathe(x, z, [(0, r * .55), (tall * .35, r * .95), (tall * .6, r), (tall * .82, r * .72)], 'dark', glaze, 10)
    m.lathe(x, z, [(tall * .76, r * .92), (tall * .88, r * .70), (tall * .98, r * .62), (tall, r * .45), (tall * 1.01, .003)], 'red', kit.folds(7, 3.2, 0.9), 10)
    m.lathe(x, z, [(tall * .84, r * .80), (tall * .88, r * .78)], 'gold', kit.flat(3), 10)


def build(m):
    X, Y = kit.draft(288, TALL)
    front = 0.42
    low, rise, middle = kit.fit(2.80, 4.50, -0.30, 0.68)
    back = middle * 2 - front
    head = 3.25
    posts = [X(p) for p in (27, 106, 185, 262)]
    m.box(posts[0] - 0.1, posts[3] + 0.1, 0, 0.14, 0.02, back, 'wood', kit.beam)
    for x in posts:
        m.box(x - 0.19, x + 0.19, 0, 0.30, front - 0.22, front + 0.18, 'wood', kit.beam)
        m.post(x, front, 0.30, head, 0.14, False)
    mud = kit.coat(2.4, 0.25)
    for a, b in (posts[:2], posts[2:]):
        c = (a + b) / 2
        m.wall(a, b, 0.14, 0.86, front, None, 'paper|wood', mud)
        m.quad([(a, 0.86, front + .1), (a, head, front + .1), (b, head, front + .1), (b, 0.86, front + .1)], (0, 0, -1), 'night', kit.planks)
        m.box(a, b, 0.80, 0.94, front - 0.08, front + 0.1, 'wood', kit.beam, 'b')
        for x in np.linspace(a + 0.22, b - 0.22, 7):
            m.box(x - 0.03, x + 0.03, 0.94, 2.4, front, front + 0.06, 'wood', kit.beam, 'btd')
        m.box(a, b, 2.34, 2.46, front - 0.06, front + 0.1, 'wood', kit.beam, 'b')
        m.wall(a, b, 2.44, head, front, None, 'paper|wood', mud)

        def blind(u, v, c=c):                                                       # 반쯤 걷은 발
            return c + (u - 0.5) * 1.26, 1.36 + 0.98 * v, front - 0.10 - 0.10 * (1 - v)
        m.drape(blind, 1, 1, 1.26, 0.98, 'straw', lambda r, h, w: 3.4 - (np.arange(h) % 4 == 0)[:, None] * 1.9 + (r.random((h, w)) - 0.5) * 0.7 - ((np.arange(w) % 20) == 9)[None] * 1.4)
        m.log((c - 0.66, 1.34, front - 0.21), (c + 0.66, 1.34, front - 0.21), 0.07, 'straw')
        for x in (c - 0.42, c + 0.42):
            m.box(x - 0.015, x + 0.015, 1.10, 2.3, front - 0.24, front - 0.22, 'paper', kit.flat(3), 'btd')
            m.box(x - 0.04, x + 0.04, 0.98, 1.12, front - 0.25, front - 0.21, 'paper', kit.flat(3), 'bd')

    # 가운데 — 안이 들여다보이는 문
    a, b, deep = posts[1] + 0.1, posts[2] - 0.1, 1.9
    m.quad([(a, .15, front), (a, .15, deep), (b, .15, deep), (b, .15, front)], (0, 1, 0), 'dark', kit.planks)
    m.quad([(a, .1, deep), (a, 2.5, deep), (b, 2.5, deep), (b, .1, deep)], (0, 0, -1), 'night', kit.planks)
    for sign, x in ((1, a), (-1, b)):
        m.quad([(x, .1, front), (x, 2.5, front), (x, 2.5, deep), (x, .1, deep)], (sign, 0, 0), 'dark', lambda r, h, w: kit.planks(r, h, w, 9, 1.8))
        m.box(*sorted((x, x + sign * 0.12)), 0.14, 2.10, front - 0.03, front + 0.1, 'wood', kit.beam, 'bd')
    m.box(-0.45, 0.45, 0.15, 0.80, 1.35, 1.75, 'wood', kit.planks)
    m.box(posts[1], posts[2], 2.10, 2.30, front - 0.10, front + 0.1, 'wood', kit.beam, 'b')
    m.wall(posts[1], posts[2], 2.28, head, front, None, 'paper|wood', mud)
    glyph = kit.piece('sign_wine')[8:-8, 16:-16] % 10 * (kit.piece('sign_wine')[8:-8, 16:-16] >= 14)
    for sign in (-1, 1):                                                            # 포렴
        def flap(u, v, sign=sign):
            low = 1 - v
            return sign * 0.34 + (u - 0.5) * (0.62 - 0.02 * low), 1.32 + 0.80 * v, front - 0.10 - 0.05 * low - 0.03 * np.sin(u * 9) * low

        def dyed(rng, h, w, sign=sign):
            tone = kit.folds(3, 2.7, 0.8)(rng, h, w)
            wide = np.zeros((h, w * 2 + 4))
            kit.put(wide, np.minimum(glyph, 1.6), h // 6, h - 2, 2, w * 2 + 2, 10)
            half = wide[:, :w] if sign < 0 else wide[:, -w:]
            return np.where(half > 0, 10.8, tone)
        m.drape(flap, 5, 4, 0.62, 0.80, 'paper|door', dyed)
    m.log((a, 2.10, front - 0.10), (b, 2.10, front - 0.10), 0.03, 'wood', sides=5)

    m.box(posts[0] - 0.24, posts[3] + 0.24, 2.62, 2.82, front - 0.16, front, 'wood', kit.beam, 'b')
    m.flanks(posts[3], front, back, 0.14, head, 'paper|wood', mud, posts=(middle, back), beams=(0.8, 2.34))
    y = m.roof(X(274), X(240), -0.30, middle, middle, low, rise, 0.05, 'soot', 0.31, 0.32, patch=('bronze', 0.20), hip=(0.11, 0.17), horn=0.3)
    m.ridge(X(241), y, middle, 'soot', 'wood', ends='block')
    for px, y, size in ((80, 2.42, 0.19), (145, 2.70, 0.17), (213, 2.42, 0.19)):
        m.lamp(X(px), y, front - 0.50, size)
    for x, r, tall in ((X(53), 0.32, 0.78), (X(84), 0.25, 0.54), (X(205), 0.24, 0.56), (X(237), 0.34, 0.82)):
        jar(m, x, front - 0.36, r, tall)
