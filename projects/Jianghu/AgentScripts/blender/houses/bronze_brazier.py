import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1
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

    def rod(p, q, r, c, t=3):
        m.log(np.array(p) * 0.01, np.array(q) * 0.01, r * 0.01, c, paint(t), 12)

    for a in np.arange(3) * 2.094:
        x, z = np.sin(a), -np.cos(a)
        path([(32 * x, 31, 53 + 32 * z), (38 * x, 10, 53 + 38 * z), (44 * x, 5, 53 + 44 * z)], 6, "bronze", 3)
        ball(37 * x, 17, 53 + 37 * z, 7, "bronze", 4)
    pot(
        0,
        20,
        53,
        [(0, 26), (8, 40), (14, 48), (31, 48), (38, 44), (42, 44), (42, 39), (32, 38), (25, 32)],
        "bronze",
        2,
    )
    pot(0, 58, 53, [(0, 46), (4, 48), (6, 47), (6, 40)], "bronze", 4, False)
    for s in (-1, 1):
        path([(43 * s, 51, 53), (47 * s, 76, 53), (56 * s, 76, 53)], 5, "bronze", 4)
    for j in range(14):
        a = j * np.pi / 7
        x, z = np.sin(a) * 48, 53 - 48 * np.cos(a)
        box(x, 34, z, 21, 16, 2, "bronze", 4, turn=-j * 180 / 7)
        box(x, 36, z, 15, 12, 3, "bronze", 2, turn=-j * 180 / 7)
        box(x, 38, z, 8, 7, 4, "bronze", 4, turn=-j * 180 / 7)
    for x, z in [(-21, 53), (0, 35), (17, 55), (-5, 66), (0, 51)]:
        ball(x, 51, z, 10, "red", 3)
        ball(x - 2, 59, z, 4, "fire", 2)
    finish(m, TALL, 103 / 89)
    m.blaze(0, TALL * .55, TALL * .48, TALL * .55)
