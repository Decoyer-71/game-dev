"""낙수나루 강가의 정자 — 네모난 지붕에 구리 꼭지, 붉은 기둥과 난간."""
import math

import kit

TALL = 4.6


def build(m):
    z0, z1, half = 0.28, 2.62, 1.32
    middle = (z0 + z1) / 2
    m.box(-1.52, 1.52, 0, 0.10, z0 - 0.24, z1 + 0.2, 'stone', kit.smoothstone(2.6), 'bd')
    m.box(-1.44, 1.44, 0.10, 0.24, z0 - 0.16, z1 + 0.14, 'wood', lambda r, h, w: kit.planks(r, h, w, 10, 2.6, h < 12))
    for x in (-half, half):
        for z in (z0, z1):
            m.lathe(x, z, [(0.0, .25), (0.26, .25), (0.36, .19)], 'stone', kit.smoothstone(3.2, False), 9)
            m.pillar(x, z, 0.34, 2.86, 0.135, 'red', None, None)
    rail = dict(tall=0.50, wood='red', slat='red')
    m.rail(-half + 0.1, -0.52, 0.24, z0, posts=2, **rail)
    m.rail(0.52, half - 0.1, 0.24, z0, posts=2, **rail)
    m.rail(-half + 0.1, half - 0.1, 0.24, z1, posts=4, **rail)
    for sign in (-1, 1):
        m.rail(z0 + 0.1, z1 - 0.1, 0.24, sign * half, posts=4, across=False, **rail)
        m.box(*sorted((sign * (half - 0.32), sign * (half - 0.08))), 0.62, 0.70, z0 + 0.2, z1 - 0.2, 'wood', kit.beam)        # 걸터앉는 널
    for z in (z0, z1):
        m.box(-half, half, 2.52, 2.70, z - 0.08, z + 0.08, 'red', kit.beam)
        for sign in (-1, 1):
            m.brace(sign * (half - 0.13), 2.52, z, -sign, 0.42, 0.34, 'red', 0.04, 5)
    for x in (-half, half):
        m.box(x - 0.08, x + 0.08, 2.52, 2.70, z0, z1, 'red', kit.beam)
    y = m.many_roof(0, middle, 4, 1.72 * math.sqrt(2), 0.16, 2.80, 0.98, 0.42, 'teal', 'teal', 'gold', 0.27, 0.29, 0.088, 'red', (0.09, 0.15))
    m.lathe(0, middle, [(y - 0.12, .30), (y + 0.06, .30), (y + 0.10, .20), (y + 0.18, .24), (y + 0.26, .22), (y + 0.30, .13)], 'bronze', kit.lacquer, 10)
    m.ball(0, y + 0.45, middle, 0.18, 'bronze', lambda r, h, w: kit.lacquer(r, h, w) + 0.5, 10)
