"""옷감 좌판 — 붉은 차양, 개어 쌓은 천과 걸어 놓은 천."""
import kit
from houses.greenshop import stall

TALL = 2.8


def build(m):
    stall(m, 1.34, 'red', kit.folds(5, 2.8, 0.55), 0.09)
    boards = lambda r, h, w: kit.planks(r, h, w, 7, 2.6, False)
    m.box(-1.24, 1.24, 0, 0.44, 0.18, 1.05, 'wood', boards)
    for x in (-1.24, 0.12, 1.24):
        m.box(x - 0.06, x + 0.06, 0, 0.48, 0.13, 0.20, 'wood', kit.beam, 'b')
    folded = lambda r, h, w: kit.beam(r, h, w, 3.0)
    for x, half, stack in ((-0.88, 0.30, ('blue', 'rose', 'gold')), (-0.24, 0.25, ('blue', 'white', 'rose', 'rose')), (0.90, 0.25, ('jade', 'paper'))):
        y = 0.44
        for k, ramp in enumerate(stack):
            tall = 0.15 + 0.04 * (k % 2)
            m.box(x - half + 0.02 * k, x + half - 0.015 * k, y, y + tall, 0.30, 0.86, ramp, folded, 'bd')
            m.box(x - half + 0.02 * k, x + half - 0.015 * k, y + tall * 0.42, y + tall * 0.5, 0.288, 0.30, ramp, kit.flat(1), 'bdlr')
            y += tall
    bar = 1.36
    for x in (0.16, 1.22):
        m.box(x - 0.045, x + 0.045, 0.4, bar + 0.05, 0.02, 0.11, 'wood', kit.beam, 'b')
    m.log((0.05, bar, 0.0), (1.33, bar, 0.0), 0.05, 'wood')
    for x, ramp in ((0.38, 'paper'), (0.70, 'blue'), (1.02, 'rose')):
        def hung(u, v, x=x):
            low = 1.0 - v
            return x + (u - 0.5) * (0.27 + 0.05 * low) - 0.04 * low, 0.20 + (bar + 0.05 - 0.20) * v, -0.07 - 0.03 * low * (1 + (u * 7 % 2 > 1))
        m.drape(hung, 6, 5, 0.29, 1.2, ramp, kit.folds(3, 3.1, 1.1))
