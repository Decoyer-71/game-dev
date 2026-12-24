import numpy as np
import kit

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

    def pot(x, y, z, profile, c, t=3, cap=True):
        rings = [((y + a) * 0.01, r * 0.01) for a, r in profile]
        m.lathe(x * 0.01, z * 0.01, rings, c, paint(t), 16)
        if cap:
            h, r = rings[-1]
            m.coin((x * 0.01, h, z * 0.01), (0, 1, 0), r, c, paint(t), 16)

    def rod(p, q, r, c, t=3):
        m.log(np.array(p) * 0.01, np.array(q) * 0.01, r * 0.01, c, paint(t), 12)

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

    frame(150, 72, 89, "wood", 3, 13)
    for x in (-62, 62):
        box(x, 20, 45, 8, 8, 64, "dark", 4)
    box(0, 20, 45, 122, 9, 8, "wood", 3)
    for x in (-51, 51):
        cup(x, 72, 26, 13)
        pot(x, 84, 26, [(0, 11), (5, 9), (7, 4)], "white", 5)
        cup(x, 72, 62, 16, "teal", 4)
        for i in range(3):
            ball(x - 6 + 6 * i, 87, 62 + i % 2 * 4, 2, "green", 4)
        for d in (0, 3):
            rod((x - 15, 73, 6 + d), (x + 15, 73, 6 + d), 0.8, "dark", 4)
    for z in (23, 64):
        pot(0, 72, z, [(0, 13), (4, 20), (5, 20), (5, 17)], "white", 4)
    for x, z in [(0, 64), (-10, 59), (10, 59), (0, 74)]:
        pot(x, 77, z, [(0, 5), (3, 7), (7, 6), (11, 2)], "paper", 5)
        for a in range(5):
            u, v = np.cos(a * 1.257), np.sin(a * 1.257)
            rod((x + u * 6, 83, z + v * 6), (x + u, 88, z + v), 0.8, "paper", 3)
    rod((-12, 82, 23), (11, 82, 23), 5, "iron", 4)
    ball(-10, 82, 23, 5, "teal", 3)
    ball(-12, 85, 20, 1.4, "night", 1)
    for s in (-1, 1):
        box(13, 80, 23 + s * 3, 10, 2, 5, "iron", 3, turn=-s * 30)
    for x in (-5, 0, 5):
        rod((x, 86, 20), (x + 2, 86, 26), 1, "green", 4)
