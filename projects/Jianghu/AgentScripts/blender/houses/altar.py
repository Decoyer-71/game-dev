"""북망산 제단 — 지전이 흩어진 푸른 돌상. 윗면의 높이는 옛 모양과 같다."""
import math

import kit

TALL = 1.8
TOP, DEEP, HALF = 1.26, 1.40, 1.46


def money(rng, h, w):
    tone = 3.0 + (rng.random((h, w)) - 0.5) * 0.6
    tone[0] = tone[:, 0] = tone[-1] = tone[:, -1] = 1.4
    a, b = max(1, h // 7), max(1, w // 7)
    tone[h // 2 - a:h // 2 + a, w // 2 - b:w // 2 + b] = 0
    return tone


def build(m):
    m.box(-HALF, HALF, TOP - 0.20, TOP, 0, DEEP, 'tomb', kit.carved(kit.plum(3) * 0, 3.4))
    m.box(-HALF + 0.12, HALF - 0.12, TOP - 0.28, TOP - 0.20, 0.08, DEEP - 0.08, 'tomb', kit.smoothstone(2.2), 'b')
    m.box(-HALF + 0.20, HALF - 0.20, 0.36, TOP - 0.28, 0.16, DEEP - 0.12, 'tomb', kit.carved(kit.fret(5)[:, :-1], 2.2), 'bd')
    m.box(-HALF + 0.16, HALF - 0.16, 0.24, 0.38, 0.145, DEEP - 0.10, 'tomb', kit.smoothstone(2.8), 'b')
    for x in (-HALF + 0.24, HALF - 0.24):
        for z in (0.16, DEEP - 0.3):
            m.box(x - 0.16, x + 0.16, 0.16, TOP - 0.28, z - 0.04, z + 0.24, 'tomb', kit.smoothstone(3.0), 'bd')
            m.box(x - 0.24, x + 0.24, 0, 0.18, z - 0.12, z + 0.30, 'tomb', kit.smoothstone(3.0), 'b')
    for k, (x, z, turn, ramp) in enumerate(((-1.05, 0.42, 10, 'paper'), (-0.72, 0.95, 24, 'paper'), (-0.58, 1.08, -14, 'gold'), (-0.32, 0.66, 38, 'paper'), (-0.22, 0.34, 18, 'paper'), (-0.70, 0.16, 6, 'paper'),
                                            (0.42, 0.92, -20, 'paper'), (0.72, 1.10, 8, 'paper'), (0.95, 0.62, 30, 'gold'), (0.68, 0.36, -16, 'gold'), (1.02, 0.20, 12, 'paper'))):
        a, r = math.radians(turn), 0.19
        spots = [(x + r * (p * math.cos(a) - q * math.sin(a)), TOP + 0.012 + 0.004 * k, z + r * (p * math.sin(a) + q * math.cos(a))) for p, q in ((-1, -1), (-1, 1), (1, 1), (1, -1))]
        m.quad(spots, (0, 1, 0), ramp, money)
    for x, ramp in ((-0.70, 'paper'), (1.00, 'paper')):                                    # 모서리에 걸쳐 늘어진 것
        m.quad([(x - .18, TOP - .24, -.015), (x - .17, TOP + .02, -.015), (x + .19, TOP + .02, -.015), (x + .17, TOP - .24, -.015)], (0, 0, -1), ramp, money)
