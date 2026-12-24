import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.15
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

    def tea(x, y, z, r, c, t):
        def form(profile, shade):
            pot(x, y, z, [(a * r, b * r) for a, b in profile], c, shade)

        form([(0, 0.55), (0.12, 0.79), (0.55, 1), (0.94, 0.94), (1.25, 0.52)], t)
        form([(1.24, 0.62), (1.34, 0.65), (1.52, 0.25)], t - 1)
        ball(x, y + 1.61 * r, z, 0.17 * r, c, t)

        def curve(points, a):
            path([(x + u * r, y + v * r, z) for u, v in points], a * r, c, t)

        curve([(-0.76, 0.46), (-1.07, 0.76), (-1.33, 1.24), (-1.5, 1.32)], 0.135)
        curve([(0.78, 1), (1.1, 1.24), (1.42, 1.19), (1.54, 0.93), (1.41, 0.65), (0.88, 0.43)], 0.115)
        for s in (-1, 1):
            rod(
                (x, y + 0.37 * r, z - r), (x + s * 0.38 * r, y + 0.79 * r, z - 0.95 * r), r * 0.046, "blue", 2
            )
            for i in (1, 2):
                rod(
                    (x + s * 0.16 * i * r, y + (0.31 + 0.18 * i) * r, z - r),
                    (x + s * (0.16 * i + 0.2) * r, y + (0.34 + 0.18 * i) * r, z - 0.91 * r),
                    r * 0.06,
                    "blue",
                    3,
                )

    def cup(x, y, z, r, c="white", t=4):
        pot(x, y, z, [(0, r * 0.54), (0.6 * r, r * 0.94), (r, r), (r, 0.82 * r)], c, t, False)
        pot(x, y, z, [(0.89 * r, 0.83 * r), (0.97 * r, 0.83 * r)], "wood", 2)
        pot(x, y, z, [(0.45 * r, 0.89 * r), (0.57 * r, 0.95 * r)], "blue", 2, False)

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

    frame(150, 72, 89, "wood", 3, 13)
    for x in (-62, 62):
        box(x, 20, 45, 8, 8, 64, "dark", 4)
    box(0, 20, 45, 122, 9, 8, "wood", 3)
    tea(0, 72, 57, 28, "plaster", 4)
    for s in (-1, 1):
        cup(36 * s, 72, 25, 10)
        x = 96 * s
        box(x, 33, 38, 34, 7, 60, "wood", 4)
        for u in (-10, 10):
            for z in (16, 60):
                box(x + u, 0, z, 7, 34, 8, "dark", 4)
            box(x + u, 12, 38, 5, 5, 43, "wood", 3)
        box(x, 14, 16, 20, 4, 4, "wood", 2)
    finish(m, TALL, 134 / 106)
