"""낙양 비단집 — 이층 눈썹지붕 아래 색색의 비단을 걸고, 금빛 등을 달았다."""
import kit

TALL = 5.0


def build(m):
    X, Y = kit.draft(278, TALL)
    front = 0.42
    base = 0.26
    posts = [X(p) for p in (30, 88, 190, 249)]
    low, rise, top_z = kit.fit(2.36, 2.72, -0.32, 0.55)
    high, climb, middle = kit.fit(3.42, 4.50, 0.02, 0.72)
    back = middle * 2 - front
    head = 2.72
    m.box(X(18), X(260), 0, base, 0.02, back + 0.2, 'brick', kit.bricks(13, 34, 3.6))
    m.box(X(99), X(172), 0, 0.13, -0.26, 0.02, 'brick', kit.smoothstone(4))

    # 가게 안
    deep = 1.25
    a, b = posts[0], posts[3]
    boards = lambda r, h, w: kit.planks(r, h, w, 12, 2.0)
    m.quad([(a, base + .01, front), (a, base + .01, deep), (b, base + .01, deep), (b, base + .01, front)], (0, 1, 0), 'dark', kit.planks)
    m.quad([(a, base, deep), (a, head, deep), (b, head, deep), (b, base, deep)], (0, 0, -1), 'door', boards)
    for x in posts[1:3]:
        m.box(x - 0.05, x + 0.05, base, head, front, deep, 'door', boards, 'b')
    # 왼쪽 선반
    c, ramps = (posts[0] + posts[1]) / 2, 'rose|gold|azure|paper|dark|red'
    m.box(posts[0], posts[1], base, 0.62, 0.62, deep, 'door', kit.beam)
    m.cut(kit.piece('silk_bolts'), c, 0.64, 0.66, ramps, 0.5, 1.18, edge='door')
    # 오른쪽 — 선반과 좌판
    c = (posts[2] + posts[3]) / 2
    for k, ramp in enumerate(('rose', 'gold', 'azure')):
        y = 1.18 + k * 0.42
        m.box(posts[2], posts[3], y, y + 0.05, 0.75, deep, 'log', kit.beam)
        m.log((c - 0.42, y + 0.18, 0.95), (c + 0.42, y + 0.18, 0.95), 0.125, ramp, lambda r, h, w: kit.beam(r, h, w, 3.4, False) + (r.random((h, w)) < 0.16) * 1.4)
    m.box(posts[2] - 0.24, posts[3] - 0.18, base, 0.72, 0.08, 0.62, 'door|red', kit.grille(9, 'maze', thick=2))
    m.box(posts[2] - 0.29, posts[3] - 0.13, 0.72, 0.81, 0.03, 0.66, 'red', kit.beam)
    for k, ramp in enumerate(('rose', 'azure', 'gold')):
        x = posts[2] - 0.02 + k * 0.36
        for dx, dy in ((-0.09, 0), (0.09, 0), (0, 0.15)):
            m.log((x + dx, 0.90 + dy, 0.12), (x + dx, 0.90 + dy, 0.55), 0.09, ramp, lambda r, h, w: kit.beam(r, h, w, 3.2, False), 7)
    # 가운데에 늘어뜨린 비단
    m.log((posts[1], 2.08, 0.30), (posts[2], 2.08, 0.30), 0.045, 'gold')
    wide = posts[2] - posts[1] - 0.34
    for k, ramp in enumerate(('red', 'rose', 'azure', 'teal', 'gold', 'straw')):
        x = posts[1] + 0.17 + wide * (k + 0.5) / 6

        def silk(u, v, x=x, k=k):
            low_ = 1 - v
            return x + (u - 0.5) * 0.31 + (0.10 * low_ ** 2 if k % 2 else -0.05 * low_ ** 2), 0.50 + 0.08 * (k % 3) + (1.58 - 0.08 * (k % 3)) * v, 0.27 - 0.10 * low_ - 0.05 * (u * 5 % 2 > 1) * low_
        m.drape(silk, 5, 6, 0.33, 1.6, ramp, lambda r, h, w: kit.folds(2, 3.2, 1.0)(r, h, w) + (r.random((h, w)) < 0.13) * 1.2)
    for sign, x in ((1, posts[1]), (-1, posts[2])):
        m.box(x + sign * 0.10 - 0.03, x + sign * 0.10 + 0.03, 1.60, 2.10, 0.22, 0.28, 'gold', kit.beam, 'bd')

    for x in posts:
        m.pillar(x, front, base, head, 0.13, 'red', 'gold', 'gold', 0.2)
    m.box(posts[0] - 0.2, posts[3] + 0.2, 2.26, 2.46, front - 0.12, front + 0.05, 'red', kit.beam, 'b')
    for a, b in (posts[:2], posts[2:]):
        for sign, x in ((1, a), (-1, b)):
            m.brace(x + sign * 0.12, 2.26, front - 0.04, sign, 0.38, 0.34, 'gold', 0.04, 5)
    m.flanks(posts[3], front, back, base, head, 'door', boards, posts=(middle, back), post='red', beams=(1.0, 2.26))
    y = m.roof(2.72, 2.30, -0.32, top_z, middle, low, rise, 0.20, 'azure', 0.27, 0.25, wood='gold', tip='gold', trim='azure', radius=0.08, hip=(0.08, 0.14), horn=0.32)

    m.box(-2.30, 2.30, y - 0.04, y + 0.08, top_z - 0.04, middle * 2 - top_z, 'azure', lambda r, h, w: kit.beam(r, h, w, 2.8), 'bd')

    # 위층 — 문살 벽
    wall, y0, y1 = 0.62, 2.98, high + 0.28
    m.box(-2.12, 2.12, y0 - 0.14, y0, wall - 0.12, back, 'gold', kit.beam)
    cells = (-2.02, -0.92, 0.92, 2.02)
    for a, b in zip(cells, cells[1:]):
        m.quad([(a, y0, wall), (a, y1, wall), (b, y1, wall), (b, y0, wall)], (0, 0, -1), 'night|red', kit.grille(6, 'maze', thick=2, rim=3))
        m.ball((a + b) / 2, y0 + 0.44, wall - 0.01, 0.15, 'gold', kit.knurl, 8)
    for x in cells:
        m.post(x, wall - 0.02, y0, y1, 0.09, False, 'red')
    for sign in (-1, 1):
        m.quad([(sign * 2.02, y0, back), (sign * 2.02, y1, back), (sign * 2.02, y1, wall), (sign * 2.02, y0, wall)], (sign, 0, 0), 'night|red', kit.grille(6, 'maze', thick=2, rim=3))
        m.box(sign * 2.06 - 0.08, sign * 2.06 + 0.08, y0 + 0.12, y1 - 0.12, wall - 0.12, wall + 0.06, 'gold', kit.knurl, 'b')
    m.box(-2.1, 2.1, y0, y0 + 0.10, wall - 0.08, wall, 'red', kit.beam, 'b')
    half = X(220)
    y = m.roof(2.58, half, 0.02, middle, middle, high, climb, 0.24, 'azure', 0.27, 0.30, wood='gold', tip='gold', radius=0.082, gable=0.6, hip=(0.085, 0.15), horn=0.35)
    m.ridge(half, y, middle, 'azure', ends=None, band='gold')
    for sign in (-1, 1):
        m.cut(kit.piece('silk_dragon'), sign * (half + 0.05), y - 0.06, middle - 0.15, 'gold|dark', 0.26, 1.15, flip=sign > 0)
    m.cut(kit.piece('sign_silk'), 0, 2.46, -0.44, 'azure|gold', 0.08, 0.95, lean=-0.1)
    for sign in (-1, 1):
        m.lamp(sign * 2.40, 2.12, front - 0.50, 0.20, 'paper', 'gold')
