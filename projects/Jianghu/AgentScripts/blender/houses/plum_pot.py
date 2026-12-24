"""화분에 심은 흰 매화."""
import flora
import kit

kit.RAMPS['celadon'] = [(36, 62, 62), (62, 98, 94), (96, 138, 128), (134, 176, 160), (176, 210, 190), (216, 236, 220)]

TALL, SEED = 1.6, 263
RATIO = 59 / 90


def pot(g, blossom, glaze, size=0.4):
    """청자 화분에 심은 매화 한 그루."""
    m = g.model
    m.lathe(0, 0.35, [(0, 0.17), (0.05, 0.20), (0.16, 0.27), (0.30, 0.27), (0.38, 0.23), (0.42, 0.27), (0.46, 0.27)], glaze, kit.smoothstone(3.2), 14)
    m.coin((0, 0.44, 0.35), (0, 1, 0), 0.24, 'wood', kit.flat(1), 14)
    at = flora.trunk(g, [(0, 0.42, 0.35), (0.13, 0.62, 0.35), (-0.08, 0.85, 0.35), (0.06, 1.12, 0.35)], 0.06, 0.025, 'mat_barkdark', flare=0.3, budget=130, sides=6)
    for s, x, y, z in ((0.5, -0.34, 0.92, 0.3), (0.55, 0.36, 0.98, 0.3), (0.75, -0.26, 1.25, 0.35), (0.85, 0.32, 1.32, 0.35), (1.0, 0.04, 1.44, 0.35)):
        flora.bough(g, at(s), (x, y, z), 0.028, 'mat_barkdark', budget=40)
        g.leaf((x, y, z - 0.04), blossom, size, roll=g.rng.uniform(-0.4, 0.4))
        g.leaf((x * 0.6, y - 0.08, z), blossom, size * 0.7, shade=1, roll=g.rng.uniform(-0.6, 0.6))


def grow(g):
    flora.pale('leaf_cherry', 'leaf_plum')
    pot(g, 'leaf_plum', 'celadon')
