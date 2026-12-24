"""흰 바위 기둥이 늘어선 절벽."""

TALL, SEED = 6.0, 150


def grow(g):
    g.rock((0, 0, 2.2), (8.6, 4.9, 1.8), 'mat_cliff', cuts=3, rough=0.2, flat=0.9, square=0.7, sink=0, budget=260, seed=149, turn=0.0, tint=0.8)
    for i in range(9):
        x = -3.5 + 0.88 * i
        g.rock((x, 0, 1.2 + 0.3 * (i % 3)), (1.55, 5.0 + 0.45 * ((i * 7) % 3), 1.9), 'mat_cliff', cuts=15, rough=0.13, moss=0.14, flat=0.95, square=0.5, sink=0, layers=0.03, budget=380, seed=151 + i, turn=0.3 * (-1) ** i, tint=1.18)
    for i, (x, w, h) in enumerate(((-3.1, 0.9, 2.2), (-1.5, 0.8, 1.5), (0.2, 1.0, 2.6), (1.7, 0.8, 1.7), (3.2, 0.9, 2.3))):
        g.rock((x, 0, 0.45), (w, h, 0.9), 'mat_cliff', cuts=14, flat=0.9, budget=200, seed=171 + i, tint=1.2)
