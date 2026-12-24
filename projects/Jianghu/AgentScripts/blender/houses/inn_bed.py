import numpy as np
import kit

TALL = 0.62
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

    def frame(w, h, d, c, t, leg, trim=None):
        box(0, h - leg * 0.76, d / 2, w, leg * 0.76, d, c, t)
        box(0, h - leg * 1.09, d / 2, w - 3, leg * 0.34, d - 3, trim or c, 3 if trim else t - 1)
        for s in (-1, 1):
            x = s * (w / 2 - leg)
            for z in (leg, d - leg):
                box(x, 0, z, leg, h - leg, d * 0.0 + leg, c, t)
                box(x, 0, z, leg + 1, leg * 0.5, leg + 1, c, t - 1)
                box(x - s * leg * 0.68, h - 1.84 * leg, z, leg * 1.24, leg * 0.72, leg * 0.69, c, t - 1)
                if trim:
                    box(x - s * leg * 0.75, h - 1.75 * leg, z - leg * 0.36, leg * 0.74, leg * 0.4, 1, trim, 4)
            box(x, h - 1.56 * leg, d / 2, leg * 0.8, leg * 0.52, d - leg * 2, c, t - 1)
        for z in (leg, d - leg):
            box(0, h - 1.55 * leg, z, w - leg * 2, leg * 0.5, leg * 0.75, c, t - 1)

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

    frame(230, 37, 110, "wood", 3, 12)
    for x in (-110, 110):
        box(x, 37, 55, 8, 17, 104, "dark", 4)
        box(x, 54, 55, 10, 4, 108, "wood", 4)
        for z in (6, 104):
            box(x, 37, z, 10, 25, 10, "wood", 3)
    puff(0, 36, 55, 214, 11, 105, "paper", 4, "straw")
    puff(-81, 45, 55, 40, 17, 77, "plaster", 4, "gold")
    puff(25, 45, 55, 162, 12, 106, "teal", 3, "jade")
    puff(-38, 54, 55, 29, 7, 102, "teal", 5, "paper")
    for x in (-48, -44, 82, 86):
        rod((x, 57 if x > 0 else 60, 14), (x, 57 if x > 0 else 60, 96), 1, "gold", 4)
