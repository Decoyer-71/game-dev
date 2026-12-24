"""낙양 주루 — 삼층. 층마다 붉은 난간을 두르고 트인 가운데 칸에 술독이 놓였다."""
import numpy as np

import kit

TALL = 9.4


def build(m):
    X, Y = kit.draft(558, TALL)
    middle, base = 2.25, 0.34
    boards = lambda r, h, w: kit.planks(r, h, w, 12, 1.6)
    glass = kit.grille(7, thick=2)
    m.box(X(59), X(500), 0, base, 0.02, middle * 2 - 0.3, 'brick', kit.bricks(16, 44, 3.4))

    # 아래층
    front, head = 0.55, 3.35
    posts = [X(p) for p in (76, 209, 351, 484)]
    for a, b in (posts[:2], posts[2:]):
        c = (a + b) / 2
        hole = (c - 0.85, c + 0.85, 1.32, 2.50)
        m.wall(a, b, 1.0, head, front, hole, 'dark', boards)
        m.quad([(a, base, front - .04), (a, 1.02, front - .04), (b, 1.02, front - .04), (b, base, front - .04)], (0, 0, -1), 'brick', kit.bricks(11, 30, 3.0))
        m.box(a, b, 0.98, 1.14, front - 0.09, front, 'red', kit.beam, 'b')
        m.window(*hole, front, 3, 'red', 'red', 'paper|red', glass)
    m.wall(posts[1], posts[2], 2.5, head, front, None, 'dark', boards)
    m.door(-0.78, 0.78, base + 0.02, 2.42, front, 2, 'night|red|gold', kit.grille(7, 'maze', 0.34, kit.cloud(9, 20), 3, 2), 'red', edge=0.15, ring='gold')
    for sign in (-1, 1):
        m.box(*sorted((sign * 0.93, sign * 1.32)), base, 2.6, front - 0.02, front + 0.1, 'door', kit.planks, 'b')
    m.box(-0.95, 0.95, 0, 0.17, -0.24, 0.02, 'brick', kit.smoothstone(3.8))
    for x in posts:
        m.box(x - 0.22, x + 0.22, base, 0.78, front - 0.24, front + 0.12, 'dark|gold', kit.framed)
        m.pillar(x, front, 0.78, head, 0.165, 'red', None, None)
    m.box(posts[0] - 0.2, posts[3] + 0.2, 2.86, 3.06, front - 0.15, front + 0.05, 'red', kit.beam, 'b')
    for a, b in zip(posts, posts[1:]):
        for sign, x in ((1, a), (-1, b)):
            m.brace(x + sign * 0.16, 2.86, front - 0.05, sign, 0.60, 0.40, 'gold', 0.05, 6)
    m.flanks(posts[3], front, middle * 2 - front, base, head, 'dark', boards, posts=(middle, 3.9), post='red', beams=(0.98, 2.7))
    deep = middle + 0.42
    m.roof(5.12, 4.05, -0.42, 0.62, middle, 3.12, 0.50, 0.34, 'azure', 0.36, 0.42, wood='red', tip='gold', hip=(0.10, 0.17), horn=0.7)

    # 윗층 둘
    def storey(half, inner, floor, head, wall, rail):
        x3 = [-half, -half * 0.42, half * 0.42, half]
        m.box(-half - 0.28, half + 0.28, floor - 0.14, floor, rail - 0.08, middle * 2 - rail, 'red', kit.beam)
        for a, b in (x3[:2], x3[2:]):
            c = (a + b) / 2
            hole = (c - 0.58, c + 0.58, floor + 0.46, head - 0.42)
            m.wall(a, b, floor, head, wall, hole, 'dark', boards)
            m.window(*hole, wall, 2, 'red', 'red', 'paper|red', glass)
        a, b, back = x3[1], x3[2], wall + 0.85                                          # 트인 가운데 칸
        m.quad([(a, floor, back), (a, head, back), (b, head, back), (b, floor, back)], (0, 0, -1), 'night', kit.planks)
        m.quad([(a, floor + .01, wall), (a, floor + .01, back), (b, floor + .01, back), (b, floor + .01, wall)], (0, 1, 0), 'dark', kit.planks)
        for sign, x in ((1, a), (-1, b)):
            m.quad([(x, floor, wall), (x, head, wall), (x, head, back), (x, floor, back)], (sign, 0, 0), 'night', kit.planks)
        m.box(a + 0.2, b - 0.2, floor + 0.42, floor + 0.52, wall + 0.1, wall + 0.65, 'wood', kit.beam)
        top = floor + 0.52
        for x in (-0.55, 0.02):
            m.lathe(x, wall + 0.38, [(top, .15), (top + .22, .27), (top + .42, .27), (top + .56, .17)], 'dark', lambda r, h, w: kit.lacquer(r, h, w) + 0.3, 10)
            m.lathe(x, wall + 0.38, [(top + .54, .22), (top + .62, .17), (top + .68, .14), (top + .70, .003)], 'red', kit.flat(3), 9)
            m.quad([(x, top + .16, wall + .10), (x - .14, top + .32, wall + .10), (x, top + .48, wall + .10), (x + .14, top + .32, wall + .10)], (0, 0, -1), 'red', kit.disc)
        for k in range(3):
            m.lathe(0.72, wall + 0.36, [(top + k * .15, .21), (top + k * .15 + .13, .21), (top + k * .15 + .14, .003)], 'gold', kit.pole, 9)
        m.lathe(0.42, wall + 0.24, [(top, .05), (top + .10, .10)], 'paper', kit.flat(4), 7)
        for x in x3:
            m.pillar(x, wall - 0.02, floor, head, 0.14, 'red', None, None)
        m.box(-half - 0.15, half + 0.15, head - 0.36, head - 0.18, wall - 0.15, wall + 0.05, 'red', kit.beam, 'b')
        for a, b in zip(x3, x3[1:]):
            for sign, x in ((1, a), (-1, b)):
                m.brace(x + sign * 0.14, head - 0.36, wall - 0.05, sign, 0.52, 0.32, 'gold', 0.05, 5)
        m.rail(-half - 0.2, half + 0.2, floor, rail, 0.58, 9, True, 'red', 'red', 'gold')
        for sign in (-1, 1):
            m.rail(rail, middle * 2 - rail, floor, sign * (half + 0.2), 0.58, 5, False, 'red', 'red', 'gold')
            m.quad([(sign * half, floor, 3.7), (sign * half, head, 3.7), (sign * half, head, wall), (sign * half, floor, wall)], (sign, 0, 0), 'dark', boards)
            m.post(sign * half, middle + 0.2, floor, head, 0.10, False, 'red')
    storey(3.95, 0, 3.66, 5.86, 1.10, 0.72)
    m.roof(4.88, 3.80, 0.12, 1.06, middle, 5.62, 0.46, 0.32, 'azure', 0.36, 0.42, wood='red', tip='gold', hip=(0.10, 0.17), horn=0.7)
    storey(3.70, 0, 6.10, 8.14, 1.50, 1.16)
    y = m.roof(4.66, X(431), 0.62, middle, middle, 7.92, 1.06, 0.40, 'azure', 0.36, 0.42, wood='red', tip='gold', hip=(0.10, 0.17), horn=0.7)
    m.ridge(X(431), y, middle, 'azure', ends=None)
    m.cut(kit.piece('fine_crest'), 0, y + 0.10, middle - 0.15, 'gold|dark', 0.16, 0.95)
    for sign in (-1, 1):
        m.cut(kit.piece('rest_end'), sign * (X(431) + 0.06), y - 0.10, middle - 0.17, 'gold|dark', 0.30, flip=sign > 0)
    m.cut(kit.piece('sign_drink'), 0, 3.02, -0.56, 'door|gold', 0.10, 1.05, lean=-0.1)
    for x, y, z in ((4.62, 2.78, 0.0), (4.52, 5.28, 0.52), (4.32, 7.56, 1.0)):
        for sign in (-1, 1):
            m.lamp(sign * x, y, z, 0.25)
