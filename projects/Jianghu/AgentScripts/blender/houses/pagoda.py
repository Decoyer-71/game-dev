"""소림사 돌탑 — 오층 육각. 층마다 연꽃을 새긴 감실이 있다."""
import numpy as np

import kit

TALL = 9.6


def niche(rng, h, w):
    """무지개 감실 안의 연꽃."""
    tone = kit.smoothstone(3.2)(rng, h, w)
    y, x = np.mgrid[0:h, 0:w]
    half, top = w * 0.33, h * 0.42
    inside = (np.abs(x - (w - 1) / 2) < half) & (y < h - 3) & ((y > top) | (np.hypot((x - (w - 1) / 2) / half, (y - top) / (top * 0.72)) < 1))
    rim = inside & ~(np.roll(inside, 2, 0) & np.roll(inside, -2, 1) & np.roll(inside, 2, 1))
    tone[inside], tone[rim] = 0.9, 4.6
    lotus = np.zeros((h, w))
    kit.put(lotus, kit.lotus(12, 20), int(h * 0.45), h - 4, int(w / 2 - half) + 2, int(w / 2 + half) - 2, 0)
    return np.where(lotus > 0, lotus, tone)


def build(m):
    middle, rock = 1.22, kit.smoothstone(3.0)
    m.prism(0, middle, 6, 1.36, 1.36, 0, 0.22, 'stone', kit.cracked(3.0, 1), True)
    m.prism(0, middle, 6, 1.24, 1.24, 0.22, 0.42, 'stone', rock, True)
    m.prism(0, middle, 6, 1.02, 1.02, 0.42, 1.10, 'stone', kit.carved(kit.lotus(16, 30), 2.8))
    m.prism(0, middle, 6, 1.08, 1.16, 1.10, 1.24, 'stone', rock, True)
    m.prism(0, middle, 6, 0.98, 0.92, 1.24, 1.44, 'stone', rock, True)
    y, body, eave = 1.44, 0.80, 1.34
    for k, tall in enumerate((1.22, 1.06, 1.02, 0.98, 0.94)):
        m.prism(0, middle, 6, body, body * 0.97, y, y + tall, 'stone', niche)
        for r, a, b in ((1.05, 0.02, 0.10), (1.14, 0.10, 0.19)):
            m.prism(0, middle, 6, body * r, body * r + 0.06, y + tall - 0.20 + a, y + tall - 0.20 + b, 'stone', rock)
        y += tall
        m.stone_eave(0, middle, 6, body * 1.15, eave, body * 0.86, y, 0.36, 'stone', 6)
        y += 0.34
        m.prism(0, middle, 6, body * 0.92, body * 0.96, y - 0.06, y + 0.10, 'stone', rock, True)
        y += 0.10
        body, eave = body * 0.925, eave - 0.075
    m.lathe(0, middle, [(y, .34), (y + .12, .36), (y + .16, .24), (y + .26, .32), (y + .44, .36), (y + .62, .30), (y + .70, .16), (y + .78, .22), (y + .90, .24), (y + 1.02, .18), (y + 1.06, .12), (y + 1.14, .17), (y + 1.26, .16), (y + 1.34, .09), (y + 1.56, .05), (y + 1.86, .003)],
            'stone', lambda r, h, w: kit.lacquer(r, h, w) + 0.5, 10)
