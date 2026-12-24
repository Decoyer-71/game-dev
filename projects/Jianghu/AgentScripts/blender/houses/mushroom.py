"""송이 버섯."""

TALL, SEED = 0.6, 255


def grow(g):
    g.tuft([(-0.1, 0.1), (0.11, 0.09), (0.0, 0.0)], 'tuft_mushroom', 0.52, vary=0.12)
