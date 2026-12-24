"""산채 앞 — 깎아 세운 말뚝 둘을 밧줄로 묶고 붉은 천을 맸다."""
import numpy as np

import kit
from houses.parts_near import DUSK, FINE, Near

TALL, SEED, FIT = 3.6 * FINE, 21, False


def grow(g):
    n = Near(g, 166, 3.6, 0.4)
    for low, neck, tip, r, z in (((22, 206), (74, 40), (90, 0), 17, 0), ((56, 206), (104, 84), (117, 50), 13, -8)):
        n.limb([(*low, z, r), ((low[0] + neck[0]) / 2, (low[1] + neck[1]) / 2, z, r * 0.95), (*neck, z, r * 0.92)], 'mat_barkoak', 260, knots=0.10, blunt=True)
        n.limb([(*neck, z, r * 0.95), ((neck[0] + tip[0]) / 2, (neck[1] + tip[1]) / 2, z, r * 0.5), (*tip, z, r * 0.06)], 'mat_earth', 90, knots=0.03, blunt=True, tint=1.3)
    for v, slope in ((118, 6), (127, 5), (136, 7), (145, 5)):
        ring = [(50 + (150 - v) * 0.32 + 37 * np.sin(a), v + slope * np.sin(a), -4 - 24 * np.cos(a)) for a in np.linspace(0, 2 * np.pi, 21)]
        for i, (p, q) in enumerate(zip(ring, ring[1:])):
            n.m.log(n.at(*p), n.at(*q), 4.6 * n.unit, 'straw', kit.flat(2 + i % 2 * 1.2), 6, False)
    n.ball(76, 134, 9, 'red', -28)
    for drop, long in ((0, 46), (16, 34)):
        n.m.drape(lambda u, v: n.at(78 + u * long, 128 + drop + 26 * u - 6 + (1 - v) * (10 + 22 * u) + 6 * np.sin(u * 7), -30 + 8 * np.sin(u * 6 + v)), 6, 3, 38 * n.unit, 22 * n.unit, 'red', kit.folds(4, 3.2, 1.6))
