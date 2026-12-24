"""낙양 패방 — 붉은 기둥 넷, 가운데가 높은 세 칸짜리 문. 사람이 밑으로 지나간다."""
import kit

TALL = 5.4


def build(m):
    X, Y = kit.draft(380, TALL)
    z = 0.30
    posts = [X(p) for p in (39, 125, 254, 341)]
    tops = (3.70, 4.62, 4.62, 3.70)
    for x, top in zip(posts, tops):
        m.box(x - 0.40, x + 0.40, 0, 0.20, z - 0.40, z + 0.40, 'brick', kit.smoothstone(3.0))
        m.box(x - 0.34, x + 0.34, 0.20, 0.40, z - 0.34, z + 0.34, 'brick', kit.smoothstone(2.4))
        m.lathe(x, z, [(0.40, .24), (0.46, .30), (0.58, .31), (0.66, .23)], 'gold', kit.knurl, 10)
        m.pillar(x, z, 0.62, top, 0.19, 'red', None, None, sides=12)
    carve = lambda r, h, w: panel(r, h, w)
    for a, b, y0, y1, size in ((posts[0], posts[1], 2.78, 3.26, 0.42), (posts[1], posts[2], 3.42, 4.04, 0.66), (posts[2], posts[3], 2.78, 3.26, 0.42)):
        m.box(a, b, y0, y1, z - 0.11, z + 0.11, 'red|gold', carve, 'b')
        m.quad([(a, y0, z - .11), (a, y0, z + .11), (b, y0, z + .11), (b, y0, z - .11)], (0, -1, 0), 'red', kit.flat(1))
        for sign, x in ((1, a), (-1, b)):
            m.brace(x + sign * 0.19, y0, z, sign, size, size * 0.85, 'gold', 0.05, 6)
    for x, y in ((posts[0], 2.78), (posts[3], 2.78), (posts[1], 3.46), (posts[2], 3.46)):      # 기둥 어깨의 금장식
        m.box(x - 0.23, x + 0.23, y, y + 0.46, z - 0.23, z + 0.23, 'dark|gold', kit.framed)
    for sign in (-1, 1):
        a, b = sorted((sign * (posts[2] + 0.1), sign * (posts[3] + 0.1)))
        m.box(a, b, 3.26, 3.40, z - 0.16, z + 0.16, 'red', kit.beam)
        for k in range(4):
            m.bracket(a + (b - a) * (k + 0.5) / 4, 3.38, z - 0.02, 'red', None, 0.95)
        with m.moved(sign * 2.64):
            y = m.roof(1.18, 0.62, -0.32, z, z, 3.72, 0.44, 0.30, 'azure', 0.23, 0.25, wood='red', tip='gold', trim='gold', radius=0.07, hip=(0.06, 0.11), horn=0.40, fine=0.7)
            m.box(-0.66, 0.66, y - 0.04, y + 0.13, z - 0.09, z + 0.09, 'gold', kit.beam)
        m.cut(kit.coarse(kit.piece('silk_dragon')), sign * 3.28, y - 0.04, z - 0.12, 'gold|dark', 0.24, 0.95, flip=sign > 0)
    m.box(posts[1] - 0.25, posts[2] + 0.25, 4.04, 4.18, z - 0.20, z + 0.20, 'red', kit.beam)
    for k in range(7):
        m.bracket(-1.50 + 3.0 * k / 6, 4.16, z - 0.02, 'red', None, 1.05)
    y = m.roof(2.12, 1.32, -0.42, z, z, 4.56, 0.54, 0.40, 'azure', 0.24, 0.26, wood='red', tip='gold', trim='gold', radius=0.075, hip=(0.07, 0.13), horn=0.48, fine=0.8)
    m.ridge(1.32, y, z, 'gold', ends=None, fine=0.8)
    m.cut(kit.piece('city_crest'), 0, y + 0.10, z - 0.12, 'gold|dark', 0.14, 1.0)
    for sign in (-1, 1):
        m.cut(kit.coarse(kit.piece('silk_dragon')), sign * 1.34, y - 0.04, z - 0.14, 'gold|dark', 0.28, 1.15, flip=sign > 0)


def panel(rng, h, w):
    """금빛 당초를 새긴 붉은 도리."""
    tone = kit.smoothstone(2.6)(rng, h, w)
    if h > 10:
        tone[1:3], tone[-3:-1] = 13.4, 11.8
        kit.put(tone, kit.cloud(13, 52), 4, h - 4, 4, w - 4, 10)
    return tone
