import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.5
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

    def rod(p, q, r, c, t=3):
        m.log(np.array(p) * 0.01, np.array(q) * 0.01, r * 0.01, c, paint(t), 12)

    frame(40, 56, 36, "wood", 3, 7, "gold")
    box(0, 7, 17, 31, 5, 6, "wood", 3)
    pot(
        0,
        56,
        18,
        [(0, 9), (4, 11), (14, 15), (19, 14), (26, 6), (31, 6), (33, 8), (34, 8), (34, 5)],
        "white",
        4,
        False,
    )
    for x in (-6, 0, 5):
        box(x, 66 + x, 3.6, 4, 7, 2, "blue", 2, -36)
    for branch in [
        [(0, 86), (-3, 110), (18, 133), (29, 146)],
        [(-2, 103), (-20, 115), (-28, 114)],
        [(-4, 111), (10, 118), (31, 117), (41, 125)],
        [(6, 119), (-7, 135), (-19, 137)],
        [(-7, 135), (-6, 146)],
    ]:
        points = [(x, y, 18 + x * 0.1) for x, y in branch]
        path(points, 1.5, "dark", 3)
        for x, y, z in points[1:]:
            for j in range(5):
                a = j * 1.257
                ball(x + 3 * np.cos(a), y + 3 * np.sin(a), z - 2, 2.1, "red", 3 + j % 2)
            ball(x, y, z - 3, 1.55, "gold", 5)
    finish(m, TALL, 48 / 81)
