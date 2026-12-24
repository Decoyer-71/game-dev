"""고갯마루 세 돌에 맨 기원 띠."""
import kit

TALL, SEED = 2.0, 7


def ribbon(m, at, size=1.0):
    """돌탑에 맨 기원 띠. 허리를 두르고 두 가닥이 바람에 날린다."""
    x, y, z, r = at
    m.lathe(x, z, [(y, r), (y + 0.03, r * 1.06), (y + 0.16 * size, r * 1.05), (y + 0.19 * size, r)], 'red', kit.lacquer, 12)
    for path in ([(0, 0.14), (0.32, 0.05), (0.62, 0.13), (0.86, 0.02)], [(0, 0.08), (0.24, -0.16), (0.5, -0.24), (0.68, -0.44)]):
        for (a, b), (c, d) in zip(path, path[1:]):
            m.quad([(x + r * 0.8 + a * size, y + (b - 0.17) * size, z - r * 0.6), (x + r * 0.8 + a * size, y + b * size, z - r * 0.6), (x + r * 0.8 + c * size, y + d * size, z - r * 0.6), (x + r * 0.8 + c * size, y + (d - 0.17) * size, z - r * 0.6)], (0, 0.2, -1), 'red', kit.beam)


def grow(g):
    for i, (x, y, w, h) in enumerate(((0, 0, 1.4, 0.72), (-0.04, 0.6, 1.1, 0.6), (0.02, 1.1, 0.8, 0.52))):
        g.rock((x, y, 0.6), (w, h, w * 0.75), 'mat_cliff', sink=0.2, cuts=22, rough=0.03, budget=260, seed=211 + i, moss=0.12)
    ribbon(g.model, (0.0, 1.03, 0.6, 0.42))
    g.tuft([(-0.6, 0.0), (0.55, -0.02)], 'tuft_grass', 0.34)
