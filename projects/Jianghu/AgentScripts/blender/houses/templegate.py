"""소림사 산문 — 무지개문 셋. 가운데 문은 열려 있고 땅높이로 뚫려 사람이 지나간다. 양옆 담까지 한 몸이다."""
import kit
from houses.templewall import segment

TALL = 5.6


def build(m):
    X, Y = kit.draft(428, TALL)
    front, back, middle, base, head = 0.44, 1.34, 0.90, 0.52, 4.55
    posts = [X(p) for p in (51, 157, 270, 377)]
    pass_ = 0.82                                          # 가운데 길의 반너비
    red = kit.coat(2.9)
    for a, b in ((-3.92, -pass_), (pass_, 3.92)):
        m.box(a, b, 0, base - 0.14, 0.0, back + 0.25, 'stone', kit.bricks(13, 34, 2.9), 'bdt')
        m.box(a - 0.05, b + 0.05, base - 0.14, base, -0.05, back + 0.25, 'stone', kit.bricks(12, 40, 3.8), 'bd')
    m.quad([(-pass_, .015, -0.3), (-pass_, .015, back + .5), (pass_, .015, back + .5), (pass_, .015, -0.3)], (0, 1, 0), 'stone', kit.bricks(18, 30, 3.0))

    # 가운데 — 뚫린 문
    a, b = posts[1], posts[2]
    m.arch_wall(a, b, 0, head, front, 0, pass_, 2.02, 0.72, 'red', red, 12)
    m.arch(0, pass_, 0.0, 2.02, 0.72, front, back - front, 'ash', 0.19, 0.08, 11)
    for sign in (-1, 1):                                  # 안으로 젖혀 둔 문짝
        x = sign * (pass_ - 0.05)
        m.quad([(x, .04, back + 0.75), (x, 2.2, back + 0.75), (x, 2.2, back), (x, .04, back)], (-sign, 0, 0), 'door|gold', kit.studs)
        m.box(*sorted((x, x + sign * 0.06)), 0.04, 2.2, back - 0.04, back, 'door', kit.beam)
    # 양옆 — 닫힌 문과 돌계단
    for p, q, px in ((posts[0], posts[1], 105), (posts[2], posts[3], 322)):
        c = X(px)
        m.arch_wall(p, q, base, head, front, c, 0.60, 2.10, 0.52, 'red', red, 10)
        m.arch(c, 0.60, base, 2.10, 0.52, front, 0.24, 'ash', 0.17, 0.08, 9)
        for sign in (-1, 1):
            u, v = sorted((c, c + sign * 0.62))
            m.quad([(u, base, front + .2), (u, 2.66, front + .2), (v, 2.66, front + .2), (v, base, front + .2)], (0, 0, -1), 'door|gold', kit.studs)
            m.hoop(c + sign * 0.15, 1.42, front + 0.19, 0.08, 'gold')
        m.stairs(c - 0.52, c + 0.52, -0.30, -0.05, base, 4, 'stone', 'ash', kit.smoothstone(3.2))
    for x in posts:
        m.lathe(x, front, [(base, .32), (base + .16, .32), (base + .20, .27), (base + .38, .26)], 'ash', kit.smoothstone(3.0, False), 10)
        m.pillar(x, front, base + 0.36, 3.55, 0.19, 'red', None, None, sides=12)
        m.yoke(x, 3.55, front - 0.02, 'log', 1.9, 0.30)
        for sign in (-1, 1):
            if posts[0] - 0.1 < x + sign * 0.3 < posts[3] + 0.1:
                m.brace(x + sign * 0.18, 3.36, front - 0.06, sign, 0.42, 0.24, 'log', 0.05, 4)
    m.box(posts[0] - 0.3, posts[3] + 0.3, 3.36, 3.58, front - 0.14, front, 'red', kit.beam, 'b')
    for p, q in zip(posts, posts[1:]):
        for t in (0.3, 0.7):
            m.yoke(p + (q - p) * t, 3.60, front - 0.02, 'red', 1.5, 0.22)
    m.box(posts[0] - 0.5, posts[3] + 0.5, 4.12, 4.28, front - 0.36, front, 'red', kit.beam, 'b')
    for sign in (-1, 1):
        x = sign * posts[3]
        m.quad([(x, base, back), (x, head, back), (x, head, front), (x, base, front)], (sign, 0, 0), 'red', red)
        m.post(x, back, base, head, 0.14, False, 'red')
        segment(m, *sorted((sign * (posts[3] + 0.05), (-4.303, 0, 4.193)[sign + 1])), 0.40)      # 지도에 선 담의 끝에 꼭 닿는다
    y = m.roof(4.08, 2.60, -0.34, middle, middle, 4.52, 0.74, 0.50, 'jade', 0.31, 0.32, wood='red', gable=0.7, hip=(0.12, 0.19), horn=1.15)
    m.ridge(2.60, y, middle, 'jade', ends=None)
    for sign in (-1, 1):
        m.cut(kit.piece('owl_jade'), sign * 2.60, y - 0.08, middle - 0.16, 'jade|gold', 0.30, 1.05, flip=sign > 0)
    m.cut(kit.piece('sign_shaolin'), 0, 3.42, -0.02, 'azure|gold', 0.10, 0.92, lean=-0.12)
