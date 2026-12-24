import numpy as np
import kit
from houses.parts_rock import finish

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

    box(0, 0, 12, 75, 5, 10, "dark", 4)
    for x in (-34, 34):
        box(x, 0, 12, 9, 34, 10, "wood", 2)
        box(x, 0, 12, 12, 7, 16, "dark", 4)
        box(x, 13, 8, 13, 7, 9, "wood", 3)
    box(0, 8, 12, 66, 6, 6, "wood", kit.carved(kit.fret(4)))
    for s in (-1, 1):
        for side in (-1, 1):
            m.quad(
                [
                    (-0.34, 0.26 + s * 0.046, 0.055),
                    (-0.34, 0.26, 0.055 + side * 0.025),
                    (0.63, 0.26, 0.055 + side * 0.018),
                    (0.58, 0.26 + s * 0.035, 0.055),
                ],
                (0, s, side),
                "iron",
                kit.flat(5 if s > 0 else 4),
            )
    rod((-62, 26, 6), (-37, 26, 6), 3.6, "door", 3)
    for x in (-63, -36):
        rod((x - 2, 26, 6), (x + 2, 26, 6), 5, "gold", 4)
    box(-35, 16, 6, 6, 20, 10, "gold", 3)
    rod((-63, 25, 6), (-63, 4, 6), 0.8, "red", 3)
    ball(-63, 5, 6, 2.3, "gold", 4)
    pot(-63, -11, 6, [(0, 4), (13, 2), (15, 1)], "door", 4)
    finish(m, TALL, 69 / 27)
