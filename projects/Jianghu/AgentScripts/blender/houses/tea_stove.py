import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.2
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

    for x in (-17, 17):
        for z in (13, 46):
            pot(x, 0, z, [(0, 4), (4, 5), (12, 4)], "old", 3)
    pot(0, 7, 30, [(0, 18), (6, 24), (24, 26), (33, 23), (35, 28), (39, 28), (39, 22)], "old", 3)
    rod((0, 21, 2), (0, 21, 9), 12, "old", 1)
    for x in (-6, 0, 6):
        rod((x - 3, 15, 2), (x + 3, 20, 2), 2, "fire", 1)
    pot(0, 46, 30, [(0, 16), (5, 21), (13, 23), (21, 21), (27, 15)], "bronze", 3)
    pot(0, 73, 30, [(0, 17), (3, 16), (6, 7)], "bronze", 4)
    ball(0, 81, 30, 4, "bronze", 3)
    path([(-17, 54, 30), (-25, 61, 30), (-29, 71, 30), (-34, 73, 30)], 3.5, "bronze", 3)
    path([(20 * np.cos(a), 68 + 31 * np.sin(a), 30) for a in np.linspace(0, np.pi, 15)], 2.5, "bronze", 4)
    finish(m, TALL, 56 / 86)
