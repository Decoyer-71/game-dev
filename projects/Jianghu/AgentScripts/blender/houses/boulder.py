"""청석 — 깊은 사선 균열 사이로 이끼가 흘러내린다."""
import numpy as np

import kit
from houses.rock import chip, crown, facet, finish, grain

TALL = 2.4
THRIFTY = False
BLUE = 'boulder_blue|rock_moss'
kit.RAMPS['boulder_blue'] = [(17, 15, 39), (36, 49, 77), (53, 66, 99),
                             (71, 85, 119), (106, 120, 152), (142, 154, 184)]


def trail(m, surface, x, y, width, length, bend):
    # 바위 앞면의 깊이를 찾아 갈라진 결에 붙여 늘어뜨린다.
    last = None
    for t in (0, .27, .54, .79, 1):
        a = x + bend * t + .027 * np.sin(7*t)
        b = y - length * t
        r = width * (1 - .94*t)
        pair = []
        for col in (a-r, a+r):
            hits = []
            for p, q, s in surface:
                uv = np.linalg.solve(np.array([q[:2], s[:2]]).T, [col, b] - p[:2])
                if min(uv) >= -1e-6 and sum(uv) <= 1.000001:
                    hits.append(p[2] + uv @ [q[2], s[2]])
            if not hits:
                return
            pair.append((col, b, min(hits) - .014))
        if last:
            facet(m, [pair[0], last[0], last[1], pair[1]], 'rock_moss',
                  lambda rng, h, w: kit.smooth(rng, h, w, 3)*2 + 2 - (np.arange(w) == w-1)*1.5)
        last = pair


def fringe(base, side):
    def paint(rng, h, w):
        tone = grain(base, .24, True, True)(rng, h, w)
        y, x = np.mgrid[:h, :w]
        patch = kit.smooth(rng, h, w, 4)
        fall = .12 + .26 * patch + .27 * np.maximum(0, 1-abs(x/w-side)*3)
        return np.where(y / h < fall, 12 + 2*patch - y/h, tone)
    return paint


def build(m):
    # 비스듬히 갈라진 두 단
    rings = [
        [(-1.45, 0, .42), (-1.01, 0, .08), (-.58, 0, .18), (.67, 0, .02),
         (1.47, 0, .2), (1.4, 0, 1.15), (.53, 0, 1.75), (-1.3, 0, 1.46)],
        [(-1.42, .62, .45), (-.99, .57, .12), (-.68, .42, .32), (.77, .76, .31),
         (1.36, .91, .42), (1.27, .84, 1.14), (.42, 1.14, 1.8), (-1.39, .76, 1.34)],
        [(-1.3, .84, .56), (-.94, .74, .29), (-.49, .54, .25), (.98, 1.01, .33),
         (1.31, 1.1, .56), (1.04, 1.24, 1.29), (.5, 1.63, 1.79), (-1.09, 1.11, 1.41)],
        [(-1.06, 1.17, .74), (-.63, 1.28, .59), (-.35, 1.12, .65), (.59, 1.52, .66),
         (.92, 1.53, .9), (.7, 1.84, 1.37), (.36, 1.9, 1.44), (-.79, 1.46, 1.21)]]
    for k, (low, high) in enumerate(zip(rings, rings[1:])):
        for i in range(-1, 7):
            base = [2.3, 1.3, 3.8, 2.2, 1.4, 2, 3, 2][i] + (k - 1) * .52
            facet(m, [low[i], high[i], high[i+1], low[i+1]], BLUE,
                  fringe(base, 1 if i == 0 else 0) if k == 2 and i in (0, 1) else
                  grain(base, .26 if k == 2 else 0, i in (0, 2, 3), True))
    crown(m, rings[-1], BLUE, grain(4.1, .57, True))
    chip(m, -1.17, .62, .01, 1.04, .76, .91, BLUE, .54, .17)
    chip(m, 1.16, .31, .01, .98, .82, .62, BLUE, .67, -.12)
    chip(m, -.31, .31, .004, .54, .98, .59, BLUE, .14, .25)
    chip(m, -1.17, .12, .003, .26, .62, .32, BLUE, .75)
    surface = []
    for (a, b, c, d), *_ in m.faces:
        for q, s in [(b-a, c-a), (c-a, d-a)]:
            if abs(np.cross(q, s)[2]) > 1e-6:
                surface.append((a, q, s))
    for x, y, span in [(-.63, 1.39, .85), (.98, .94, .62), (.19, 1.44, .45)]:
        for i in (-1, 0, 1):
            trail(m, surface, x+i*.105, y-.04*i, m.rng.uniform(.042, .083),
                  span*m.rng.uniform(.59, 1.1), i*.16-.085)
    finish(m, TALL, 90 / 67)

