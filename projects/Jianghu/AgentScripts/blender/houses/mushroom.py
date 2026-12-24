"""송이 버섯 — 이끼 낀 돌 틈에 다섯 송이."""
import numpy as np

import kit

TALL, SEED, FIT = 0.6, 255, False


def gill(rng, h, w):
    return 1.6 + 1.2 * (np.arange(w)[None] % 3 > 0) + np.zeros((h, 1))


def cap(rng, h, w):
    tone = 3.2 + (kit.smooth(rng, h, w, 4) - 0.5) * 2.2
    tone[:1] += 1.0
    return tone


def grow(g):
    m = g.model
    for x, z, tall, r, lean in ((-0.05, 0.10, 0.50, 0.170, 0.02), (0.17, 0.16, 0.40, 0.125, 0.04), (-0.22, 0.04, 0.27, 0.095, -0.03), (0.13, -0.04, 0.24, 0.090, 0.02), (0.00, -0.08, 0.15, 0.062, 0.0)):
        neck = tall - r * 0.62
        m.lathe(x, z, [(0, r * 0.42), (neck * 0.5, r * 0.32), (neck, r * 0.36)], 'white', kit.strand(3.6), 8)
        m.lathe(x + lean * 0.3, z, [(neck + 0.005, r * 0.36), (neck - r * 0.04, r * 0.96)], 'plaster', gill, 12)
        m.lathe(x + lean * 0.3, z, [(neck - r * 0.04, r * 0.96), (neck + r * 0.10, r), (neck + r * 0.34, r * 0.82), (neck + r * 0.54, r * 0.48), (neck + r * 0.62, 0.002)], 'log', cap, 12)
    for x, z, w, h, seed in ((-0.24, 0.20, 0.26, 0.15, 3), (0.26, 0.10, 0.22, 0.12, 4), (0.05, 0.26, 0.30, 0.13, 5)):
        g.rock((x, 0, z), (w, h, 0.20), 'mat_rock', cuts=9, budget=60, moss=0.7, seed=seed)
    for x, z, tall in ((-0.31, 0.05, 0.22), (0.30, 0.0, 0.20), (0.07, 0.20, 0.30), (-0.12, -0.10, 0.13), (0.22, -0.12, 0.12)):
        g.leaf((x, 0, z), 'tuft_grass', tall, (0, 0.8, -0.6), face=(g.rng.uniform(-0.3, 0.3), 0.1, -1), foot=True)
