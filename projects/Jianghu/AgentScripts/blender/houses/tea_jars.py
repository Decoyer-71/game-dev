import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.1
THRIFTY = False


def build(m):
    # 치수는 센티미터 단위로 잡는다.
    def pot(x, y, z, profile, c, t=3, cap=True):
        rings = [((y + a) * 0.01, r * 0.01) for a, r in profile]
        m.lathe(x * 0.01, z * 0.01, rings, c, paint(t), 16)
        if cap:
            h, r = rings[-1]
            m.coin((x * 0.01, h, z * 0.01), (0, 1, 0), r, c, paint(t), 16)

    def rod(p, q, r, c, t=3):
        m.log(np.array(p) * 0.01, np.array(q) * 0.01, r * 0.01, c, paint(t), 12)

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

    for x, z, r, c in [(0, 61, 31, "jade"), (-24, 22, 23, "teal"), (23, 21, 22, "green")]:
        h = 1.75 * r
        pot(
            x,
            0,
            z,
            [
                (0, 0.6 * r),
                (0.12 * h, 0.72 * r),
                (0.45 * h, r),
                (0.69 * h, 0.97 * r),
                (0.85 * h, 0.83 * r),
                (h, 0.55 * r),
            ],
            c,
            5 if not x else 2,
        )
        pot(x, h, z, [(0, 0.71 * r), (3, 0.7 * r), (6, 0.4 * r)], "bronze", 4)
        ball(x, h + 9, z, 5, "gold", 3)
        if x < 0:
            for u, v in [(-10, 14), (0, 20), (10, 28), (-8, 30), (7, 10)]:
                front = z - np.sqrt((r * (0.85 if v <= 14 else 0.99)) ** 2 - u * u)
                for j in range(5):
                    a = j * 1.257
                    ball(x + u + 3 * np.cos(a), v + 3 * np.sin(a), front, 1.8, "paper", 4)
                ball(x + u, v, front - 1, 1.8, "gold", 4)
        else:

            def leaf(u, v):
                radius = (
                    np.interp(v / h, [0, 0.12, 0.45, 0.69, 0.85, 1], [0.6, 0.72, 1, 0.97, 0.83, 0.55]) * r
                )
                return (x + u, v, z - np.sqrt(radius**2 - u * u))

            path([leaf(u, h * 0.55 + u * 0.58) for u in (-12, -6, 0, 6, 12)], 0.8, "jade", 1)
            for u in (-6, 0, 6):
                v = h * 0.55 + u * 0.58
                for s in (-1, 1):
                    rod(leaf(u, v), leaf(u + s * 5, v - 6), 1.3, "jade", 1)
    finish(m, TALL, 79 / 78)
