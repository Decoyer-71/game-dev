import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1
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

    def paint(t):
        if callable(t):
            return t
        return lambda rng, h, w: kit.beam(rng, h, w, t, min(h, w) >= 4)

    pot(0, 0, 20, [(0, 19), (3, 19), (5, 16), (6, 12), (10, 10), (14, 6), (18, 3), (65, 2.4)], "gold", 3)
    for y in (20, 51):
        pot(0, y, 20, [(0, 3), (2, 5), (5, 5), (7, 3)], "gold", 4)
    pot(0, 62, 20, [(0, 3), (5, 9), (11, 16), (14, 20), (16, 20), (16, 17), (13, 14)], "gold", 3)
    pot(0, 74, 20, [(0, 15), (1, 16)], "bronze", 1)
    path(
        [(16, 74, 20), (22, 77, 20), (24, 83, 20), (22, 87, 20), (17, 88, 20), (15, 85, 20), (16, 78, 20)],
        2,
        "gold",
        4,
    )
    path([(-13, 73, 20), (-19, 76, 20), (-23, 79, 20)], 2.4, "gold", 4)
    rod((-19, 78, 20), (-23, 81, 20), 1, "night", 1)
    finish(m, TALL, 34 / 64)
