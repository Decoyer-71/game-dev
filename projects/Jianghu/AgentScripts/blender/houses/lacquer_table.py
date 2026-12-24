import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.75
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

    def rod(p, q, r, c, t=3):
        m.log(np.array(p) * 0.01, np.array(q) * 0.01, r * 0.01, c, paint(t), 12)

    frame(85, 26, 40, "door", 3, 8, "gold")
    box(0, 12, 4, 66, 7, 3, "wood", 2)
    for s in (-1, 1):
        for j in range(3):
            box(s * (5 + 9 * j), 13, 2, 8, 2, 2, "gold", 4, 30 * s * (-1) ** j)
    box(0, 13, 2, 6, 6, 2, "gold", 4, 45)
    for x in (-29, -15, 28):
        cup(x, 26, 12, 5)
    pot(7, 26, 22, [(0, 7), (8, 12), (16, 11), (24, 5), (36, 5), (39, 7)], "paper", 5)
    pot(7, 65, 22, [(0, 7), (3, 6), (5, 2)], "gold", 5)
    ball(7, 72, 22, 3, "paper", 5)
    path([(-2, 37, 22), (-8, 43, 22), (-11, 53, 22), (-15, 56, 22)], 2, "paper", 5)
    path([(11, 57, 22), (20, 61, 22), (24, 59, 22), (25, 52, 22), (17, 39, 22)], 2, "paper", 5)
    box(7, 34, 10, 8, 8, 2, "blue", 3, 45)
    box(7, 36, 9, 4, 4, 2, "white", 5, 45)
    finish(m, TALL, 57 / 54)
