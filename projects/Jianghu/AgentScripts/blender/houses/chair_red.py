import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.3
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

    def pot(x, y, z, profile, c, t=3, cap=True):
        rings = [((y + a) * 0.01, r * 0.01) for a, r in profile]
        m.lathe(x * 0.01, z * 0.01, rings, c, paint(t), 16)
        if cap:
            h, r = rings[-1]
            m.coin((x * 0.01, h, z * 0.01), (0, 1, 0), r, c, paint(t), 16)

    c, t, metal, cloth = "night", 2, "gold", "red"
    frame(70, 50, 61, c, t, 8)
    for s in (-1, 1):
        box(s * 27, 12, 30, 5, 5, 47, c, t)
        box(s * 27, 46, 54, 8, 68, 8, c, t)
        box(s * 27, 0, 8, 9.6, 8, 9.6, metal, 4)
    box(0, 12, 8, 54, 5, 5, c, t)
    box(0, 50, 28, 57, 6, 47, cloth, 3)
    box(0, 56, 28, 52, 2, 42, cloth, 4)
    for s in (-1, 1):
        box(s * 28, 48, 9, 6, 24, 6, c, t)
        box(s * 28, 69, 30, 8, 6, 53, c, t)
        box(s * 28, 68, 7, 9, 8, 9, metal, 5)
        box(s * 27, 42, 6, 10, 10, 10, metal, 4)
    box(0, 54, 54, 46, 61, 6, c, 2)
    for s in (-1, 1):
        box(s * 19, 60, 50, 3, 51, 2, metal, 4)
        box(s * 29, 114, 54, 24, 7, 9, metal, 4, s * 21)
        ball(37 * s, 121, 54, 5, metal, 5)
        for y in (67, 87, 105):
            box(s * 6, y, 49, 17, 3, 3, metal, 4, s * 41)
            box(s * 8, y + 6, 49, 11, 3, 3, metal, 3, -s * 43)
        for x in (12, 20):
            box(s * x, 33, 5, 7, 5, 4, metal, 3)
    box(0, 58, 50, 39, 4, 2, metal, 4)
    box(0, 112, 54, 54, 8, 10, c, 3)
    for x in (-10, 0, 10):
        ball(x, 121 - abs(x) * 0.4, 54, 8, metal, 4)
    box(0, 38, 4, 46, 4, 4, metal, 4)
    finish(m, TALL, 44 / 71)
