"""쪼개진 껍질과 켜켜이 드러난 나이테."""
import flora
import kit

TALL, SEED = 0.7, 7


def grow(g):
    flora.trunk(g, [(0, 0, 0.45), (0.01, 0.22, 0.45), (0, 0.5, 0.45)], 0.44, 0.37, 'mat_barkoak', flare=0.5, budget=420, sides=11, blunt=True)
    g.model.coin((0, 0.515, 0.45), (0, 1, 0), 0.385, 'log', kit.rings, 16)
    g.model.coin((0, 0.49, 0.45), (0, 1, 0), 0.43, 'wood', kit.flat(1), 16)
    g.tuft([(-0.42, -0.02), (0.36, -0.06)], 'tuft_grass', 0.24)
    g.tuft([(0.05, -0.08)], 'tuft_mushroom', 0.18)
