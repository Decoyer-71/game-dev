"""켜켜이 쌓은 돌탑."""

TALL, SEED = 1.2, 7


def grow(g):
    y = 0
    for i, (w, h) in enumerate(((1.1, 0.24), (0.92, 0.22), (0.76, 0.2), (0.6, 0.18), (0.44, 0.17), (0.28, 0.17))):
        g.rock((0.03 * (-1) ** i, y, 0.45), (w, h + 0.03, w * 0.75), 'mat_cliff', sink=0.2, cuts=24, rough=0.02, budget=170, seed=201 + i, tint=0.96)
        y += h
    g.tuft([(-0.5, 0.0), (0.46, -0.02)], 'tuft_grass', 0.22)
