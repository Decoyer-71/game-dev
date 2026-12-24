"""잎 진 고목."""
import flora

TALL, SEED = 5.0, 91


def grow(g):
    at = flora.trunk(g, [(0, 0, 0.9), (0.16, 0.9, 0.9), (-0.14, 1.8, 0.9), (0.05, 2.8, 0.9)], 0.30, 0.10, 'mat_barkdark', flare=0.9, budget=420, knots=0.2, tint=0.92)
    for s, way, size in ((0.55, -1.15, 1.3), (0.6, 1.1, 1.3), (0.78, -0.75, 1.5), (0.82, 0.8, 1.5), (1.0, -0.2, 1.5), (1.0, 0.3, 1.3)):
        flora.twigs(g, at(s), way, size, 0.12 * (1.25 - s * 0.5), 2, bend=0.6, budget=46, tint=0.92)
    g.tuft([(-0.7, 0.05), (0.6, 0.0), (0.05, -0.12)], 'leaf_thorn', 0.42)
