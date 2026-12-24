"""북망산 무덤지기의 집 — 이가 나간 잿빛 기와, 푸른 등 하나."""
import kit

TALL = 4.2


def build(m):
    X, Y = kit.draft(214, TALL)
    front = 0.36
    low, rise, middle = kit.fit(1.62, 3.42, -0.28, 0.70)
    back = middle * 2 - front
    head = 2.2
    left, a, b, right = X(29), X(60), X(113), X(185)
    boards = lambda r, h, w: kit.planks(r, h, w, 9, 2.4)
    m.box(left - 0.12, right + 0.12, 0, 0.16, front - 0.12, back, 'old', kit.beam)
    for x in (left, right):
        m.box(x - 0.15, x + 0.15, 0, 0.20, front - 0.2, front + 0.15, 'old', kit.beam)
        m.post(x, front, 0.16, head, 0.12, False, 'old')
    for x in (a, b):
        m.post(x, front, 0.16, head, 0.10, False, 'old')
    m.wall(left, a, 0.16, head, front, None, 'plaster|old', kit.coat(2.6, 0.35))
    m.wall(left, a, 0.16, 0.56, front - 0.02, None, 'old', boards)
    m.box(left, a, 0.54, 0.68, front - 0.06, front, 'old', kit.beam, 'b')
    hole = (X(131), X(166), 0.74, 1.44)
    m.wall(b, right, 0.16, head, front, hole, 'plaster|old', kit.coat(2.6, 0.35))
    m.window(*hole, front, 1, 'old', 'old', 'night|old', kit.grille(7, thick=2))
    m.wall(b, right, 0.16, 0.56, front - 0.02, None, 'old', boards)
    m.box(b, right, 0.54, 0.70, front - 0.07, front, 'old', kit.beam, 'b')
    m.door(X(66), X(107), 0.18, 1.42, front, 1, 'old', boards, 'old', ring='iron')
    m.wall(a, b, 1.5, head, front, None, 'old', boards)
    m.box(left - 0.16, right + 0.16, 1.56, 1.76, front - 0.14, front, 'old', kit.beam, 'b')
    m.flanks(right, front, back, 0.16, head, 'old', boards, posts=(middle, back), post='old', beams=(0.54, 1.5))
    y = m.roof(X(204), X(164), -0.28, middle, middle, low, rise, 0.06, 'slate', 0.29, 0.30, trim='slate', wood='old', patch=('old', 0.10), hip=(0.10, 0.16), horn=0.35)
    m.ridge(X(164), y, middle, 'slate', size=0.95, ends='block')
    m.lamp(X(44), 1.62, front - 0.34, 0.17, 'azure', 'iron', 'iron')
