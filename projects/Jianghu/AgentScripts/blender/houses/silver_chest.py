import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.9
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

    def ball(x, y, z, r, c, t=3):
        pot(
            x,
            y - r,
            z,
            [(r * a, r * b) for a, b in [(0, 0.25), (0.3, 0.73), (0.8, 1), (1.2, 1), (1.7, 0.73), (2, 0.25)]],
            c,
            t,
        )

    def boards(rng, h, w):
        return kit.planks(rng, h, w, 6, 2.6)

    box(0, 0, 26, 72, 6, 48, "dark", 3)
    for z in (3, 49):
        box(0, 4, z, 70, 29, 5, "wood", boards)
        for y in (3, 29):
            box(0, y, z, 72, 5, 7, "bronze", 4)
    for s in (-1, 1):
        box(s * 33, 5, 26, 5, 28, 43, "wood", boards)
        box(s * 31, 1, 26, 9, 30, 52, "bronze", 3)
        for y in (1, 24):
            box(s * 31, y, 3, 11, 10.6, 9, "gold", 4)
            ball(s * 31, y + 5, -1, 1.4, "bronze", 2)
    box(0, 18, 0, 15, 14, 5, "gold", 4)
    ball(0, 26, -3, 2, "bronze", 1)
    box(0, 32, 55, 69, 33, 6, "dark", 2, turn=0)
    for s in (-1, 1):
        box(s * 31, 33, 54, 7, 34, 10, "bronze", 4)
    box(0, 62, 55, 71, 6, 11, "wood", 3)
    box(0, 61, 49, 12, 9, 5, "gold", 4)
    box(0, 21, 26, 57, 4, 41, "dark", 2)
    for x, y, z in [
        (-19, 26, 15),
        (0, 26, 15),
        (19, 26, 15),
        (-18, 26, 36),
        (0, 26, 36),
        (18, 26, 36),
        (-10, 36, 26),
        (10, 36, 26),
        (0, 46, 30),
    ]:
        pot(x, y, z, [(0, 5), (3, 8), (7, 9), (7, 6)], "white", 3)
        ball(x, y + 6, z, 5, "white", 5)
        for s in (-1, 1):
            box(x + 7 * s, y + 5, z, 6, 4, 9, "white", 4, 35 * s)
    finish(m, TALL, 52 / 61)
