"""낙수나루의 어부집 — 덧창 달린 창, 널문, 벽에 넌 그물과 통발."""
import math

import kit

TALL = 4.4


def build(m):
    X, Y = kit.draft(269, TALL)
    front = 0.42
    low, rise, middle = kit.fit(2.16, 3.98, -0.28, 0.74)
    back = middle * 2 - front
    head = 2.75
    left, right = X(26), X(243)
    mud = kit.coat(2.9, 0.30)
    m.box(left - 0.1, right + 0.1, 0, 0.20, front - 0.12, back, 'wood', kit.beam)
    for px in (26, 243):
        m.box(X(px) - 0.18, X(px) + 0.18, 0, 0.26, front - 0.2, front + 0.18, 'wood', kit.beam)
        m.post(X(px), front - 0.02, 0.26, head, 0.13, False)
    for px in (102, 145, 217):
        m.post(X(px), front, 0.2, head, 0.09, False)
    hole = (X(54), X(83), 0.86, 1.76)
    m.wall(left, X(102), 0.2, head, front, hole, 'paper|wood', mud)
    m.window(*hole, front, 1, 'wood', 'wood', 'night|wood', kit.grille(8, thick=2))
    for a, b in ((X(35), X(53)), (X(84), X(102))):                          # 바랜 덧창
        m.box(a, b, 0.84, 1.78, front - 0.12, front - 0.05, 'teal', lambda r, h, w: kit.planks(r, h, w, 6, 2.0), 'b')
        for y in (0.98, 1.56):
            m.box(a, b, y, y + 0.08, front - 0.15, front - 0.12, 'teal', kit.beam, 'b')
    m.wall(X(102), X(145), 1.8, head, front, None, 'paper|wood', mud)
    m.wall(X(145), right, 0.2, head, front, None, 'paper|wood', mud)
    for y in (0.62, 1.84):
        m.box(left, X(102), y, y + 0.13, front - 0.07, front, 'wood', kit.beam, 'b')
    m.box(X(145), right, 1.98, 2.12, front - 0.07, front, 'wood', kit.beam, 'b')
    m.door(X(110), X(139), 0.22, 1.72, front, 1, 'wood', None, 'dark')
    for y in (0.42, 1.12):
        m.box(X(110), X(139), y, y + 0.12, front + 0.05, front + 0.1, 'wood', kit.beam, 'b')

    # 그물 — 못 둘에 걸려 가운데가 처진다
    x0, x1, z = X(152), X(241), front - 0.17

    def net(u, v):
        sag = math.sin(math.pi * u)
        high, deep = 1.98 - 0.42 * sag, 0.30 + 1.10 * sag ** 0.7
        return (x0 + (x1 - x0) * u, high - deep * (1 - v), z - 0.05 * sag * (1 - v))
    cells, rows = 11, 8
    for i in range(cells + 1):
        for j in range(rows):
            m.log(net(i / cells, j / rows), net(i / cells, (j + 1) / rows), 0.014, 'paper', kit.flat(2.6), 3, False)
    for j in range(rows + 1):
        for i in range(cells):
            m.log(net(i / cells, j / rows), net((i + 1) / cells, j / rows), 0.014 if j < rows else 0.03, 'paper', kit.flat(2.4), 3, False)
    for k in range(7):
        p = net((k + 0.5) / 7, 0.86)
        m.ball(p[0], p[1], p[2] - 0.05, 0.075, 'log', kit.flat(3.6), 7)
    m.log((X(147), 2.02, z), (X(252), 2.02, z), 0.05, 'wood')
    for k in range(3):                                                    # 사려 건 밧줄
        m.hoop(X(154), 1.25 - k * 0.1, z - 0.03 * k, 0.16, 'paper', 0.05)

    # 통발
    x, z = X(226), front - 0.36
    ring = ((0.02, .33), (0.20, .31), (0.38, .25), (0.52, .18))
    for y, r in ring:
        m.lathe(x, z, [(y, r), (y + 0.05, r)], 'straw', kit.flat(3), 10)
    for k in range(10):
        a = 2 * math.pi * k / 10
        for (y0, r0), (y1, r1) in zip(ring, ring[1:]):
            m.log((x + math.sin(a) * r0, y0, z - math.cos(a) * r0), (x + math.sin(a) * r1, y1, z - math.cos(a) * r1), 0.018, 'straw', kit.flat(3.6), 3, False)
    m.lathe(x, z, [(0.02, .26), (0.42, .16), (0.44, .002)], 'night', kit.flat(1), 8)

    m.flanks(right, front, back, 0.2, head, 'paper|wood', mud, posts=(middle, back), beams=(0.62, 1.84))
    y = m.roof(X(258), X(228), -0.28, middle, middle, low, rise, 0.0, 'straw', cover='straw')
    m.log((X(29), y + 0.12, middle), (X(240), y + 0.12, middle), 0.13, 'gold')
    for px in (104, 144, 204):
        m.log((X(px) - 0.04, y + 0.12, middle), (X(px) + 0.04, y + 0.12, middle), 0.165, 'gold')
    for px in (55, 217):
        m.log((X(px), y - 0.42, middle - 0.28), (X(px), y + 0.44, middle - 0.16), 0.08, 'wood')
