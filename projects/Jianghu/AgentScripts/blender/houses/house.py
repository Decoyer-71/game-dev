"""낙양의 살림집 — 붉은 기둥과 흰 벽, 가운데 두 짝 붉은 문."""
import kit

TALL = 4.8


def build(m):
    X, Y = kit.draft(372, TALL)
    front = 0.35
    low, rise, middle = kit.fit(2.84, 4.32, -0.32, 0.62)
    back = middle * 2 - front

    m.box(-3.42, 3.42, 0, 0.30, 0.02, back + 0.2, 'brick', kit.bricks(14, 38, 2.9))
    m.box(-1.0, 1.0, 0, 0.14, -0.24, 0.02, 'brick', kit.stone)
    head = 3.2
    posts = (X(37), X(141), X(231), X(335))
    for a, b in ((posts[0], posts[1]), (posts[2], posts[3])):
        c = (a + b) / 2
        m.quad([(a, .3, front - .03), (a, .54, front - .03), (b, .54, front - .03), (b, .3, front - .03)], (0, 0, -1), 'brick', kit.bricks(12, 36, 3.2))
        hole = (c - 0.62, c + 0.62, 1.05, 2.16)
        m.wall(a, b, 0.5, head, front, hole)
        for y0, y1 in ((0.86, 1.03), (2.18, 2.36)):
            m.box(a, b, y0, y1, front - 0.07, front, 'red', kit.beam, 'b')
        m.window(*hole, front, 1, 'red', 'red', 'paper|red', kit.grille(6, 'maze', thick=2))
        for x in (hole[0] - 0.09, hole[1]):
            m.box(x, x + 0.09, 1.03, 2.18, front - 0.05, front, 'red', kit.beam, 'btd')
    m.wall(posts[1], posts[2], 2.2, head, front)
    m.box(posts[1], posts[2], 2.22, 2.38, front - 0.07, front, 'red', kit.beam, 'b')
    m.door(-0.72, 0.72, 0.32, 2.16, front, 2, 'door', lambda r, h, w: kit.planks(r, h, w, 11, 3.0), 'red', ring='gold')
    m.box(posts[0], posts[3], 2.62, 2.76, front - 0.08, front, 'red', kit.beam, 'b')
    for x in posts:
        m.pillar(x, front, 0.30, 2.80, 0.15, 'red', None, 'white')
        m.bracket(x, 2.74, front - 0.08, 'red', None, 1.0)
    for a, b in zip(posts, posts[1:]):
        for k in (1, 2):
            m.bracket(a + (b - a) * k / 3, 2.78, front - 0.04, 'red', None, 0.95)
    m.flanks(posts[3], front, back, 0.3, head, posts=(middle, back), post='red', beams=(0.86, 2.18))
    y = m.roof(3.66, 2.78, -0.32, middle, middle, low, rise, 0.34, 'azure', 0.31, 0.32, wood='red', tip='log', hip=(0.09, 0.17), horn=0.55)
    m.ridge(2.76, y, middle, 'azure', 'log')
