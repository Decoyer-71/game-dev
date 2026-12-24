"""돌로 두른 연못. 물 위에 연잎이 떠 있다."""
import numpy as np

import kit

kit.RAMPS['pondwater'] = [(9, 42, 58), (14, 66, 82), (20, 94, 108), (38, 126, 134), (92, 176, 176), (176, 226, 220)]

TALL, SEED = 2.6, 259


def grow(g):
    m = g.model
    def ring(r0, r1, y0, y1, ramp, paint, count=28):
        for i in range(count):
            a, b = 6.2832 * i / count, 6.2832 * (i + 1) / count
            p = lambda t, r, y: (r * np.sin(t), y, 1.9 - r * np.cos(t))
            mid = (a + b) / 2
            out = (np.sin(mid), 0.0, -np.cos(mid)) if r0 == r1 else (0, 1, 0)
            m.quad([p(a, r0, y0), p(a, r1, y1), p(b, r1, y1), p(b, r0, y0)], out, ramp, paint)
    ring(1.95, 1.95, 0, 0.5, 'stone', kit.bricks(12, 20))
    ring(2.06, 2.06, 0.5, 0.62, 'white', kit.smoothstone())
    ring(2.06, 1.72, 0.62, 0.62, 'white', kit.smoothstone(3.4))
    ring(1.72, 1.72, 0.62, 0.40, 'stone', kit.smoothstone(1.6))
    for i in range(28):
        a, b = 6.2832 * i / 28, 6.2832 * (i + 1) / 28
        m.quad([(0, 0.42, 1.9), (1.73 * np.sin(a), 0.42, 1.9 - 1.73 * np.cos(a)), (1.73 * np.sin((a + b) / 2), 0.42, 1.9 - 1.73 * np.cos((a + b) / 2)), (1.73 * np.sin(b), 0.42, 1.9 - 1.73 * np.cos(b))], (0, 1, 0), 'pondwater', kit.strand(2.2))
    m.lathe(0, 1.9, [(0.42, 0.10), (0.66, 0.08), (0.7, 0.30), (0.78, 0.33), (0.80, 0.05)], 'white', kit.smoothstone(), 12)
    for i, (x, z, s) in enumerate(((-0.95, 1.4, 0.5), (0.95, 1.55, 0.5), (0.35, 0.85, 0.46), (-0.4, 0.75, 0.4), (-1.1, 2.4, 0.42), (0.9, 2.6, 0.42), (0.0, 2.9, 0.4))):
        g.leaf((x, 0.43, z), 'lotus', s, (0, 1, -0.3), which=i, face=(0, 0.6, -1), foot=True)
