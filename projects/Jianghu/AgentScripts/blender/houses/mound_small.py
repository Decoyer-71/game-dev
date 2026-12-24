"""잔디 덮인 봉분."""
import flora

TALL, SEED = 2.2, 62


def grow(g):
    flora.recolor('mat_turf', 'mat_drygrass', (150, 134, 62), 0.8)
    flora.recolor('tuft_grass', 'tuft_dry', (158, 142, 66), 0.6)
    g.drift((0, 0, 1.2), (3.2, 1.75, 2.4), budget=520, mat='mat_drygrass', rough=0.02, tint=1.0)
    g.tuft([(-1.5, 0.3), (-1.0, -0.02), (-0.4, -0.12), (0.5, -0.1), (1.05, 0.0), (1.5, 0.3)], 'tuft_dry', 0.42)
    for x, y, z in ((-0.75, 1.05, 0.35), (0.65, 1.2, 0.4), (0.0, 1.62, 0.9), (-1.0, 0.6, 0.25), (1.05, 0.55, 0.25)):
        g.leaf((x, y, z), 'tuft_dry', 0.3, foot=True)
