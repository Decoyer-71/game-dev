"""분홍 꽃이 핀 덤불."""

TALL, SEED = 1.1, 7


def grow(g):
    g.crown((0, 0.42, 0.4), (1.05, 0.85, 0.85), 'leaf_flowerbush', 14, 0.56, low=-0.6)
    g.tuft([(-0.38, -0.02), (0.02, -0.1), (0.4, -0.02)], 'leaf_flowerbush', 0.46)
