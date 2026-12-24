"""운대암의 작은 부도 — 세 겹 옥개를 얹은 돌탑."""
import numpy as np

import kit

TALL = 1.6


def hollow(rng, h, w):
    tone = kit.smoothstone(3.0, False)(rng, h, w)
    y, x = np.mgrid[0:h, 0:w]
    inside = (np.abs(x - (w - 1) / 2) < w * 0.24) & (y > h * 0.28) & (y < h - 1)
    tone[inside] = 0.4
    tone[:, 0] = 4.2
    return tone


def build(m):
    middle, rock = 0.33, kit.smoothstone(3.0)
    m.prism(0, middle, 6, 0.37, 0.37, 0, 0.09, 'stone', rock, True)
    m.prism(0, middle, 6, 0.30, 0.30, 0.09, 0.36, 'stone', kit.carved(kit.cloud(9, 16), 2.6))
    m.prism(0, middle, 6, 0.33, 0.34, 0.36, 0.42, 'stone', rock, True)
    y, r, eave = 0.42, 0.215, 0.37
    for tall in (0.25, 0.22, 0.20):
        m.prism(0, middle, 6, r, r * 0.96, y, y + tall, 'stone', hollow)
        y += tall
        m.stone_eave(0, middle, 6, r + 0.02, eave, r * 0.95, y - 0.01, 0.13, 'stone')
        y += 0.115
        r, eave = r * 0.86, eave * 0.88
    m.lathe(0, middle, [(y, .12), (y + .03, .12), (y + .05, .06), (y + .09, .085), (y + .15, .09), (y + .20, .05), (y + .25, .003)], 'stone', kit.lacquer, 8)
