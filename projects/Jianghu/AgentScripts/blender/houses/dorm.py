"""소림사 승방 — 길게 이어진 여섯 칸. 붉은 칠이 아래쪽부터 벗겨졌다."""
import kit

TALL = 4.6


def build(m):
    X, Y = kit.draft(607, TALL)
    front = 0.46
    low, rise, middle = kit.fit(2.18, 3.76, -0.30, 0.66)
    back = middle * 2 - front
    base, head = 0.30, 2.62
    posts = [X(p) for p in (40, 120, 210, 303, 393, 485, 567)]
    m.box(X(27), X(581), 0, base, 0.10, back + 0.15, 'stone', kit.bricks(15, 46, 3.2))
    worn = kit.coat(2.9, 0.34)
    for k, (a, b) in enumerate(zip(posts, posts[1:])):
        c = (a + b) / 2
        if k in (1, 4):
            m.box(a + 0.2, b - 0.2, 0, 0.16, -0.18, 0.10, 'stone', kit.stone)
            m.wall(a, b, 2.0, head, front, None, 'red', kit.coat(2.9))
            for p, q in ((a, c - 0.72), (c + 0.72, b)):
                m.wall(p, q, base, 2.02, front, None, 'red', kit.coat(2.9))
            m.door(c - 0.62, c + 0.62, base + 0.02, 1.92, front, 2, 'paper|red', kit.grille(6, 'maze', 0.40, None, 3, 2), 'red')
        else:
            hole = (c - 0.52, c + 0.52, 1.05, 1.86)
            m.wall(a, b, 0.86, head, front, hole, 'red', kit.coat(2.9))
            m.wall(a, b, base, 0.88, front, None, 'red|stone', worn)
            m.window(*hole, front, 2, 'door', 'red', 'paper|red', kit.grille(6, 'maze', thick=2))
            m.box(a, b, 0.82, 0.93, front - 0.05, front, 'door', kit.beam, 'b')
        m.box(a, b, 2.02, 2.14, front - 0.06, front, 'door', kit.beam, 'b')
    for x in posts:
        m.pillar(x, front, base, 2.24, 0.13, 'red', None, 'stone', 0.16)
        m.bracket(x, 2.14, front - 0.06, 'log', None, 0.95)
    m.flanks(posts[6], front, back, base, head, 'red|stone', worn, posts=(middle, back), post='red', beams=(2.02,))
    y = m.roof(5.92, X(527) - 0.1, -0.30, middle, middle, low, rise, 0.30, 'jade', 0.34, 0.36, wood='log', gable=0.55, hip=(0.10, 0.17), horn=0.9)
    m.ridge(X(527) - 0.1, y, middle, 'jade', ends=None)
    owl = kit.piece('owl_jade')
    for sign in (-1, 1):
        m.cut(owl, sign * (X(527) - 0.12), y - 0.02, middle - 0.14, 'jade|gold', 0.28, 0.95, flip=sign > 0)
