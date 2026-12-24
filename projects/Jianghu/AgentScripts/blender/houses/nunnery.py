"""운대암 — 칠하지 않은 나무와 먹빛 기와. 오른쪽 처마 끝에 풍경이 걸렸다."""
import kit

TALL = 5.6


def build(m):
    X, Y = kit.draft(412, TALL)
    front = 0.62
    low, rise, middle = kit.fit(2.92, 5.02, -0.28, 0.72)
    back = middle * 2 - front
    base, head = 0.46, 3.45
    posts = [X(p) for p in (64, 150, 258, 341)]
    m.box(X(47), X(359), 0, base, 0.12, back + 0.3, 'stone', kit.bricks(22, 44, 3.0))
    m.stairs(X(172), X(238), -0.32, 0.12, base, 3, 'stone')
    boards = lambda r, h, w: kit.planks(r, h, w, 10, 2.8)
    for a, b in (posts[:2], posts[2:]):
        c = (a + b) / 2
        hole = (c - 0.52, c + 0.52, 1.38, 2.36)
        m.wall(a, b, base, head, front, hole, 'wood', boards)
        m.window(*hole, front, 1, 'wood', 'wood', 'paper|wood', kit.grille(8, thick=3))
        for y in (0.50, 1.10, 2.46):
            m.box(a, b, y, y + 0.17, front - 0.07, front, 'wood', kit.beam, 'b')
    m.wall(posts[1], posts[2], 2.3, head, front, None, 'wood', boards)
    m.door(X(166), X(244), base + 0.03, 2.32, front, 2, 'wood', lambda r, h, w: kit.planks(r, h, w, 13, 3.0), 'wood', edge=0.12)
    for sign in (-1, 1):
        m.box(X(205) + sign * 0.13 - 0.03, X(205) + sign * 0.13 + 0.03, 1.22, 1.50, front + 0.04, front + 0.1, 'dark', kit.beam, 'b')
    for x in posts:
        m.pillar(x, front, base, 2.92, 0.15, 'wood', None, 'stone', 0.20)
        m.bracket(x, 2.80, front - 0.05, 'wood', None, 1.25)
    m.box(posts[0] - 0.1, posts[3] + 0.1, 2.68, 2.84, front - 0.08, front, 'wood', kit.beam, 'b')
    m.flanks(posts[3], front, back, base, head, 'wood', boards, posts=(middle, back), beams=(1.10, 2.46))
    m.cut(kit.piece('sign_nun'), 0, 2.86, front - 1.08, 'dark|paper', 0.08, 0.85, lean=-0.12)
    y = m.roof(3.78, X(298), -0.28, middle, middle, low, rise, 0.42, 'soot', 0.32, 0.32, patch=('old', 0.07), radius=0.10, hip=(0.13, 0.22), horn=1.15)
    m.ridge(X(298), y, middle, 'soot', ends='block', size=0.95)
    # 풍경
    x, z, top = 3.74, 0.05, low + 0.30
    for k in range(5):
        m.box(x - 0.025, x + 0.025, top - 0.10 - k * 0.10, top - 0.02 - k * 0.10, z - 0.012, z + 0.012, 'bronze', kit.flat(3 - k % 2), 'bd')
    y = top - 0.56
    m.ball(x, y + 0.04, z, 0.06, 'bronze', sides=6)
    shine = lambda r, h, w: kit.lacquer(r, h, w) - 0.3
    m.lathe(x, z, [(y - 0.44, .30), (y - 0.40, .29), (y - 0.30, .22), (y - 0.12, .19), (y - 0.03, .13), (y, .003)], 'bronze', shine, 10)
    m.box(x - 0.012, x + 0.012, y - 0.66, y - 0.40, z - 0.01, z + 0.01, 'bronze', kit.flat(2), 'bd')
    m.box(x - 0.10, x + 0.10, y - 1.08, y - 0.64, z - 0.02, z + 0.02, 'wood', kit.beam, 'd')
