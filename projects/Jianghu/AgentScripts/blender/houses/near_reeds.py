"""나루 앞 — 물바람에 휜 억새."""
from houses.parts_near import DUSK, FINE, Near

TALL, SEED, FIT = 3.8 * FINE, 12, False


def grow(g):
    n = Near(g, 160, 3.8, 0.4)
    for u, v, name, tall, roll, z, shade in ((38, 200, 'tuft_reedbig', 190, 0.16, 6, 1), (70, 200, 'tuft_reedbig', 150, 0.30, 3, 0), (22, 200, 'tuft_reedbig', 165, 0.02, 0, 0),
                                             (50, 200, 'tuft_reed', 120, 0.34, -5, 0), (84, 200, 'tuft_reed', 95, 0.42, -8, 0), (14, 200, 'tuft_reed', 105, 0.05, -9, 1)):
        n.leaf(u, v, name, tall, z, roll, shade, foot=True)
    for u, bend, top, r in ((26, 95, 14, 1.1), (34, 88, 66, 1.0), (18, 40, 40, 1.0), (44, 84, 104, 0.9)):
        n.limb([(u, 200, -4, r), (u + bend * 0.18, 200 - (200 - top) * 0.55, -5, r * 0.8), (u + bend * 0.55, top + 14, -6, r * 0.6), (u + bend, top, -6, r * 0.4)], 'mat_moss', 60, sides=4)
        n.leaf(u + bend - 8, top + 22, 'tuft_reedbig', 62, -7, 0.75, 0)
