"""청하진의 파란 기와집 — 굵은 기와, 왼쪽에 넓은 창, 오른쪽에 두 짝 문."""
import kit

TALL = 4.8


def build(m):
    X, Y = kit.draft(263, TALL)
    front = 0.40
    low, rise, middle = kit.fit(2.42, 4.10, -0.30, 0.66)
    back = middle * 2 - front
    head = 2.95
    left, mid, right = X(31), X(136), X(232)

    m.box(left, right, 0, 0.26, front - 0.10, back, 'wood', kit.beam)
    for x in (left, mid, right):
        m.box(x - 0.21, x + 0.21, 0, 0.34, front - 0.22, front + 0.2, 'wood', kit.beam)
        m.post(x, front - 0.02, 0.34, head, 0.16, False)
    hole = (X(56), X(112), 0.86, 1.90)
    m.wall(left, mid, 0.26, head, front, hole)
    m.window(*hole, front, 1, 'wood', 'wood', 'paper|dark', kit.grille(11, 'cross', thick=2))
    m.box(X(52), X(120), 0.76, 0.90, front - 0.16, front, 'wood', kit.beam, 'b')
    m.wall(X(211), right, 0.26, 2.0, front)
    m.door(X(145), X(207), 0.28, 1.94, front, 2, 'wood', None, 'dark', ring='paper')
    m.wall(mid, right, 2.0, head, front)
    m.box(left, right, 2.03, 2.19, front - 0.09, front, 'wood', kit.beam, 'b')
    m.box(left - 0.15, right + 0.15, 2.44, 2.62, front - 0.16, front, 'wood', kit.beam, 'b')
    for x in (left, mid, right):
        for sign in (-1, 1):
            if left - 0.1 < x + sign * 0.3 < right + 0.1:
                m.brace(x + sign * 0.15, 2.46, front - 0.05, sign, 0.24, 0.22, 'wood', 0.06, 3)
    m.flanks(right, front, back, 0.2, head, posts=(middle, back), beams=(0.2, 2.03))
    y = m.roof(X(256), X(222), -0.30, middle, middle, low, rise, 0.24, 'blue', 0.46, 0.34, radius=0.15, hip=(0.13, 0.20))
    m.ridge(X(222), y + 0.04, middle, 'blue', size=1.05)
