import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.8
THRIFTY = False


def build(m):
    # 치수는 센티미터 단위로 잡는다.
    def rod(p, q, r, c, t=3):
        m.log(np.array(p) * 0.01, np.array(q) * 0.01, r * 0.01, c, paint(t), 12)

    def puff(x, y, z, w, h, d, c, t, seam):
        # 둥근 사각 단면을 겹쳐 솜이 솔기 위아래로 부풀게 한다.
        def point(i, a, r):
            angle = i * np.pi / 12
            u, v = np.sin(angle), -np.cos(angle)
            k = r / (abs(u) ** 6 + abs(v) ** 6) ** (1 / 6)
            return (
                np.array(
                    (
                        x + w * 0.5 * u * k,
                        y + h * (a - 0.09 * abs(2 * u * v) ** 4 * max(0, r - 0.5) * 2),
                        z + d * 0.5 * v * k,
                    )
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
        x = [0, -2, 1][j]
        y = 18 * j
        puff(x, y, 32, 78, 22, 62, "old", 5, "bronze")
        for i in range(-6, 7):
            z = 1 + 3 * (i / 6) ** 6
            rod((x + i * 5, y + 9, z), (x + i * 5 + 1, y + 12, z), 0.6, "old", 2)
    finish(m, TALL, 55 / 52)
