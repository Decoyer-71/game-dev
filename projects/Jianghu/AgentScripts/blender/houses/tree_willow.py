"""물가에 늘어진 버드나무."""
import numpy as np

import flora

TALL, SEED = 4.8, 75
RATIO = 158 / 235


def grow(g):
    at = flora.trunk(g, [(0.1, 0, 1.0), (0.2, 0.9, 1.0), (0.0, 1.9, 1.0), (0.05, 3.3, 1.0)], 0.30, 0.13, 'mat_barkoak', flare=0.7)
    for x, y, z, s in ((-1.05, 3.1, 0.9, 0.7), (1.05, 3.2, 0.9, 0.7), (-0.5, 3.7, 0.9, 0.9), (0.55, 3.75, 0.9, 0.9)):
        flora.bough(g, at(s), (x, y, z), 0.12, 'mat_barkoak', sag=0.15)
    for row, (y, reach, count, tall, shade) in enumerate(((1.95, 1.35, 9, 1.75, 1), (2.6, 1.15, 9, 1.8, 0), (3.3, 0.85, 7, 1.7, 0), (3.85, 0.45, 4, 1.3, 0))):
        for i in range(count):
            a = (i + 0.5 * (row % 2)) / count * 6.283
            x, z = reach * np.cos(a), reach * 0.75 * np.sin(a)
            back = z > 0.35
            g.leaf((x, y, 0.95 + z), 'leaf_willow', tall * g.rng.uniform(0.85, 1.12), (x, 0.7, z - 0.4), shade=2 if back else shade if abs(x) < 0.9 else 0, roll=-0.08 * x)
