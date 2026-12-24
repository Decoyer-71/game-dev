"""수채 앞 — 붉은 칠 벗겨진 말뚝과 굵은 밧줄 고리."""
import kit
from houses.parts_near import DUSK, FINE, Near

TALL, SEED, FIT = 3.0 * FINE, 24, False


def grow(g):
    n = Near(g, 126, 3.0, 0)
    n.turn(48, [(200, 44), (120, 43), (30, 45), (16, 47), (9, 44), (8.9, 0.5)], 'red', lambda r, h, w: kit.planks(r, h, w, 13, 2.2) if h > 12 else kit.flat(2.6)(r, h, w), 0, 20)
    x, y, z = n.at(48, 8.6)
    n.m.coin((x, y, z), (0, 1, 0), 43 * n.unit, 'red', lambda r, h, w: kit.rings(r, h, w) - 1, 20)
    for v, slope in ((68, 4), (80, -3), (92, 4), (104, -3), (116, 4), (128, -3), (138, 4)):
        n.coil(48, v, 48, 6, 'straw', 0, slope)
    n.ball(92, 88, 11, 'straw', -30)
    loop = [(92, 92, -32), (88, 120, -40), (86, 150, -42), (92, 176, -42), (104, 188, -40), (116, 178, -38), (120, 154, -36), (112, 126, -34), (100, 98, -32)]
    for k, (p, q) in enumerate(zip(loop, loop[1:])):
        for i in range(4):
            a, b = n.at(*p), n.at(*q)
            n.m.log(a + (b - a) * i / 4, a + (b - a) * (i + 1) / 4, 6 * n.unit, 'straw', kit.flat(2.4 + (k * 4 + i) % 2 * 1.2), 7, True)
