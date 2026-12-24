import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.9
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

    def landscape(panel):
        def ink(rng, h, w):
            y, x = np.mgrid[:h, :w]
            u = (x / w + panel + 1) / 3
            tone = 2.3 + kit.smooth(rng, h, w, 7) * 0.6
            for k, (base, peak, slope) in enumerate(
                [(0.36, 0.54, 2.8), (0.58, 0.78, 2), (0.73, 0.13, 2.4), (0.93, 0.62, 1.1)]
            ):
                line = (
                    base
                    - 0.23
                    + np.minimum(0.25, np.abs(u - peak) * slope)
                    + 0.019 * np.sin(u * 53)
                    + rng.random((h, w)) * 0.021
                )
                delta = y / h - line
                rock = 11 + np.minimum(4, delta * 26) + np.sin(u * 105) * 0.7
                tone = np.where((delta >= 0) & (delta < 0.15) & (line < base - 0.01), rock, tone)
            for j in (6, 13, 21):
                tone[h - j : h - j + 1, j // 2 : w - j // 2] = 1
            return tone

        return ink

    for s in (-1, 0, 1):
        x = s * 66
        z = 21 - 9 * abs(s)
        a = 16 * s
        high = 163 - 9 * abs(s)
        box(x, 34, z, 68, high - 34, 4, "plaster|old", landscape(s), turn=a)
        for y in (12, 29, high, high + 9):
            box(x, y, z, 69, 5, 7, "dark", 4, turn=a)
        for k in (-1, 0, 1):
            box(x + k * 19, 16, z - k * 5.5 * s, 4, 14, 6, "dark", 4)
        box(x, high + 13, z, 30, 5, 6, "wood", 3, turn=a)
        for k in (-1, 1):
            box(x + k * 20, high + 9, z - k * 6 * s, 19, 5, 6, "dark", 4, -k * 25, a)
    for x, z in [(-99, 3), (-34, 21), (34, 21), (99, 3)]:
        box(x, 0, z, 9, 176, 10, "dark", 4)
        for y in (32, 124, 163):
            box(x, y, z, 10, 3, 11, "bronze", 4)
    finish(m, TALL, 127 / 122)
