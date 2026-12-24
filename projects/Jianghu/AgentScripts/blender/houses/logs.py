"""이끼 낀 쓰러진 통나무."""
import flora
import kit

TALL, SEED = 1.2, 7


def grow(g):
    g.limb([(-1.45, 0.36, 0.4, 0.37), (0, 0.38, 0.4, 0.34), (1.5, 0.42, 0.4, 0.22)], 'mat_barkoak', sides=10, budget=460, knots=0.16)
    for a, b in (((0.9, 0.5, 0.4), (1.7, 1.1, 0.5)), ((1.2, 0.45, 0.35), (1.95, 0.62, 0.15)), ((0.35, 0.6, 0.45), (0.7, 1.1, 0.5))):
        flora.bough(g, a, b, 0.12, 'mat_barkoak', budget=90)
    g.model.coin((-1.46, 0.36, 0.38), (-1, 0.05, -0.12), 0.39, 'log', kit.rings, 16)
    g.tuft([(-0.9, 0.0), (0.2, -0.04), (1.1, 0.0)], 'tuft_grass', 0.34)
    for x in (-0.8, -0.2, 0.5):
        g.leaf((x, 0.72, 0.28), 'tuft_moss', 0.3, foot=True)
    g.tuft([(-0.35, -0.08)], 'tuft_mushroom', 0.24)
