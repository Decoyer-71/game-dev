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

    def rod(p, q, r, c, t=3):
        m.log(np.array(p) * 0.01, np.array(q) * 0.01, r * 0.01, c, paint(t), 12)

    for s in (-1, 1):
        box(s * 54, 0, 22, 8, 111, 42, "wood", 2)
        for y in (10, 102):
            box(s * 54, y, 21, 11, 10, 45, "wood", 3)
    box(0, 10, 41, 106, 96, 4, "dark", 2)
    for y in (10, 54, 103):
        box(0, y, 21, 106, 6, 43, "wood", 3)
    for x, y, n in [(-44, 16 + 44, 7), (0, 16, 5)]:
        for j in range(n):
            a = x + 9 * j
            h = 33 + (3 * j % 5)
            box(a, y, 22, 8.7, h, 26, ["slate", "blue", "door", "red", "jade"][j % 5], 2)
            box(a, y + h - 16, 8.5, 4, 12, 1, "paper", 4)
            box(a, y + h - 4, 8.3, 7, 1, 1, "gold", 4)
    for j in range(3):
        box(-28, 16 + j * 12, 20, 34, 11, 24, "paper", 3)
        box(-28, 16 + j * 12, 20, 4, 11.4, 25, "door", 3)
    for x, y in [(23, 67), (38, 67), (31, 80)]:
        rod((x, y, 8), (x, y, 34), 7.4, "paper", 3)
        rod((x, y, 7), (x, y, 9), 3.5, "wood", 3)
    finish(m, TALL, 58 / 53)
