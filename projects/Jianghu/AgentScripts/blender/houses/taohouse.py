"""화산의 살림채 — 잿빛 푸른 기와에 흰 회마루, 검붉은 나무와 흰 벽."""
import kit

TALL = 5.0


def build(m):
    X, Y = kit.draft(267, TALL)
    front = 0.46
    low, rise, middle = kit.fit(2.62, 4.30, -0.28, 0.70)
    back = middle * 2 - front
    base, head = 0.34, 3.05
    posts = [X(p) for p in (26, 98, 168, 241)]
    m.box(X(14), X(253), 0, base, 0.10, back + 0.15, 'brick', kit.bricks(16, 34, 3.0))
    m.stairs(X(98), X(168), -0.24, 0.10, base, 2, 'white', 'white', kit.smoothstone(3.6))
    snow = kit.coat(4.0)
    for a, b in (posts[:2], posts[2:]):
        c = (a + b) / 2
        hole = (c - 0.42, c + 0.42, 1.20, 2.12)
        m.wall(a, b, 0.72, head, front, hole, 'white', snow)
        m.quad([(a, base, front - .04), (a, .74, front - .04), (b, .74, front - .04), (b, base, front - .04)], (0, 0, -1), 'brick', kit.bricks(10, 24, 3.2))
        m.quad([(a, .74, front - .04), (a, .74, front), (b, .74, front), (b, .74, front - .04)], (0, 1, 0), 'brick', kit.flat(4))
        m.window(*hole, front, 1, 'door', 'door', 'white|door', kit.grille(6, 'maze', thick=2))
        for y in (1.00, 2.22):
            m.box(a, b, y, y + 0.17, front - 0.08, front, 'door', kit.beam, 'b')
    m.wall(posts[1], posts[2], 2.3, head, front, None, 'white', snow)
    m.box(posts[1], posts[2], 2.22, 2.39, front - 0.08, front, 'door', kit.beam, 'b')
    m.door(X(108), X(158), base + 0.02, 2.18, front, 2, 'white|door', kit.grille(6, 'maze', 0.40, None, 4, 2), 'door')
    m.box(posts[0] - 0.1, posts[3] + 0.1, 2.76, 2.90, front - 0.10, front, 'door', kit.beam, 'b')
    for x in posts:
        m.post(x, front - 0.02, base, 2.95, 0.12, True, 'door', 'white')
        m.bracket(x, 2.62, front - 0.06, 'door', None, 0.95)
    for a, b in zip(posts, posts[1:]):
        for sign, x in ((1, a), (-1, b)):
            m.brace(x + sign * 0.12, 2.76, front - 0.04, sign, 0.26, 0.24, 'door', 0.05, 4)
    m.flanks(posts[3], front, back, base, head, 'white', snow, posts=(middle, back), post='door', beams=(1.00, 2.22))
    y = m.roof(2.62, X(210), -0.28, middle, middle, low, rise, 0.16, 'slate', 0.29, 0.31, trim='white', wood='door', hip=(0.11, 0.18), horn=0.35)
    m.ridge(X(211), y, middle, 'white', ends='block', size=1.05)
