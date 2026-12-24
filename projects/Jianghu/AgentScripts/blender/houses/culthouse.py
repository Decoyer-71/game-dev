"""천마신교의 숙사 — 검은 돌벽에 핏빛 기둥, 등불 켠 창."""
import kit

TALL = 5.0


def build(m):
    X, _ = kit.draft(372, 4.8)
    front = 0.35
    low, rise, middle = kit.fit(2.90, 4.52, -0.32, 0.62)
    back = middle * 2 - front
    m.box(-3.42, 3.42, 0, 0.30, 0.02, back + 0.2, 'onyx', kit.bricks(14, 38, 3.2))
    m.box(-1.0, 1.0, 0, 0.14, -0.24, 0.02, 'onyx', kit.stone)
    head, stone = 3.2, kit.bricks(15, 34, 2.7)
    posts = (X(37), X(141), X(231), X(335))
    for a, b in ((posts[0], posts[1]), (posts[2], posts[3])):
        c = (a + b) / 2
        hole = (c - 0.56, c + 0.56, 1.10, 2.10)
        m.wall(a, b, 0.3, head, front, hole, 'onyx', stone)
        m.window(*hole, front, 1, 'door', 'door', 'fire|night', kit.grille(7, 'maze', thick=2))
    m.wall(posts[1], posts[2], 2.2, head, front, None, 'onyx', stone)
    m.box(posts[1], posts[2], 2.22, 2.38, front - 0.07, front, 'door', kit.beam, 'b')
    m.door(-0.72, 0.72, 0.32, 2.16, front, 2, 'door|gold', kit.studs, 'night', ring='gold')
    m.box(posts[0], posts[3], 2.62, 2.78, front - 0.08, front, 'door', kit.beam, 'b')
    for x in posts:
        m.pillar(x, front, 0.30, 2.80, 0.15, 'door', 'gold', 'onyx')
        m.bracket(x, 2.74, front - 0.08, 'door', 'gold', 1.0)
    for x in (posts[1] + 0.05, posts[2] - 0.05):
        m.lamp(x, 2.30, front - 0.30, 0.17)
    m.flanks(posts[3], front, back, 0.3, head, 'onyx', stone, posts=(middle, back), post='door', beams=(2.18,))
    y = m.roof(3.66, 2.78, -0.32, middle, middle, low, rise, 0.44, 'soot', 0.31, 0.32, trim='door', wood='door', tip='gold', hip=(0.09, 0.17), horn=0.9)
    m.ridge(2.76, y, middle, 'door', 'gold')
