"""눈 덮인 고갯마루의 돌탑."""
import flora
from houses import cairnflag

TALL, SEED = 1.6, 7
RATIO = 70 / 80


def grow(g):
    for i, (x, y, w, h) in enumerate(((0, 0, 1.0, 0.5), (0.02, 0.42, 0.8, 0.45), (-0.02, 0.8, 0.6, 0.4), (0.0, 1.12, 0.42, 0.36))):
        g.rock((x, y, 0.6), (w, h, w * 0.75), 'mat_blue', sink=0.2, cuts=22, rough=0.03, budget=230, seed=221 + i, snow=0.4)
    flora.heap(g, [(-0.55, 0.25, 0.6, 0.36, 0.5, 5), (0.5, 0.2, 0.6, 0.34, 0.5, 7)], 'mat_blue', budget=170, snow=0.45)
    g.drift((0, 0, 0.1), (1.6, 0.16, 0.7), budget=110)
    cairnflag.ribbon(g.model, (0.0, 0.82, 0.6, 0.33), 0.7)
