import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.9
THRIFTY = False


def build(m):
    # 치수는 센티미터 단위로 잡는다.
    def box(x, y, z, w, h, d, c="wood", t=3, lean=0, turn=0):
        m.block(
            np.array((x, y + h / 2, z)) * 0.01,
            np.array((w, h, d)) * 0.01,
            lean=lean,
            turn=turn,
            ramp=c,
            paint=paint(t),
        )

    def paint(t):
        if callable(t):
            return t
        return lambda rng, h, w: kit.beam(rng, h, w, t, min(h, w) >= 4)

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

    for j in range(3):
        for k in range(5):
            box(15 * (k - 2), 11 * j, 34, 14.7, 10.7, 56, "stone", kit.smoothstone(3 + j % 2))
    rod((0, 9, 4), (0, 9, 9), 13, "night", 1)
    path(
        [(-15, 0, 3)]
        + [(15 * np.sin(a), 9 + 15 * np.cos(a), 3) for a in np.linspace(-np.pi / 2, np.pi / 2, 11)]
        + [(15, 0, 3)],
        3,
        "stone",
        5,
    )
    pot(0, 33, 34, [(0, 24), (7, 32), (16, 35), (30, 34), (40, 26), (44, 21)], "soot", 2)
    pot(0, 77, 34, [(0, 27), (4, 27), (10, 13)], "soot", 3)
    ball(0, 91, 34, 7, "soot", 2)
    path([(29, 49, 34), (40, 58, 34), (47, 72, 34), (53, 74, 34)], 5, "soot", 2)
    path([(-30, 55, 34), (-41, 59, 34), (-41, 67, 34), (-36, 71, 34), (-28, 69, 34)], 3, "soot", 2)
    for s in (-1, 1):
        path(
            [
                (x * s, 54 + y, 34 - np.sqrt(35**2 - x * x))
                for x, y in [(0, -6), (8, -1), (11, 5), (17, 7), (23, 2), (19, -3), (14, -2)]
            ],
            1.5,
            "stone",
            3,
        )
    finish(m, TALL, 60 / 67)
