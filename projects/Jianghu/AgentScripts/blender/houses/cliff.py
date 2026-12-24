"""이끼 덮인 낮은 벼랑."""

TALL, SEED = 6.4, 110


def grow(g):
    g.rock((0, 0, 2.6), (18.6, 5.0, 2.0), 'mat_cliff', cuts=3, rough=0.2, moss=0.5, flat=0.9, square=0.7, sink=0, budget=300, seed=109, turn=0.0, tint=0.6)
    xs = (-8.2, -6.0, -3.7, -1.5, 0.8, 3.1, 5.3, 7.7)
    for i, x in enumerate(xs):
        g.rock((x, 0, 1.6 + 0.35 * (i % 2)), (3.5, 5.2 + 0.5 * ((i * 5) % 3), 2.8), 'mat_cliff', cuts=15, rough=0.12, moss=0.48, flat=0.90, square=0.5, sink=0, layers=0.05, budget=420, seed=111 + i, turn=0.25 * (-1) ** i, tint=0.74)
    for i, (x, w, h) in enumerate(((-7.2, 1.5, 1.2), (-4.7, 1.2, 0.9), (-2.4, 1.6, 1.4), (0.1, 1.1, 0.8), (2.2, 1.5, 1.3), (4.4, 1.3, 1.0), (6.8, 1.6, 1.2))):
        g.rock((x, 0, 0.5), (w, h, 1.0), 'mat_cliff', cuts=13, moss=0.42, budget=170, seed=131 + i, tint=0.78)
    g.tuft([(x, -0.1) for x in (-8.2, -6.1, -3.6, -1.1, 1.2, 3.4, 5.6, 7.9)], 'tuft_grass', 0.7)
    for x in (-7.6, -5.4, -2.7, -0.4, 1.9, 4.2, 6.6):
        g.leaf((x, 5.1, 0.75), 'tuft_moss', 0.8)
