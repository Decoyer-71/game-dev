"""둥근 돌무더기."""

TALL, SEED = 0.9, 7


def grow(g):
    g.rock((-0.34, 0, 0.12), (0.72, 0.5, 0.55), 'mat_cliff', cuts=26, rough=0.02, moss=0.2, budget=240, seed=51)
    g.rock((0.36, 0, 0.1), (0.7, 0.46, 0.55), 'mat_cliff', cuts=26, rough=0.02, moss=0.14, budget=240, seed=53)
    g.rock((0.02, 0.36, 0.24), (0.7, 0.5, 0.5), 'mat_cliff', cuts=26, rough=0.02, moss=0.36, budget=240, seed=55)
