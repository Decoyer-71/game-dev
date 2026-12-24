import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.6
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

    def puff(x, y, z, w, h, d, c, t, seam):
        # 둥근 사각 단면을 겹쳐 솜이 솔기 위아래로 부풀게 한다.
        def point(i, a, r):
            angle = i * np.pi / 12
            u, v = np.sin(angle), -np.cos(angle)
            k = r / (abs(u) ** 6 + abs(v) ** 6) ** (1 / 6)
            return (
                np.array(
                    (x + w * 0.5 * u * k, y + h * (a - 0.09 * abs(2 * u * v) ** 4 * r), z + d * 0.5 * v * k)
                )
                * 0.01
            )

        rings = [(0.04, 0.61), (0.18, 0.91), (0.46, 1), (0.54, 1), (0.84, 0.94), (0.96, 0.76), (1, 0.28)]
        for (a, r), (b, s) in zip(rings, rings[1:]):
            for i in range(24):
                p, q, v, u = point(i, a, r), point(i, b, s), point(i + 1, b, s), point(i + 1, a, r)
                m.quad(
                    [p, q, v, u],
                    np.cross(q - p, u - p),
                    seam if a == 0.46 else c,
                    kit.flat(4 if a == 0.46 else t if a > 0.5 else t - 1),
                )
        for i in range(0, 24, 2):
            m.quad(
                [point(i, 1, 0.28), point(i + 1, 1, 0.28), point(i + 2, 1, 0.28), point(i, 1, 0)],
                (0, 1, 0),
                c,
                kit.flat(t),
            )

    def paint(t):
        if callable(t):
            return t
        return lambda rng, h, w: kit.beam(rng, h, w, t, min(h, w) >= 4)

    for j in range(3):
        y = j * 14
        puff(0, y, 25, 54, 16, 48, "rose", 1, "gold")
        for s in (-1, 1):
            for z in (5, 45):
                x = s * 24
                rod((x, y + 8, z), (x + s * 3, y + 6, z), 1, "gold", 4)
                pot(x + s * 3, y - 1, z, [(0, 3), (5, 2), (6, 1), (7, 2), (9, 1)], "gold", 4)
    path([(-14, 43, 13), (-4, 44.4, 23), (9, 44, 30), (16, 43, 37)], 0.9, "dark", 3)
    for x, z in [(-10, 17), (0, 23), (10, 29), (-9, 32)]:
        rod((x, 44, z), (0, 44, 24), 0.55, "dark", 4)
        for k in range(5):
            a = k * 1.257
            ball(x + 3 * np.sin(a), 44, z + 3 * np.cos(a), 1.9, "plaster", 4)
        ball(x, 44.6, z, 1.6, "gold", 4)
    finish(m, TALL, 61 / 54)
