"""낙양의 큰 문 — 금못 박은 붉은 대문, 돌사자 한 쌍, 매화 깃발. 양옆에 낮은 행랑이 붙었다."""
import math

import numpy as np

import kit

TALL = 8.0


def lion(m, x, y, z, flip):
    """앞은 옛 그림의 돌사자, 뒤로 갈기와 몸을 채운다."""
    face = kit.coarse(kit.piece('hq_lion'))
    m.cut(face, x, y, z, 'ash|white|gold', 0.14, 1.0, flip=flip, edge='ash')
    curl = lambda r, h, w: 1.6 + (kit.smooth(r, h, w, 4) > 0.5) * 1.8
    m.ball(x, y + 1.16, z + 0.36, 0.46, 'ash', curl, 10)
    m.ball(x, y + 0.62, z + 0.52, 0.42, 'ash', kit.flat(2.8), 9, 1.2)
    m.box(x - 0.42, x + 0.42, y, y + 0.34, z + 0.14, z + 0.95, 'ash', kit.smoothstone(2.6))


def banner(m, x, z):
    """매화 깃발."""
    m.box(x - 0.36, x + 0.36, 0, 0.30, z - 0.32, z + 0.32, 'brick', kit.smoothstone(3))
    m.box(x - 0.27, x + 0.27, 0.30, 0.80, z - 0.24, z + 0.24, 'brick', kit.smoothstone(2.6))
    m.lathe(x, z, [(0.80, .17), (0.90, .17), (0.98, .10), (1.10, .12), (1.18, .07)], 'gold', kit.lacquer, 8)
    m.lathe(x, z, [(1.1, .065), (4.42, .055)], 'red', kit.lacquer, 7)
    m.lathe(x, z, [(4.36, .10), (4.44, .10), (4.50, .06), (4.60, .15), (4.74, .13), (4.86, .003)], 'gold', kit.lacquer, 8)
    side = -1 if x > 0 else 1
    m.log((x, 4.24, z), (x + side * 1.15, 4.24, z), 0.035, 'gold', sides=6)
    w, h = 0.94, 1.95
    flower = kit.plum(29)

    def paint(rng, a, b):
        tone = kit.folds(2, 2.6, 0.6)(rng, a, b)
        tone[:, :2] = tone[:, -2:] = 13.2
        tone[:3] = 13.6
        for t in range(3):
            row = (a - 2 - t - abs((abs(np.arange(b)) % (b / 3)) - b / 6) * 0.9).astype(int).clip(0, a - 1)
            tone[row, range(b)] = 13.4
        kit.put(tone, flower, a // 5, a * 7 // 10, 6, b - 6, 20)
        return tone

    def cloth(u, v):
        tooth = 0.22 * abs(((u * 3) % 1) - 0.5) * 2
        return x + side * 0.64 + (u - 0.5) * w, 4.20 - h + tooth * (1 - v) + (h - tooth * (1 - v)) * v, z - 0.05 - 0.04 * math.sin(u * 5 + v * 4) * (1 - v)
    m.drape(cloth, 12, 6, w, h, 'red|gold|white', paint)


def build(m):
    X, Y = kit.draft(726, TALL)
    base, red = 0.92, kit.coat(2.7)
    front, middle, back = 0.62, 1.38, 2.3
    half = 6.10
    m.box(-half, half, 0, 0.36, 0.0, back + 0.2, 'brick', kit.bricks(17, 40, 3.2), 'bd')
    m.box(-half + 0.05, half - 0.05, 0.36, base - 0.14, 0.05, back + 0.2, 'brick', kit.bricks(12, 30, 2.6), 'bdt')
    m.box(-half, half, base - 0.14, base, 0.0, back + 0.2, 'brick', kit.bricks(14, 44, 3.8), 'bd')
    m.stairs(X(275), X(451), -0.42, 0.0, base, 5, 'brick', 'ash', kit.smoothstone(3.4))

    # 큰 문
    posts, head = [X(p) for p in (212, 264, 462, 513)], 6.1
    m.wall(posts[0], posts[3], 4.1, head, front, None, 'red', red)
    for a, b in (posts[:2], posts[2:]):
        c = (a + b) / 2
        hole = (c - 0.26, c + 0.26, 2.2, 3.62)
        m.wall(a, b, base, 4.1, front, hole, 'red', red)
        m.window(*hole, front, 1, 'red', 'red', 'night|red', kit.grille(6, thick=2))
        m.box(c - 0.28, c + 0.28, 3.70, 4.14, front - 0.08, front, 'dark|gold', kit.framed, 'b')
    m.door(X(283), X(443), base + 0.03, 3.90, front, 2, 'red|gold', kit.studs, 'red', edge=0.10)
    ring = kit.coarse(kit.piece('hq_ring'), ink=10.6)
    for sign in (-1, 1):
        m.cut(ring, sign * 0.40, 2.05, front + 0.02, 'gold|dark', 0.06, 1.0)
        m.brace(sign * (X(443) + 0.02), 3.92, front - 0.02, -sign, 0.42, 0.42, 'gold', 0.05, 5)
    m.box(posts[1], posts[2], 3.98, 4.44, front - 0.10, front, 'door|gold', lambda r, h, w: 12.2 + kit.knurl(r, h, w) * 0.5, 'b')
    m.cut(kit.coarse(kit.piece('hq_crest')), 0, 3.96, front - 0.18, 'gold|dark', 0.08, 0.72)
    for x in posts:
        m.pillar(x, front - 0.10, base, 4.86, 0.20, 'red', 'gold', 'brick', 0.2, 12)
    m.box(posts[0] - 0.45, posts[3] + 0.45, 4.80, 5.02, front - 0.24, front, 'red', kit.beam, 'b')
    spots = [posts[0], posts[1], posts[2], posts[3]] + [-1.10, 0, 1.10]
    for x in spots:
        m.bracket(x, 5.0, front - 0.10, 'red', 'gold', 1.6)
    for sign in (-1, 1):
        x = sign * posts[3]
        m.brace(x + sign * 0.2, 5.36, front - 0.10, sign, 0.70, 0.60, 'gold', 0.05, 6)
        m.quad([(x, base, back), (x, head, back), (x, head, front), (x, base, front)], (sign, 0, 0), 'red', red)

    # 행랑
    wall = 0.82
    leaf = kit.grille(7, 'maze', 0.28, kit.plum(13), 3, 2)
    for sign in (-1, 1):
        a, b = sorted((sign * (posts[3] + 0.1), sign * 5.62))
        m.wall(a, b, 3.40, 5.0, wall, None, 'red', red)
        inner, outer = sign * 3.42, sign * 5.42
        m.door(*sorted((inner, outer)), base + 0.03, 3.36, wall, 2, 'night|red|gold', leaf, 'red', edge=0.08)
        m.pillar(sign * 5.62, wall - 0.08, base, 3.72, 0.17, 'red', 'gold', 'gold', 0.2)
        m.box(a, b, 3.62, 3.80, wall - 0.12, wall, 'red', kit.beam, 'b')
        for x in (3.7, 4.65, 5.62):
            m.bracket(sign * x, 3.78, wall - 0.06, 'red', 'gold', 1.15)
        m.quad([(sign * 5.62, base, back), (sign * 5.62, 5.0, back), (sign * 5.62, 5.0, wall), (sign * 5.62, base, wall)], (sign, 0, 0), 'red', red)
        for z in (1.5, back):
            m.post(sign * 5.62, z, base, 4.4, 0.10, False, 'red')
        with m.moved(sign * 4.55):
            y = m.roof(2.08, 1.36, 0.02, 1.02, 1.42, 4.44, 0.66, 0.34, 'azure', 0.33, 0.40, wood='gold', tip='gold', hip=(0.09, 0.16), horn=0.62)
            m.box(-1.40, 1.40, y - 0.04, y + 0.20, 0.94, 1.90, 'azure', lambda r, h, w: kit.beam(r, h, w, 3.4))
        m.cut(kit.coarse(kit.piece('silk_dragon')), sign * 5.92, y - 0.08, 0.90, 'gold|dark', 0.28, 1.3, flip=sign > 0)

    y = m.roof(4.92, 3.18, -0.40, middle, middle, 6.02, 1.30, 0.50, 'azure', 0.36, 0.42, wood='gold', tip='gold', gable=0.55, hip=(0.12, 0.20), horn=0.75)
    m.ridge(3.18, y, middle, 'azure', ends=None, band='gold')
    m.cut(kit.coarse(kit.piece('hq_crest')), 0, y + 0.06, middle - 0.18, 'gold|dark', 0.20, 1.0)
    for sign in (-1, 1):
        m.cut(kit.coarse(kit.piece('hq_dragon')), sign * 3.20, y - 0.12, middle - 0.20, 'gold|dark', 0.36, 1.0, flip=sign > 0)
        x = X(491) * sign                                                                # 사자
        m.box(x - 0.64, x + 0.64, 0, 0.22, -0.52, 0.5, 'brick', kit.smoothstone(3.4))
        m.box(x - 0.54, x + 0.54, 0.22, 0.74, -0.44, 0.5, 'brick', kit.smoothstone(2.6))
        m.quad([(x - .42, .30, -.45), (x - .42, .66, -.45), (x + .42, .66, -.45), (x + .42, .30, -.45)], (0, 0, -1), 'brick|gold', lambda r, h, w: fretted(r, h, w))
        m.box(x - 0.62, x + 0.62, 0.74, 0.88, -0.50, 0.5, 'brick', kit.smoothstone(3.8))
        lion(m, x, 0.88, -0.40, sign > 0)
        banner(m, X(707) * sign, 0.45)


def fretted(rng, h, w):
    tone = kit.smoothstone(1.8)(rng, h, w)
    kit.put(tone, kit.fret(4)[:, :-1], 3, h - 3, 3, w - 3, 10)
    return tone
