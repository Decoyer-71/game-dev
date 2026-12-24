import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.3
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

    def paint(t):
        if callable(t):
            return t
        return lambda rng, h, w: kit.beam(rng, h, w, t, min(h, w) >= 4)

    pot(0, 0, 20, [(0, 19), (3, 19), (5, 16), (6, 12), (10, 10), (14, 6), (18, 3), (65, 2.4)], "gold", 3)
    for y in (20, 51):
        pot(0, y, 20, [(0, 3), (2, 5), (5, 5), (7, 3)], "gold", 4)
    pot(0, 62, 20, [(0, 3), (8, 7), (12, 16), (15, 17), (15, 14), (13, 9)], "gold", 4)
    pot(0, 75, 20, [(0, 8), (24, 8), (26, 7), (25, 5)], "plaster", 5)
    rod((0, 100, 20), (1, 106, 20), 1, "night", 1)
    for x in (-5, 2):
        pot(x, 90 + x, 14, [(0, 1), (4, 1.6), (10 - x, 1.8)], "paper", 5)
    finish(m, TALL, 25 / 85)
    m.blaze(0, TALL * 1.0, TALL * .19, TALL * .13)
