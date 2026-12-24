"""길가의 돌감실 — 돌지붕 아래 작은 부처가 앉았다."""
import kit

TALL = 1.9


def build(m):
    rock = kit.smoothstone(3.0)
    z = 0.36
    m.box(-0.60, 0.60, 0, 0.22, 0.0, 0.72, 'ash', kit.cracked(2.9, 1))
    m.box(-0.50, 0.50, 0.22, 0.42, 0.06, 0.66, 'ash', rock)
    for sign in (-1, 1):
        a, b = sorted((sign * 0.26, sign * 0.44))
        m.box(a, b, 0.42, 1.24, 0.10, 0.62, 'ash', rock)
        m.brace(sign * 0.26, 1.08, 0.14, -sign, 0.14, 0.12, 'ash', 0.04, 3)
        m.box(*sorted((sign * 0.40, sign * 0.52)), 1.10, 1.26, 0.08, 0.60, 'ash', rock)
    m.box(-0.44, 0.44, 1.06, 1.26, 0.09, 0.62, 'ash', rock)
    m.quad([(-0.28, .42, .56), (-0.28, 1.1, .56), (0.28, 1.1, .56), (0.28, .42, .56)], (0, 0, -1), 'ash', kit.flat(0.4))
    # 부처
    m.box(-0.20, 0.20, 0.42, 0.50, 0.12, 0.50, 'ash', rock)
    m.lathe(0, 0.28, [(0.50, .17), (0.56, .175), (0.61, .12), (0.71, .11), (0.76, .05)], 'ash', kit.flat(3.4), 9)
    for sign in (-1, 1):
        m.ball(sign * 0.10, 0.55, 0.17, 0.062, 'ash', kit.flat(3.6), 7)
        m.log((sign * 0.12, 0.70, 0.26), (sign * 0.03, 0.59, 0.15), 0.033, 'ash', kit.flat(3), 6)
    m.ball(0, 0.82, 0.26, 0.085, 'ash', kit.flat(4.0), 9)
    m.ball(0, 0.905, 0.26, 0.033, 'ash', kit.flat(3), 7)
    y = m.roof(0.66, 0.38, -0.08, z, z, 1.34, 0.30, 0.10, 'brick', 0.165, 0.16, wood='ash', radius=0.052, hip=(0.045, 0.075), horn=0.42, fine=0.45)
    m.ridge(0.38, y, z, 'brick', ends='block', size=0.42, fine=0.42)
