"""눈을 뒤집어쓴 푸른 바위."""

TALL, SEED = 1.2, 7


def grow(g):
    g.rock((0, 0, 0.4), (1.3, 1.15, 0.9), 'mat_blue', cuts=17, snow=0.48, budget=460, seed=5)
    g.rock((0.62, 0, 0.1), (0.66, 0.5, 0.5), 'mat_blue', cuts=13, snow=0.42, budget=220, seed=9)
    g.drift((-0.35, 0, 0.02), (1.15, 0.2, 0.6), budget=130)
    g.drift((0.45, 0, -0.06), (1.0, 0.14, 0.5), budget=110)
