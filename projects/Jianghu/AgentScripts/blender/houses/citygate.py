"""낙양 성문 — 무지개문이 뚫린 성벽 위에 이층 문루."""
import kit
from houses.citywall import TOP, WALK, rampart

TALL = 9.4


def build(m):
    X, Y = kit.draft(683, TALL)
    left, right = -7.056, 6.795                          # 지도에 선 양쪽 성벽의 끝에 꼭 닿는다
    door = (0.0, 1.42, 1.50, 1.18)
    rampart(m, left, right, 8, -0.04, door)
    for x0, x1 in ((left, -1.62), (1.62, right)):
        m.box(x0, x1, 0, 0.46, -0.11, -0.04, 'brick', kit.bricks(22, 44, 3.4), 'bdlr')
    m.arch(0, 1.42, 0.40, 1.50, 1.18, -0.04, 3.1, 'ash', 0.24, 0.10, 13)
    for sign in (-1, 1):
        a, b = sorted((sign * 1.36, sign * 1.86))
        m.box(a, b, 0, 0.42, -0.20, 0.3, 'ash', kit.smoothstone(3.6))
        x = sign * 1.86                                  # 문 귀의 금빛 당초
        m.box(*sorted((x, x - sign * 1.28)), 3.02, 3.10, -0.14, -0.04, 'gold', kit.beam, 'b')
        m.box(*sorted((x, x - sign * 0.09)), 2.10, 3.10, -0.14, -0.04, 'gold', kit.beam, 'b')
        for k, (dx, dy, r) in enumerate(((0.30, 0.28, .17), (0.68, 0.20, .11), (0.22, 0.66, .10))):
            m.coin((x - sign * dx, 3.02 - dy, -0.12), (0, 0, -1), r, 'gold', kit.disc, 8)
        m.quad([(sign * 1.40, 0.02, 2.6), (sign * 1.40, 2.0, 2.6), (sign * 1.40, 2.0, 1.4), (sign * 1.40, 0.02, 1.4)], (-sign, 0, 0), 'door|gold', kit.studs)       # 안으로 젖힌 문짝

    # 문루 아래층
    front, column, middle, head = 1.18, 0.98, 1.92, 6.1
    red = kit.coat(2.7)
    posts = [X(p) for p in (141, 214, 287, 395, 468, 541)]
    leaf = kit.grille(6, 'cross', 0.28, kit.cloud(7, 14), 3, 2)
    for k, (a, b) in enumerate(zip(posts, posts[1:])):
        m.wall(a, b, WALK, head, front, None, 'red', red)
        m.door(a + 0.24, b - 0.24, WALK + 0.03, 5.24, front - 0.10, 4 if k == 2 else 2, 'paper|red|gold', leaf, 'red', sink=0.08, edge=0.06)
        m.box(a, b, 5.36, 5.52, column - 0.07, column + 0.07, 'door|gold', lambda r, h, w: 12 + kit.knurl(r, h, w) * 0.6)
        m.bracket((a + b) / 2, 5.50, column, 'red', 'gold', 1.0)
    for x in posts:
        m.pillar(x, column, WALK, 5.56, 0.15, 'red', 'gold', None)
        m.bracket(x, 5.50, column, 'gold', 'gold', 1.2)
    m.flanks(posts[5], front, 2.9, WALK, head, 'red', red, posts=(1.9,), post='red', beams=(5.3,))
    for a, b in ((-4.60, -1.16), (1.16, 4.60)):
        m.balustrade(a, b, WALK, 0.60, 4, 0.52, 'white', kit.cloud(9, 26), knobs='gold')
    for sign in (-1, 1):
        m.balustrade(0.60, 1.30, WALK, sign * 4.60, 2, 0.52, 'white', None, False, knobs='gold')
    m.roof(5.16, 4.18, 0.20, 1.02, middle, 6.02, 0.44, 0.36, 'azure', 0.34, 0.42, wood='red', tip='gold', radius=0.095, hip=(0.10, 0.17), horn=0.8)

    # 문루 위층
    floor, head2, wall2 = 6.46, 8.36, 1.30
    m.box(-4.12, 4.12, floor - 0.10, floor, 0.92, 2.9, 'gold', kit.beam)
    m.rail(-4.0, 4.0, floor, 1.02, 0.50, 9, True, 'red', 'red', 'gold')
    for sign in (-1, 1):
        m.rail(1.02, 2.8, floor, sign * 4.0, 0.50, 4, False, 'red', 'red', 'gold')
    posts = [X(p) for p in (166, 228, 286, 396, 455, 516)]
    for k, (a, b) in enumerate(zip(posts, posts[1:])):
        c, reach = (a + b) / 2, (b - a) / 2 - 0.20
        hole = (c - reach, c + reach, floor + 0.42, 7.66)
        m.wall(a, b, floor, head2, wall2, hole, 'red', red)
        m.window(*hole, wall2, 4 if k == 2 else 2, 'red', 'red', 'paper|red', kit.grille(6, thick=2))
        m.bracket(c, 7.86, wall2, 'red', 'gold', 0.9)
    for x in posts:
        m.pillar(x, wall2 - 0.06, floor, 7.92, 0.14, 'red', 'gold', None)
        m.bracket(x, 7.84, wall2, 'gold', 'gold', 1.1)
    m.flanks(posts[5], wall2, 2.8, floor, head2, 'red', red, posts=(2.0,), post='red', beams=(7.6,))
    y = m.roof(4.62, 2.80, 0.68, middle, middle, 8.16, 0.86, 0.46, 'azure', 0.34, 0.42, wood='red', tip='gold', gable=0.62, radius=0.095, hip=(0.10, 0.17), horn=0.8)
    m.ridge(2.80, y, middle, 'gold', ends=None)
    m.cut(kit.coarse(kit.piece('city_crest')), 0, y + 0.10, middle - 0.16, 'gold|dark', 0.18)
    for sign in (-1, 1):
        m.cut(kit.coarse(kit.piece('city_dragon')), sign * 2.86, y - 0.10, middle - 0.18, 'gold|dark', 0.32, 1.05, flip=sign > 0)
    m.cut(kit.coarse(kit.piece('city_eave')), 0, 8.10, 0.60, 'gold|dark', 0.08)
    m.cut(kit.piece('sign_city'), 0, 5.72, 0.02, 'azure|gold', 0.12, 0.98, lean=-0.1)
