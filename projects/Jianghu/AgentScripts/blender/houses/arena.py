"""낙양 비무대 — 붉은 융단을 깐 낮은 나무 단. 윗면은 평평하다(사람이 그 위에 선다)."""
import numpy as np

import kit

TALL = 3.0
TOP, DEEP, HALF = 0.5775, 4.86, 2.135              # 옛 모양의 윗면과 같은 자리


def carpet(rng, h, w):
    tone = 1.9 + (rng.random((h, w)) - 0.5) * 0.5 + (np.arange(h) % 3 == 0)[:, None] * 0.35 + (kit.smooth(rng, h, w, 24) - 0.5) * 0.5
    edge = 7
    for k, shade in ((0, 14.2), (1, 13.2), (2, 11.8)):
        i = edge + k
        tone[i, i:w - i] = tone[h - 1 - i, i:w - i] = shade
        tone[i:h - i, i] = tone[i:h - i, w - 1 - i] = shade
    mark = np.kron(kit.fret(1)[:, :8], np.ones((2, 2)))
    for y, x, a in ((edge, edge, mark), (edge, w - edge - 16, mark[:, ::-1]), (h - edge - 16, edge, mark[::-1]), (h - edge - 16, w - edge - 16, mark[::-1, ::-1])):
        spot = tone[y:y + 16, x:x + 16]
        spot[a > 0] = 13.6
    tone[:2] = tone[-2:] = tone[:, :2] = tone[:, -2:] = 0.8
    return tone


def build(m):
    m.quad([(-HALF, TOP, 0), (-HALF, TOP, DEEP), (HALF, TOP, DEEP), (HALF, TOP, 0)], (0, 1, 0), 'red|gold', carpet)
    even = lambda r, h, w: kit.beam(r, h, w, 2.8)
    m.box(-HALF, HALF, TOP - 0.11, TOP - 0.004, 0.0, DEEP, 'wood', even, 'bdt')
    m.box(-HALF + 0.06, HALF - 0.06, 0.08, TOP - 0.11, 0.09, DEEP - 0.05, 'dark', lambda r, h, w: kit.planks(r, h, w, 16, 2.4), 'bdt')
    m.box(-HALF, HALF, 0, 0.09, 0.02, 0.16, 'wood', even, 'bd')
    for sign in (-1, 1):
        m.box(*sorted((sign * (HALF - 0.14), sign * HALF)), 0, 0.09, 0.16, DEEP, 'wood', even, 'bd')
    spots = (-HALF + 0.13, -0.86, 0.86, HALF - 0.13)
    for x in spots:
        m.box(x - 0.13, x + 0.13, 0, TOP - 0.11, -0.02, 0.12, 'wood', even, 'bdt')
        m.box(x - 0.16, x + 0.16, TOP - 0.20, TOP - 0.10, -0.04, 0.12, 'wood', even, 'bd')
    flower = kit.cloud(9, 34)
    for a, b in zip(spots, spots[1:]):
        c, half = (a + b) / 2, min(0.42, (b - a) / 2 - 0.2)

        def gilt(rng, h, w):
            tone = kit.planks(rng, h, w, 40, 2.0)
            kit.put(tone, flower, 1, h - 1, 1, w - 1, 10)
            return tone
        m.quad([(c - half, .13, .08), (c - half, .42, .08), (c + half, .42, .08), (c + half, .13, .08)], (0, 0, -1), 'dark|gold', gilt)
    for sign in (-1, 1):
        for z in (0.12, 1.65, 3.2, DEEP - 0.12):
            m.box(*sorted((sign * (HALF - 0.12), sign * (HALF + 0.02))), 0, TOP - 0.11, z - 0.12, z + 0.12, 'wood', even, 'bdt')
