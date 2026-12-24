import numpy as np
import kit

TALL = 0.55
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

    def boards(rng, h, w):
        return kit.planks(rng, h, w, 5, 3.3)

    box(0, 1, 28, 56, 53, 51, "wood", boards)
    for s in (-1, 1):
        for y in (0, 47):
            box(s * 27, y, 30, 6, 8, 48, "log", 3)
        for z in (4, 52):
            box(s * 26, 1, z, 7, 52, 6, "log", 3)
            for y in (5, 50):
                rod((s * 26, y, z - 5), (s * 26, y, z), 1.5, "iron", 4)
    for y in (0, 47):
        box(0, y, 2, 60, 8, 5, "log", 3)
    box(0, 24, 1, 54, 6, 2, "log", 3, 40)
