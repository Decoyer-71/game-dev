import numpy as np
import kit

TALL = 0.14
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

    def pot(x, y, z, profile, c, t=3, cap=True):
        rings = [((y + a) * 0.01, r * 0.01) for a, r in profile]
        m.lathe(x * 0.01, z * 0.01, rings, c, paint(t), 16)
        if cap:
            h, r = rings[-1]
            m.coin((x * 0.01, h, z * 0.01), (0, 1, 0), r, c, paint(t), 16)

    def weave(rng, h, w):
        y, x = np.mgrid[:h, :w]
        return 3.4 + ((x + y // 5) % 3 == 0) * 0.8 - (y % 5 == 0) * 1.4 + rng.random((h, w)) * 0.6

    box(0, 0, 47.5, 220, 2, 95, "straw", weave)
    for z in (2, 93):
        box(0, 1, z, 220, 2, 4, "old", 3)
    for x in (-106, -100, 100, 106):
        box(x, 2, 47.5, 2, 1, 90, "bronze", 2)
    puff(-78, 2, 45, 52, 10, 46, "slate", 3, "teal")
    for s in (-1, 1):
        rod((-78, 11, 45), (-78 + s * 19, 9, 45 + 16 * s), 2, "teal", 5)
        box(-78 + s * 6, 11, 45, 13, 3, 7, "teal", 4, turn=s * 30)
    ball(-78, 11, 45, 3, "slate", 4)
