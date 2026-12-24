"""낙양 병기점 — 가운데 두 칸이 트여 벽에 건 칼과 창걸이가 보인다."""
import numpy as np

import kit

TALL = 4.9


def build(m):
    X, Y = kit.draft(531, TALL)
    front = 0.42
    low, rise, middle = kit.fit(2.66, 4.22, -0.34, 0.64)
    back = middle * 2 - front
    base, head = 0.30, 3.15
    posts = [X(p) for p in (51, 121, 282, 410, 480)]
    m.box(X(36), X(496), 0, base, 0.02, back + 0.1, 'brick', kit.bricks(15, 40, 3.0))
    boards = lambda r, h, w: kit.planks(r, h, w, 12, 1.7)
    for a, b in (posts[:2], posts[3:]):
        c = (a + b) / 2
        hole = (c - 0.46, c + 0.46, 1.30, 2.32)
        m.wall(a, b, 0.9, head, front, hole, 'dark', boards)
        m.quad([(a, base, front - .03), (a, .92, front - .03), (b, .92, front - .03), (b, base, front - .03)], (0, 0, -1), 'brick', kit.bricks(12, 26, 3.4))
        m.box(a, b, 0.90, 1.04, front - 0.08, front, 'red', kit.beam, 'b')
        m.window(*hole, front, 2, 'red', 'red', 'paper|red', kit.grille(7, thick=2))
    # 트인 두 칸
    deep = 1.35
    a, b = posts[1], posts[3]
    m.quad([(a, base + .01, front), (a, base + .01, deep), (b, base + .01, deep), (b, base + .01, front)], (0, 1, 0), 'dark', kit.planks)
    m.quad([(a, base, deep), (a, head, deep), (b, head, deep), (b, base, deep)], (0, 0, -1), 'dark', boards)
    for sign, x in ((1, a), (-1, b)):
        m.quad([(x, base, front), (x, head, front), (x, head, deep), (x, base, deep)], (sign, 0, 0), 'dark', boards)
    c = (posts[1] + posts[2]) / 2
    m.box(posts[1] + 0.3, posts[2] - 0.3, 1.98, 2.08, deep - 0.07, deep, 'log', kit.beam, 'b')
    blades = kit.piece('swords')
    m.cut(np.where(blades < 0, 30.9, blades), c, 0.92, deep - 0.10, 'iron|gold|paper|dark', 0.0, 0.98)
    chest = lambda r, h, w: kit.beam(r, h, w, 3.0)
    for x in (posts[1] + 0.42, posts[2] - 0.44):
        m.box(x - 0.30, x + 0.30, base, 0.78, 0.55, 1.05, 'log', chest)
        m.box(x - 0.33, x + 0.33, 0.70, 0.90, 0.52, 1.08, 'gold', chest)
        m.box(x - 0.06, x + 0.06, 0.60, 0.76, 0.50, 0.55, 'iron', kit.smoothstone(), 'b')
    m.box(c - 0.62, c + 0.62, 0.62, 0.70, 0.52, 0.90, 'log', chest)
    for x in (c - 0.50, c + 0.50):
        m.box(x - 0.06, x + 0.06, base, 0.62, 0.56, 0.86, 'log', chest, 'bdt')
    c = (posts[2] + posts[3]) / 2
    blades = kit.piece('spears')
    m.cut(np.where(blades < 0, 40.9, blades), c, 0.72, 0.92, 'iron|gold|red|paper|dark', 0.0, 1.12)
    for x in (c - 0.86, c + 0.86):
        m.box(x - 0.07, x + 0.07, base, 1.12, 0.74, 0.88, 'log', kit.beam)
        m.box(x - 0.09, x + 0.09, 1.12, 1.22, 0.72, 0.90, 'gold', kit.beam)
    for y in (0.44, 0.92):
        m.box(c - 0.88, c + 0.88, y, y + 0.09, 0.76, 0.86, 'log', kit.beam)

    for x in posts:
        m.box(x - 0.21, x + 0.21, base - 0.02, 0.70, front - 0.24, front + 0.14, 'dark|gold', kit.framed)
        m.pillar(x, front, 0.70, head, 0.155, 'red', None, None)
    m.box(posts[0] - 0.2, posts[4] + 0.2, 2.72, 2.92, front - 0.14, front + 0.05, 'red', kit.beam, 'b')
    for a, b in zip(posts, posts[1:]):
        wide = min(0.62, (b - a) * 0.36)
        for sign, x in ((1, a), (-1, b)):
            m.brace(x + sign * 0.15, 2.72, front - 0.05, sign, wide, 0.36, 'gold', 0.05, 6)
    for sign, x in ((-1, posts[0]), (1, posts[4])):
        m.brace(x + sign * 0.15, 2.90, front - 0.05, sign, 0.34, 0.30, 'gold', 0.05, 4)
    m.flanks(posts[4], front, back, base, head, 'dark', boards, posts=(middle, back), post='red', beams=(0.9, 2.6))
    m.cut(kit.piece('sign_arms'), 0, 2.86, -0.46, 'door|gold', 0.09, 1.0, lean=-0.1)
    y = m.roof(5.02, X(441), -0.34, middle, middle, low, rise, 0.42, 'azure', 0.32, 0.34, wood='red', tip='gold', hip=(0.095, 0.17), horn=0.75)
    m.ridge(X(441), y, middle, 'azure', ends=None)
    m.cut(kit.coarse(kit.piece('fine_crest')), 0, y + 0.10, middle - 0.15, 'gold|dark', 0.16)
    for sign in (-1, 1):
        m.cut(kit.coarse(kit.piece('fine_end')), sign * (X(441) + 0.06), y - 0.10, middle - 0.17, 'gold|dark', 0.30, flip=sign > 0)
