"""청하진 대장간 — 앞이 트인 헛집. 돌 화덕에 불이 들어 있고, 굴뚝이 지붕을 뚫고 오른다."""
import numpy as np

import kit

TALL = 4.8


def glow(rng, h, w):
    y, x = np.mgrid[0:h, 0:w]
    r = np.hypot((x + 0.5) / w - 0.5, ((y + 0.5) / h - 1.0) * 0.8) * 2
    return np.clip(5.2 - r * 3.6 + (kit.smooth(rng, h, w, 5) - 0.5) * 2.4, 0, 5)


def build(m):
    X, Y = kit.draft(253, TALL)
    front = 0.40
    low, rise, middle = kit.fit(2.26, 3.62, -0.30, 0.66)
    back = middle * 2 - 0.2
    head = 2.85
    left, right = X(32), X(220)
    m.box(X(20), X(233), 0, 0.14, 0.02, back + 0.1, 'wood', lambda r, h, w: kit.planks(r, h, w, 11, 2.6, h > w))
    for x in (left, right):
        m.post(x, front, 0.0, head, 0.15, True)
        m.post(x, back, 0.0, head, 0.12, False)
        sign = 1 if x < 0 else -1
        m.log((x + sign * 0.1, 1.85, front), (x + sign * 0.52, 2.36, front), 0.07, 'wood')
    m.box(left - 0.2, right + 0.2, 2.34, 2.58, front - 0.16, front + 0.1, 'wood', kit.beam, 'b')

    # 뒷벽과 옆벽
    m.quad([(left, 0.1, back), (left, head, back), (right, head, back), (right, 0.1, back)], (0, 0, -1), 'plaster', kit.plaster)
    for px in (50, 146, 202):
        m.box(X(px) - 0.09, X(px) + 0.09, 0.1, head, back - 0.08, back, 'dark', kit.beam, 'btd')
    m.box(left, right, 0.14, 0.42, back - 0.06, back, 'dark', kit.beam, 'b')
    m.box(left, right, 1.98, 2.16, back - 0.08, back, 'dark', kit.beam, 'b')
    for sign, x in ((-1, left), (1, right)):
        for turn in (1, -1):
            at = x - sign * 0.03 * (turn < 0)
            m.quad([(at, 0.1, 1.1), (at, head, 1.1), (at, head, back), (at, 0.1, back)], (sign * turn, 0, 0), 'plaster', kit.plaster)
        m.box(x - 0.08, x + 0.08, 0.1, head, 1.0, 1.14, 'dark', kit.beam, 'btd')

    # 화덕
    a, b, z0, z1 = X(56), X(124), 0.62, 1.75
    c = (a + b) / 2
    m.box(a, b, 0.14, 0.72, z0, z1, 'stone', kit.bricks(14, 26, 2.4))
    m.box(a - 0.04, b + 0.04, 0.64, 0.76, z0 - 0.05, z1, 'stone', kit.smoothstone(3.6))
    m.arch_wall(a + 0.04, b - 0.04, 0.76, 1.62, z0 + 0.08, c, 0.38, 0.86, 0.40, 'stone', kit.bricks(11, 22, 2.6), 8)
    m.arch(c, 0.38, 0.76, 0.86, 0.40, z0 + 0.08, 0.5, 'stone', 0.11, 0.03, 7)
    m.quad([(c - 0.4, 0.76, z0 + 0.5), (c - 0.4, 1.3, z0 + 0.5), (c + 0.4, 1.3, z0 + 0.5), (c + 0.4, 0.76, z0 + 0.5)], (0, 0, -1), 'fire', glow)
    m.quad([(c - 0.38, 0.77, z0), (c - 0.38, 0.79, z0 + 0.5), (c + 0.38, 0.79, z0 + 0.5), (c + 0.38, 0.77, z0)], (0, 1, 0), 'fire', glow)
    for k in range(9):
        m.ball(c - 0.3 + 0.6 * m.rng.random(), 0.82, z0 + 0.10 + 0.3 * m.rng.random(), 0.06 + 0.03 * m.rng.random(), ('fire', 'night')[k % 2], kit.flat(2.6), 6)
    for x, tall in ((c - 0.14, 0.46), (c + 0.16, 0.36)):                                        # 타오르는 불은 게임이 피운다(Blaze.cs)
        m.blaze(x, 0.80, z0 + 0.12, tall)
    for sign, x in ((-1, a + 0.04), (1, b - 0.04)):
        m.quad([(x, 0.76, z1), (x, 1.62, z1), (x, 1.62, z0 + 0.08), (x, 0.76, z0 + 0.08)], (sign, 0, 0), 'stone', kit.bricks(11, 22, 2.2))
    y0, y1, w0, w1 = 1.62, 2.7, (b - a) / 2 - 0.04, 0.27                        # 위로 좁아지는 어깨
    za, zb = z0 + 0.08, 0.95
    m.quad([(c - w0, y0, za), (c - w1, y1, zb), (c + w1, y1, zb), (c + w0, y0, za)], (0, 0.4, -1), 'stone', kit.bricks(11, 22, 2.4))
    for sign in (-1, 1):
        m.quad([(c + sign * w0, y0, za), (c + sign * w1, y1, zb), (c + sign * w1, y1, z1), (c + sign * w0, y0, z1)], (sign, 0.5, 0), 'stone', kit.bricks(11, 22, 2.1))

    # 모루와 받침 통나무
    x, z = X(163), 0.85
    m.lathe(x, z, [(0.14, .47), (0.24, .44), (0.62, .43), (0.66, .40), (0.661, .002)], 'log', lambda r, h, w: kit.planks(r, h, w, 9, 2.4) if h > 6 else kit.flat(3.4)(r, h, w), 12)
    m.box(x - 0.26, x + 0.26, 0.66, 0.76, z - 0.15, z + 0.15, 'iron', kit.smoothstone(3))
    m.box(x - 0.14, x + 0.14, 0.76, 0.96, z - 0.10, z + 0.10, 'iron', kit.smoothstone(2.4))
    m.box(x - 0.30, x + 0.34, 0.96, 1.18, z - 0.14, z + 0.14, 'iron', kit.smoothstone(3.4))
    m.log((x - 0.28, 1.09, z), (x - 0.62, 1.12, z), 0.085, 'iron', kit.flat(3.6), 7, True, 0.25)
    m.box(x - 0.05, x + 0.30, 1.18, 1.26, z - 0.20, z - 0.10, 'iron', kit.beam)                 # 망치
    m.log((x + 0.12, 1.22, z - 0.15), (x + 0.24, 1.22, z - 0.62), 0.025, 'wood', sides=5)
    for k, px in enumerate((184, 190, 196)):                                                   # 벽에 건 쇠붙이
        m.box(X(px) - 0.02, X(px) + 0.02, 1.2, 1.95 - 0.1 * k, back - 0.12, back - 0.08, 'iron', kit.beam)

    y = m.roof(X(244), X(220), -0.30, middle, middle, low, rise, 0.26, 'teal', 0.34, 0.32, radius=0.112, hip=(0.10, 0.17))
    m.ridge(X(222), y, middle, 'teal', size=0.95)
    # 굴뚝 — 용마루 앞으로 뚫고 나온다
    x, z, top = X(178), middle - 0.12, kit.up(4.62, middle - 0.5)
    m.box(x - 0.40, x + 0.40, y - 0.42, y + 0.02, z - 0.40, z + 0.40, 'stone', kit.bricks(13, 24, 3.4))
    m.box(x - 0.33, x + 0.33, y + 0.02, top - 0.26, z - 0.33, z + 0.33, 'stone', kit.bricks(13, 24, 3.0))
    m.box(x - 0.40, x + 0.40, top - 0.26, top, z - 0.40, z + 0.40, 'stone', kit.smoothstone(4.0))
    m.quad([(x - 0.26, top + .01, z - 0.26), (x - 0.26, top + .01, z + 0.26), (x + 0.26, top + .01, z + 0.26), (x + 0.26, top + .01, z - 0.26)], (0, 1, 0), 'night', kit.flat(0))
