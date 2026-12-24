import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.9
THRIFTY = False


def build(m):
    # 치수는 센티미터 단위로 잡는다.
    def pot(x, y, z, profile, c, t=3, cap=True):
        rings = [((y + a) * 0.01, r * 0.01) for a, r in profile]
        m.lathe(x * 0.01, z * 0.01, rings, c, paint(t), 16)
        if cap:
            h, r = rings[-1]
            m.coin((x * 0.01, h, z * 0.01), (0, 1, 0), r, c, paint(t), 16)

    def path(points, r, c, t=3):
        for a, b in zip(points, points[1:]):
            rod(a, b, r, c, t)

    def frame(w, h, d, c, t, leg, trim=None):
        box(0, h - leg * 0.76, d / 2, w, leg * 0.76, d, c, t)
        box(0, h - leg * 1.09, d / 2, w - 3, leg * 0.34, d - 3, trim or c, 3 if trim else t - 1)
        for s in (-1, 1):
            x = s * (w / 2 - leg)
            for z in (leg, d - leg):
                box(x, 0, z, leg, h - leg, d * 0.0 + leg, c, t)
                box(x, 0, z, leg + 1, leg * 0.5, leg + 1, c, t - 1)
                box(x - s * leg * 0.68, h - 1.84 * leg, z, leg * 1.24, leg * 0.72, leg * 0.69, c, t - 1)
                if trim:
                    box(x - s * leg * 0.75, h - 1.75 * leg, z - leg * 0.36, leg * 0.74, leg * 0.4, 1, trim, 4)
            box(x, h - 1.56 * leg, d / 2, leg * 0.8, leg * 0.52, d - leg * 2, c, t - 1)
        for z in (leg, d - leg):
            box(0, h - 1.55 * leg, z, w - leg * 2, leg * 0.5, leg * 0.75, c, t - 1)

    def cup(x, y, z, r, c="white", t=4):
        pot(x, y, z, [(0, r * 0.54), (0.6 * r, r * 0.94), (r, r), (r, 0.82 * r)], c, t, False)
        pot(x, y, z, [(0.89 * r, 0.83 * r), (0.97 * r, 0.83 * r)], "wood", 2)
        pot(x, y, z, [(0.45 * r, 0.89 * r), (0.57 * r, 0.95 * r)], "teal", 3, False)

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

    def rod(p, q, r, c, t=3):
        m.log(np.array(p) * 0.01, np.array(q) * 0.01, r * 0.01, c, paint(t), 12)

    frame(86, 38, 53, "wood", 3, 10)
    pot(
        0,
        38,
        32,
        [(0, 11), (10, 17), (18, 16), (27, 9), (39, 8), (44, 13), (46, 12), (46, 9)],
        "jade",
        3,
        False,
    )
    pot(0, 82, 32, [(0, 13), (2, 13), (2, 10)], "bronze", 5, False)
    path([(7, 73, 32), (17, 76, 32), (24, 70, 32), (23, 63, 32), (15, 57, 32)], 2, "jade", 2)
    for x in (-25, 0, 25):
        cup(x, 38, 12 if not x else 22, 8, "jade", 4)
    finish(m, TALL, 70 / 76)
