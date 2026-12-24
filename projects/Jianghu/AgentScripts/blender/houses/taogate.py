"""화산 산문 — 매화를 새긴 흰 돌기둥 둘에 잿빛 기와를 얹었다. 사람이 밑으로 지나간다."""
import kit

TALL = 5.4


def build(m):
    X, Y = kit.draft(259, TALL)
    z, marble = 0.42, kit.smoothstone(3.2)
    for sign, a, b in ((-1, X(20), X(62)), (1, X(198), X(240))):
        c = (a + b) / 2
        for half, y0, y1, d in ((0.72, 0, 0.36, 0.46), (0.60, 0.36, 0.74, 0.38), (0.52, 0.74, 0.98, 0.32)):
            m.box(c - half, c + half, y0, y1, z - d, z + d, 'white', marble)
        m.box(a, b, 0.98, 3.92, z - 0.26, z + 0.26, 'white', kit.carved(kit.plum(3) * 0, 3.2))
        m.cut(kit.piece('plum_stem'), c, 1.34, z - 0.29, 'white|slate', 0.03, 1.15, edge='white')
        m.box(c - 0.64, c + 0.64, 3.90, 4.20, z - 0.40, z + 0.40, 'white', kit.smoothstone(3.6))
        m.box(c - 0.46, c + 0.46, 4.20, 4.76, z - 0.28, z + 0.28, 'white', marble)
        inner = b if sign < 0 else a
        m.brace(inner, 3.46, z, -sign, 0.74, 0.62, 'white', 0.10, 6)
    a, b = X(62) - 0.02, X(198) + 0.02
    m.box(a, b, 3.44, 3.64, z - 0.20, z + 0.20, 'white', kit.smoothstone(3.4), 'b')
    m.box(a, b, 3.64, 4.40, z - 0.15, z + 0.15, 'white', marble, 'bd')
    m.cut(kit.piece('plum_branch'), 0, 3.70, z - 0.18, 'white|slate', 0.03, 1.02, edge='white')
    m.box(a, b, 4.40, 4.66, z - 0.24, z + 0.24, 'white', kit.smoothstone(3.6), 'b')
    m.quad([(a, 3.44, z - .2), (a, 3.44, z + .2), (b, 3.44, z + .2), (b, 3.44, z - .2)], (0, -1, 0), 'white', kit.flat(1))
    m.box(X(26), X(233), 4.66, 4.86, z - 0.34, z + 0.34, 'white', kit.smoothstone(3.0), 'b')
    y = m.roof(2.40, 1.62, -0.36, z, z, 4.92, 0.50, 0.30, 'slate', 0.27, 0.27, trim='white', wood='slate', radius=0.082, hip=(0.10, 0.16), horn=0.8, fine=0.8)
    m.ridge(1.60, y, z, 'white', ends='block', size=0.85, fine=0.9)
