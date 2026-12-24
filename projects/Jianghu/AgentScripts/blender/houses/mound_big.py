"""잔디 덮인 봉분. 앞에 상석이 놓였다."""
import flora
import kit

TALL, SEED = 2.6, 61


def grow(g):
    flora.recolor('mat_turf', 'mat_drygrass', (150, 134, 62), 0.8)
    flora.recolor('tuft_grass', 'tuft_dry', (158, 142, 66), 0.6)
    g.drift((0, 0, 1.2), (3.2, 1.75, 2.4), budget=520, mat='mat_drygrass', rough=0.02, tint=1.0)
    g.tuft([(-1.5, 0.3), (-1.0, -0.02), (-0.4, -0.12), (0.5, -0.1), (1.05, 0.0), (1.5, 0.3)], 'tuft_dry', 0.42)
    for x, y, z in ((-0.75, 1.05, 0.35), (0.65, 1.2, 0.4), (0.0, 1.62, 0.9), (-1.0, 0.6, 0.25), (1.05, 0.55, 0.25)):
        g.leaf((x, y, z), 'tuft_dry', 0.3, foot=True)
    m = g.model
    m.box(-0.75, 0.75, 0.32, 0.48, -0.55, 0.1, 'stone', kit.smoothstone())
    for x in (-0.55, 0.55):
        m.box(x - 0.13, x + 0.13, 0, 0.32, -0.45, 0.0, 'stone', kit.smoothstone(2.4))
