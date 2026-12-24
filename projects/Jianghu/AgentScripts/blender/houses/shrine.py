"""버려진 사당 — 기와가 빠져 서까래가 드러나고, 문짝 하나가 떨어져 기대섰다."""
import math

import numpy as np

import kit

TALL = 5.6


def cracked(rng, h, w):
    """금이 가고 떨어져 나간 회벽."""
    tone = kit.plaster(rng, h, w)
    lost = kit.smooth(rng, h, w, 14) + (np.linspace(0, 1, h)[:, None] - 0.62) * 0.95 + (np.arange(w)[None] / w - 0.5) * 0.3
    bare = lost > 0.74
    tone = np.where(bare, 11.9 + kit.smooth(rng, h, w, 6) - (~np.roll(bare, 1, 0)) * 1.0, tone)
    for _ in range(3):
        y, x = 0, rng.integers(w)
        while y < h:
            if 0 <= x < w and tone[y, x] < 10:
                tone[y, x] = 1.0
            y += rng.integers(0, 2)
            x += rng.integers(-1, 2)
    return tone


def build(m):
    X, Y = kit.draft(262, TALL)
    front = 0.45
    low, rise, middle = kit.fit(2.76, 4.76, -0.30, 0.76)
    back = middle * 2 - front
    head, base = 3.3, 0.36
    posts = [X(p) for p in (40, 92, 172, 222)]
    m.box(X(29), X(235), 0, base, 0.10, back + 0.1, 'stone', kit.rubble(20, 3.0))
    for a, b in (posts[:2], posts[2:]):
        m.wall(a, b, base, head, front, None, 'plaster|stone', cracked)
    for x in posts:
        m.post(x, front - 0.02, base, head, 0.145, False)
        m.box(x - 0.20, x + 0.20, 0, base + 0.02, 0.05, 0.2, 'stone', kit.smoothstone(3.4))
    m.box(posts[0] - 0.1, posts[3] + 0.1, 2.38, 2.58, front - 0.12, front, 'wood', kit.beam, 'b')
    for x, sign in ((posts[0], 1), (posts[1], -1), (posts[1], 1), (posts[2], -1), (posts[2], 1), (posts[3], -1)):
        m.brace(x + sign * 0.14, 2.92, front - 0.08, sign, 0.30, 0.34, 'wood', 0.07, 3)
    m.wall(posts[1], posts[2], 2.55, head, front, None, 'plaster|stone', cracked)

    # 어두운 안
    a, b, deep = posts[1] + 0.14, posts[2] - 0.14, 2.3
    m.quad([(a, base + .01, front), (a, base + .01, deep), (b, base + .01, deep), (b, base + .01, front)], (0, 1, 0), 'stone', kit.rubble(14, 1.6))
    m.quad([(a, base, deep), (a, 2.6, deep), (b, 2.6, deep), (b, base, deep)], (0, 0, -1), 'night', kit.planks)
    for sign, x in ((1, a), (-1, b)):
        m.quad([(x, base, front), (x, 2.6, front), (x, 2.6, deep), (x, base, deep)], (sign, 0, 0), 'night', kit.planks)
        m.box(*sorted((x, x + sign * 0.10)), base, 2.2, front - 0.02, front + 0.12, 'wood', kit.beam, 'bd')
    m.box(-0.36, 0.36, base, base + 0.62, 1.75, 2.15, 'stone', kit.smoothstone(2.0))             # 빈 신위 자리
    m.box(-0.12, 0.12, base + 0.62, base + 1.12, 1.90, 1.98, 'dark', kit.beam)
    m.box(posts[1] - 0.05, posts[2] + 0.02, 2.14, 2.34, front - 0.20, front + 0.02, 'wood', kit.beam, 'b')

    # 떨어진 문짝
    turn, x0, y0, wide, tall = -0.21, X(134), 0.02, 0.74, 1.86
    def leaf(u, v, z):
        x, y = u * wide, v * tall
        return (x0 + x * math.cos(turn) - y * math.sin(turn), y0 + 0.16 + x * math.sin(turn) + y * math.cos(turn), front - 0.52 + 0.36 * v + z)
    paint = lambda r, h, w: kit.planks(r, h, w, 8, 2.9)
    m.quad([leaf(0, 0, 0), leaf(0, 1, 0), leaf(1, 1, 0), leaf(1, 0, 0)], (0, 0.2, -1), 'wood', paint)
    m.quad([leaf(0, 0, .09), leaf(0, 1, .09), leaf(0, 1, 0), leaf(0, 0, 0)], (-1, 0, 0), 'wood', kit.beam)
    m.quad([leaf(1, 0, 0), leaf(1, 1, 0), leaf(1, 1, .09), leaf(1, 0, .09)], (1, 0, 0), 'wood', kit.beam)
    m.quad([leaf(0, 1, 0), leaf(0, 1, .09), leaf(1, 1, .09), leaf(1, 1, 0)], (0, 1, 0), 'wood', kit.beam)
    for v in (0.12, 0.84):
        m.quad([leaf(0.02, v, -.03), leaf(0.02, v + .08, -.03), leaf(0.98, v + .08, -.03), leaf(0.98, v, -.03)], (0, 0.2, -1), 'wood', kit.beam)
        m.quad([leaf(0.02, v + .08, -.03), leaf(0.02, v + .08, 0), leaf(0.98, v + .08, 0), leaf(0.98, v + .08, -.03)], (0, 1, 0), 'wood', kit.beam)
    ring = leaf(0.72, 0.44, -0.02)
    m.hoop(*ring, 0.09, 'iron', 0.045)

    m.flanks(posts[3], front, back, base, head, 'plaster|stone', cracked, posts=(middle, back), beams=(2.38,))
    y = m.roof(2.50, X(208), -0.30, middle, middle, low, rise, 0.36, 'teal', 0.34, 0.34, radius=0.115, hip=(0.12, 0.20), horn=0.7,
               holes=((-1.62, -0.98, 0.44, 0.92), (0.82, 1.52, -0.02, 0.48), (0.10, 0.42, 0.24, 0.42)))
    m.ridge(X(208), y, middle, 'teal', size=1.05)
    for x, z, r in ((0.95, -0.02, 0.10), (1.18, 0.10, 0.07), (-1.25, -0.05, 0.09), (1.55, -0.12, 0.08)):       # 떨어진 기와
        m.log((x, 0.05, z), (x + 0.26, 0.05, z + 0.05), r * 0.7, 'teal', kit.flat(3), 6)
