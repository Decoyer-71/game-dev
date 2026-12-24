"""파헤친 흙."""
import flora

TALL, SEED = 0.6, 260


def grow(g):
    g.drift((0, 0, 0.35), (1.15, 0.2, 0.75), budget=200, mat='mat_earth', rough=0.06, tint=0.82)
    flora.heap(g, [(-0.4, 0.08, 0.2, 0.12, 0.18, 3), (0.42, 0.12, 0.24, 0.14, 0.2, 5), (0.1, 0.0, 0.16, 0.09, 0.14, 7)], 'mat_earth', budget=70, tint=0.95)
