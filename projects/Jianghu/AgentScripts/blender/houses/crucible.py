import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.8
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

    for x in (-24, 24):
        for z in (13, 51):
            pot(x, 0, z, [(0, 6), (4, 6), (14, 4)], "iron", 3)
    pot(0, 11, 32, [(0, 31), (5, 32), (30, 27), (35, 29), (38, 28), (38, 22)], "iron", 3)
    pot(0, 46, 32, [(0, 24), (3, 24)], "iron", 1)
    pot(0, 47, 32, [(0, 12), (8, 17), (21, 20), (24, 19), (24, 15)], "iron", 4, False)
    pot(0, 64, 32, [(0, 16), (6, 15)], "onyx", 1)
    for s in (-1, 1):
        path(
            [(26 * s, 39, 32), (35 * s, 42, 32), (39 * s, 39, 32), (39 * s, 31, 32), (29 * s, 30, 32)],
            2.5,
            "iron",
            4,
        )
        path([(14 * s, 54, 32), (25 * s, 68, 32), (29 * s, 68, 32)], 3, "iron", 3)
    box(0, 12, 1, 25, 12, 4, "onyx", 1)
    rod((0, 23, -1), (0, 23, 5), 12, "onyx", 1)
    points = (
        [(-14, 12, -2)]
        + [(14 * np.sin(a), 23 + 14 * np.cos(a), -2) for a in np.linspace(-np.pi / 2, np.pi / 2, 11)]
        + [(14, 12, -2)]
    )
    path(points, 2, "iron", 4)
    box(0, 12, -1, 22, 3, 5, "iron", 3)
    finish(m, TALL, 52 / 57)
