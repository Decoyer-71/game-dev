"""천마신교의 문 — 검은 돌기둥 둘, 핏빛 들보, 그을린 기와. 사람이 밑으로 지나간다."""
import kit

TALL = 6.4


def build(m):
    z, rock = 0.62, kit.smoothstone(3.0)
    for sign in (-1, 1):
        c = sign * 2.35
        for half, y0, y1, d in ((0.92, 0, 0.40, 0.62), (0.78, 0.40, 0.78, 0.52)):
            m.box(c - half, c + half, y0, y1, z - d, z + d, 'onyx', rock)
        m.box(c - 0.62, c + 0.62, 0.78, 4.30, z - 0.42, z + 0.42, 'onyx', kit.bricks(18, 30, 2.8), 'bd')
        m.box(c - 0.74, c + 0.74, 4.28, 4.60, z - 0.52, z + 0.52, 'onyx', kit.smoothstone(3.6))

        def flag(u, v, s=c):
            return s + (u - 0.5) * 0.74, 4.05 - (1 - v) * 2.5 + 0.22 * abs(u - 0.5) * 2 * (1 - v), z - 0.50
        m.drape(flag, 6, 5, 0.74, 2.5, 'red|gold', kit.folds(2, 2.8, 0.7, (0.10, 1)))
        m.box(c - 0.46, c + 0.46, 4.02, 4.12, z - 0.56, z - 0.44, 'gold', kit.beam)
        m.brace(c - sign * 0.62, 3.72, z, -sign, 0.80, 0.70, 'door', 0.12, 6)
    m.box(-1.75, 1.75, 3.70, 3.96, z - 0.24, z + 0.24, 'door', kit.beam)
    m.box(-1.75, 1.75, 3.96, 4.62, z - 0.16, z + 0.16, 'onyx', kit.smoothstone(2.6), 'bd')
    m.box(-3.1, 3.1, 4.60, 4.86, z - 0.44, z + 0.44, 'door', kit.beam, 'b')
    m.cut(kit.piece('sign_cult'), 0, 3.60, z - 0.36, 'night|gold', 0.10, 0.92)
    for x in (-2.35, -1.2, 0, 1.2, 2.35):
        m.bracket(x, 4.74, z - 0.40, 'door', 'gold', 1.1)
    y = m.roof(3.60, 2.55, -0.62, z, z, 5.04, 0.72, 0.52, 'soot', 0.29, 0.29, trim='door', wood='door', tip='gold', radius=0.086, hip=(0.10, 0.17), horn=1.1, fine=0.9)
    m.ridge(2.5, y, z, 'door', 'gold')
