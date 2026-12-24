"""청하진의 초가 — 황금빛 두 겹 이엉, 통나무 용마름을 새끼로 엇걸어 묶었다."""
import kit

TALL = 4.4


def ropes(m, x, y, z, r, ramp='paper'):
    for lean in (-1, 1):
        m.log((x - lean * 0.13, y - 0.16, z - r - 0.04), (x + lean * 0.13, y + 0.26, z - r - 0.04), 0.032, ramp, sides=5, caps=False)


def build(m):
    X, Y = kit.draft(231, TALL)
    front = 0.40
    low, rise, middle = kit.fit(1.98, 3.86, -0.28, 0.80)
    back = middle * 2 - front
    head = 2.6
    left, mid, right = X(29), X(125), X(204)
    m.box(left, right, 0, 0.24, front - 0.08, back, 'wood', kit.beam)
    for x in (left, mid, right):
        m.box(x - 0.18, x + 0.18, 0, 0.30, front - 0.20, front + 0.16, 'wood', kit.beam)
        m.post(x, front - 0.02, 0.30, head, 0.14, False)
    m.post(X(177), front, 0.24, head, 0.09, False)
    hole = (X(55), X(101), 0.66, 1.62)
    m.wall(left, mid, 0.24, head, front, hole)
    m.window(*hole, front, 1, 'wood', 'wood', 'paper|dark', kit.grille(11, 'cross', thick=2))
    m.box(X(50), X(106), 0.55, 0.70, front - 0.15, front, 'wood', kit.beam, 'b')
    m.wall(X(177), right, 0.24, head, front)
    m.wall(mid, X(177), 1.72, head, front)
    m.door(X(133), X(172), 0.25, 1.62, front, 1, 'wood', None, 'dark', ring='gold')
    m.box(left - 0.1, right + 0.1, 1.95, 2.12, front - 0.14, front, 'wood', kit.beam, 'b')
    m.flanks(right, front, back, 0.2, head, posts=(middle, back), beams=(0.2, 1.1))
    y = m.roof(X(222), X(196), -0.28, middle, middle, low, rise, 0.0, 'straw', cover='straw')
    for dy, r in ((0.05, 0.10), (0.26, 0.12)):
        m.log((X(33), y + dy, middle), (X(198), y + dy, middle), r, 'gold')
    for px in (55, 117, 175):
        ropes(m, X(px), y + 0.14, middle, 0.12)
