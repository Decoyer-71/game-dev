import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.1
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

    c, t, metal, cloth = "onyx", 1, "iron", "rose"
    frame(70, 50, 61, c, t, 8)
    for s in (-1, 1):
        box(s * 27, 12, 30, 5, 5, 47, c, t)
        box(s * 27, 46, 54, 8, 41, 8, c, t)
        box(s * 27, 0, 8, 9.6, 8, 9.6, metal, 4)
    box(0, 12, 8, 54, 5, 5, c, t)
    box(0, 50, 28, 57, 6, 47, cloth, 1)
    box(0, 56, 28, 52, 2, 42, cloth, 2)
    for s in (-1, 1):
        box(s * 28, 48, 9, 6, 24, 6, c, t)
        box(s * 28, 69, 30, 8, 6, 53, c, t)
        box(s * 28, 68, 7, 9, 8, 9, metal, 5)
        box(s * 27, 42, 6, 10, 10, 10, metal, 4)
    for s in (-1, 1):
        box(s * 18, 88, 54, 39, 6, 9, c, 2, -s * 13)
        for x in (7, 16):
            box(s * x, 64, 54, 4, 23, 5, metal, 3, s * 15)
    box(0, 61, 54, 52, 6, 6, c, 2)
    box(0, 32, 8, 30, 5, 6, metal, 4)
    finish(m, TALL, 41 / 50)
