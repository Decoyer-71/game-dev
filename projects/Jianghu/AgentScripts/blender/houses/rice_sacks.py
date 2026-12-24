import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1
THRIFTY = False


def build(m):
    # 치수는 센티미터 단위로 잡는다.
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

    def paint(t):
        if callable(t):
            return t
        return lambda rng, h, w: kit.beam(rng, h, w, t, min(h, w) >= 4)

    def rod(p, q, r, c, t=3):
        m.log(np.array(p) * 0.01, np.array(q) * 0.01, r * 0.01, c, paint(t), 12)

    for x, y, z, r in [(-20, 0, 22, 20), (19, 0, 19, 19), (0, 0, 55, 24)]:
        h = r * 1.57
        pot(
            x,
            y,
            z,
            [
                (0, 0.87 * r),
                (5, r),
                (h * 0.55, 0.94 * r),
                (h, 0.65 * r),
                (h + 4, 0.68 * r),
                (h + 10, 0.85 * r),
                (h + 11, 0.7 * r),
            ],
            "straw",
            kit.folds(9, 3.8, 1),
        )
        pot(x, h, z, [(0, 0.72 * r), (4, 0.73 * r)], "straw", kit.knurl, False)
        for s in (-1, 1):
            path(
                [
                    (x, h + 2, z - 0.76 * r),
                    (x + s * 8, h + 5, z - 0.79 * r),
                    (x + s * 7, h - 2, z - 0.81 * r),
                    (x, h + 2, z - 0.76 * r),
                    (x + 4 * s, h - 9, z - 0.89 * r),
                ],
                1.4,
                "paper",
                2,
            )
        for i in range(22):
            a = i * 2.4
            u = np.sqrt(i / 22) * 0.62 * r
            ball(x + u * np.sin(a), h + 14 - 4 * i / 22, z + u * np.cos(a), 2.6, "straw", 4 + i % 2)
    finish(m, TALL, 72 / 62)
