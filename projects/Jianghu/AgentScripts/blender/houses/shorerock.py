"""물가의 납작한 바위 셋."""

TALL, SEED = 0.9, 7


def grow(g):
    g.rock((0.02, 0, 0.35), (0.95, 0.72, 0.75), 'mat_cliff', cuts=15, moss=0.16, budget=320, seed=41, tint=0.92)
    g.rock((-0.48, 0, 0.12), (0.62, 0.4, 0.5), 'mat_cliff', cuts=13, budget=200, seed=43, tint=0.92)
    g.rock((0.5, 0, 0.1), (0.66, 0.46, 0.5), 'mat_cliff', cuts=13, moss=0.2, budget=210, seed=45, tint=0.92)
