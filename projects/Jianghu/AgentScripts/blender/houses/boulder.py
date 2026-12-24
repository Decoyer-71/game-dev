"""이끼 덮인 큰 바위."""

TALL, SEED = 2.4, 7


def grow(g):
    g.rock((0, 0, 0.9), (2.9, 2.2, 1.9), 'mat_cliff', cuts=20, moss=0.52, budget=620, seed=31, tint=0.86)
    g.rock((1.15, 0, 0.25), (1.1, 0.85, 0.9), 'mat_cliff', cuts=14, moss=0.42, budget=260, seed=33, tint=0.86)
    g.rock((-1.2, 0, 0.2), (0.8, 0.5, 0.7), 'mat_cliff', cuts=12, moss=0.4, budget=170, seed=35, tint=0.86)
    g.tuft([(-0.55, -0.12), (0.4, -0.2), (1.5, -0.2)], 'tuft_grass', 0.42)
    g.tuft([(-1.45, -0.15)], 'tuft_moss', 0.35)
