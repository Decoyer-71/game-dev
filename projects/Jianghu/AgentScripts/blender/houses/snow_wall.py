"""눈 덮인 막돌담."""

TALL, SEED = 1.6, 7


def grow(g):
    for row, count in enumerate((7, 6)):
        for i in range(count):
            w = 3.7 / count
            g.rock(((i + 0.5 - count / 2) * w, row * 0.5, 0.45), (w * 1.16, 0.62, 0.75), 'mat_blue', square=0.45, sink=0, cuts=15, rough=0.04, budget=110, seed=231 + row * 9 + i, turn=0.0, tint=1.1)
    for i in range(3):
        g.drift(((i - 1) * 1.2, 1.0, 0.45), (1.75, 0.26 + 0.05 * (i % 2), 0.95), budget=130, rough=0.05)
    for x, w in ((-1.0, 1.3), (1.1, 1.5)):
        g.drift((x, 0, 0.0), (w, 0.26, 0.6), budget=100)
