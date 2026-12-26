"""처마 밑에 길게 쌓은 장작. 위에 눈이 앉았다."""
import numpy as np

import kit
from houses.firewood import endgrain

TALL, SEED = 1.3, 7
RATIO, FIT = 2.0, False


def grow(g):
    m = g.model
    for x in (-1.22, 1.22):
        for z in (.10, .62):
            m.log((x, 0, z), (x, 1.12, z), .045, 'old', kit.pole, 6)
    rng = np.random.default_rng(5)
    for row in range(5):
        for i in range(11 - row % 2):
            r = rng.uniform(.098, .112)
            x, y = -1.08 + .216 * (i + .5 * (row % 2)), .11 + row * .19
            z = rng.uniform(0, .06)
            m.log((x, y, z), (x, y, .72), r, ('wood', 'old', 'log')[rng.integers(3)], kit.pole, 7, False)
            m.coin((x, y, z), (0, 0, -1), r, 'straw', endgrain, 8)
    for i, (x, w, h) in enumerate(((-.86, .78, .20), (-.28, .82, .26), (.34, .86, .22), (.88, .70, .18))):
        g.rock((x, .93, .38), (w, h, .84), 'mat_snow', cuts=6, rough=.04, budget=130, seed=41 + i, sink=.3)
    for i, (x, z, w) in enumerate(((-1.2, .02, .6), (.3, -.06, .8), (1.15, .06, .6))):
        g.rock((x, 0, z), (w, .15, .34), 'mat_snow', cuts=6, rough=.03, budget=80, seed=61 + i, sink=.4)
