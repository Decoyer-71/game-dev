import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.6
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

    for i in range(3):
        y = i * 14
        x = i * 1.6
        box(x, y, 26, 52, 2, 52, "slate", 1)
        box(x, y + 2, 26, 50, 9, 49, "plaster", 2)
        box(x, y + 11, 26, 52, 3, 52, "blue", 1)
        box(x - 23, y, 26, 7, 14.25, 52.6, "slate", 2)
        box(x - 18, y, 26, 1, 14.5, 53, "paper", 2)
        for z in range(4, 52, 9):
            box(x - 22, y + 14.25, z, 9, 0.7, 1, "paper", 3)
    finish(m, TALL, 49 / 52)
