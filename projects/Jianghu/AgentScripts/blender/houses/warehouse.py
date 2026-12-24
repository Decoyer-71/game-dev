"""낙수나루 곳간 — 널벽에 쇠띠 두른 큰 문, 새끼로 눌러 맨 두꺼운 이엉."""
import kit

TALL = 4.8


def build(m):
    X, Y = kit.draft(314, TALL)
    front = 0.42
    low, rise, middle = kit.fit(2.34, 4.22, -0.30, 0.74)
    back = middle * 2 - front
    head = 2.95
    posts = [X(p) for p in (28, 94, 221, 285)]
    boards = lambda r, h, w: kit.planks(r, h, w, 11, 2.6)
    for x in posts:
        m.box(x - 0.21, x + 0.21, 0, 0.26, front - 0.22, front + 0.18, 'stone', kit.smoothstone())
        m.post(x, front, 0.26, head, 0.15, False)
    for a, b in (posts[:2], posts[2:]):
        m.wall(a, b, 0.10, head, front, None, 'wood', boards)
        for y in (0.22, 1.78):
            m.box(a, b, y, y + 0.17, front - 0.08, front, 'wood', kit.beam, 'b')
    m.wall(posts[1], posts[2], 2.0, head, front, None, 'wood', boards)
    a, b = posts[1] + 0.15, posts[2] - 0.15
    m.door(a, b, 0.10, 2.02, front, 2, 'wood', boards, 'dark')
    for sign, x in ((1, a), (-1, b)):
        for y in (0.38, 1.60):                                                      # 돌쩌귀
            m.box(*sorted((x, x + sign * 0.96)), y, y + 0.13, front + 0.03, front + 0.1, 'log', kit.beam, 'b')
            m.box(*sorted((x - sign * 0.02, x + sign * 0.16)), y - 0.05, y + 0.18, front - 0.02, front + 0.1, 'iron', kit.smoothstone(), 'b')
            m.ball(x + sign * 0.86, y + 0.065, front + 0.03, 0.025, 'iron', sides=5)
        m.hoop(sign * -0.22, 0.86, front + 0.09, 0.12, 'iron', 0.05)
    m.box(posts[1] - 0.2, posts[2] + 0.2, 2.02, 2.24, front - 0.22, front, 'wood', kit.beam, 'b')
    sign = kit.piece('sign_store')
    m.cut(sign, 0, 2.40, -0.56, 'dark|paper', 0.08, 0.92, lean=-0.08)
    m.flanks(posts[3], front, back, 0.0, head, 'wood', boards, posts=(middle, back), beams=(0.22, 1.78))
    y = m.roof(X(306), X(268), -0.30, middle, middle, low, rise, 0.0, 'straw', cover='straw')
    m.log((X(45), y + 0.12, middle), (X(270), y + 0.12, middle), 0.14, 'gold')
    for px in (66, 71, 118, 195, 243, 248):
        m.log((X(px) - 0.035, y + 0.12, middle), (X(px) + 0.035, y + 0.12, middle), 0.175, 'paper', kit.flat(2.4))
    t = 0.52                                                                        # 이엉을 누르는 장대
    py, pz = low + rise * (0.68 * t + 0.32 * t * t) + 0.20, -0.30 + (middle + 0.30) * t
    m.log((X(38), py, pz), (X(276), py, pz), 0.05, 'gold')
    for px in (69, 116, 210, 265):
        m.log((X(px) - 0.04, py, pz), (X(px) + 0.04, py, pz), 0.085, 'paper', kit.flat(2.4))
