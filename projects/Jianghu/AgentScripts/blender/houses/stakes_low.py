"""산길을 막은 낮은 목책 — 깎은 말뚝 넷을 새끼로 두 번 엮었다."""
import kit
from houses.palisade import bark, knot

TALL = 1.2


def build(m):
    for y in (0.34, 0.80):
        m.log((-0.62, y, -0.10), (0.62, y, -0.10), 0.055, 'wood', kit.pole, 7)
    for i, (x, h, lean) in enumerate(((-0.45, 1.12, -0.02), (-0.15, 1.20, 0.01), (0.15, 1.14, -0.01), (0.45, 1.18, 0.03))):
        r = 0.115
        neck = (x + lean, h - r * 2.1, 0.03 * (i % 2))
        m.log((x, 0, 0.03 * (i % 2)), neck, r, 'log', bark, 7, False)
        m.log(neck, (x + lean * 1.2, h, 0.03 * (i % 2)), r, 'log', lambda g, a, b: kit.beam(g, a, b, 4.3, False), 7, False, .03)
        for y in (0.34, 0.80):
            knot(m, x, y, -0.168, 0.062)
