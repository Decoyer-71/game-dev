"""운대암 곁의 초막 — 바랜 나무와 벗겨진 흙벽, 낮고 두툼한 이엉."""
import kit

TALL = 3.9


def build(m):
    X, Y = kit.draft(194, TALL)
    front = 0.34
    low, rise, middle = kit.fit(1.92, 3.42, -0.26, 0.78)
    back = middle * 2 - front
    head = 2.4
    left, a, b, right = X(24), X(69), X(125), X(170)
    m.box(X(14), X(180), 0, 0.20, front - 0.10, back, 'old', kit.beam)
    for x in (left, right):
        m.post(x, front, 0.2, head, 0.12, False, 'old')
    for x in (a, b):
        m.post(x, front, 0.2, head, 0.10, False, 'old')
    for p, q in ((left, a), (b, right)):
        c = (p + q) / 2
        hole = (c - 0.30, c + 0.30, 1.02, 1.66)
        m.wall(p, q, 0.2, head, front, hole, 'paper|old', kit.coat(2.2, 0.42))
        m.window(*hole, front, 1, 'old', 'old', 'night|old', kit.grille(9, thick=2))
        for y in (0.82, 1.80):
            m.box(p, q, y, y + 0.15, front - 0.07, front, 'old', kit.beam, 'b')
    m.door(X(74), X(119), 0.22, 1.60, front, 1, 'old', None, 'old')
    m.box(X(110), X(113), 0.86, 1.08, front + 0.02, front + 0.1, 'old', kit.beam, 'b')
    m.box(a, b, 1.70, 1.92, front - 0.08, front, 'old', kit.beam, 'b')
    m.wall(a, b, 1.9, head, front, None, 'old', kit.planks)
    m.flanks(right, front, back, 0.2, head, 'paper|old', kit.coat(2.0, 0.5), posts=(middle, back), post='old', beams=(0.82, 1.80))
    y = m.roof(X(186), X(158), -0.26, middle, middle, low, rise, 0.0, 'straw', cover='straw', wood='old')
    m.log((X(38), y + 0.10, middle), (X(155), y + 0.10, middle), 0.11, 'straw')
    for px in (82, 119):
        m.log((X(px) - 0.05, y + 0.10, middle), (X(px) + 0.05, y + 0.10, middle), 0.145, 'straw')
    for px in (40, 153):
        m.log((X(px) - 0.09, y + 0.12, middle), (X(px) + 0.09, y + 0.12, middle), 0.19, 'log')
