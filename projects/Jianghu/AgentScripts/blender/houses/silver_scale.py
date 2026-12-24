import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.1
THRIFTY = False


def build(m):
    # 치수는 센티미터 단위로 잡는다.
    def pot(x, y, z, profile, c, t=3, cap=True):
        rings = [((y + a) * 0.01, r * 0.01) for a, r in profile]
        m.lathe(x * 0.01, z * 0.01, rings, c, paint(t), 16)
        if cap:
            h, r = rings[-1]
            m.coin((x * 0.01, h, z * 0.01), (0, 1, 0), r, c, paint(t), 16)

    def rod(p, q, r, c, t=3):
        m.log(np.array(p) * 0.01, np.array(q) * 0.01, r * 0.01, c, paint(t), 12)

    def path(points, r, c, t=3):
        for a, b in zip(points, points[1:]):
            rod(a, b, r, c, t)

    def ball(x, y, z, r, c, t=3):
        pot(
            x,
            y - r,
            z,
            [(r * a, r * b) for a, b in [(0, 0.25), (0.3, 0.73), (0.8, 1), (1.2, 1), (1.7, 0.73), (2, 0.25)]],
            c,
            t,
        )

    def paint(t):
        if callable(t):
            return t
        return lambda rng, h, w: kit.beam(rng, h, w, t, min(h, w) >= 4)

    pot(0, 0, 19, [(0, 19), (4, 19), (5, 13), (10, 11), (14, 6), (19, 3), (91, 2)], "gold", 3)
    for y in (20, 74, 82):
        pot(0, y, 19, [(0, 3), (2, 5), (6, 5), (8, 3)], "gold", 4)
    ball(0, 94, 19, 5, "gold", 4)
    for s in (-1, 1):
        x = 30 * s
        path([(0, 82, 19), (17 * s, 82, 19), (x, 77, 19), (34 * s, 82, 19)], 1.6, "gold", 4)
        ball(x, 77, 19, 3, "bronze", 4)
        for j in range(3):
            a = j * 2.094
            rod((x, 75, 19), (x + 14 * np.cos(a), 36, 19 + 14 * np.sin(a)), 0.65, "bronze", 1)
        pot(x, 29, 19, [(0, 6), (4, 12), (7, 14), (8, 14), (8, 12), (5, 9)], "gold", 4)
    finish(m, TALL, 55 / 68)
