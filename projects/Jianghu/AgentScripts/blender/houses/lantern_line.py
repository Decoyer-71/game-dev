"""등줄 — 장대 둘 사이에 늘어뜨린 새끼줄과 붉고 누런 등 여섯."""
import kit
from houses.fish_stall import even

TALL = 3.0
THRIFTY = False
HALF = 2.7


def sag(u):
    """u 는 -1 ~ 1. 줄의 높이."""
    return 2.46 + 0.40 * u * u


def build(m):
    for s in (-1, 1):
        m.block((HALF * s, .09, 0), (.36, .18, .34), turn=14 * s, ramp='stone', paint=kit.smoothstone(3))
        m.log((HALF * s, .05, 0), (HALF * s, 3.02, 0), .065, 'wood', kit.pole, 10, True, .8)
        m.log((HALF * s, .34, 0), (HALF * s, .52, 0), .085, 'straw', kit.knurl, 10)
        m.log((HALF * s, 2.80, 0), (HALF * s, 2.94, 0), .082, 'straw', kit.knurl, 10)
    steps = 18
    for k in range(steps):
        a, b = -1 + 2.0 * k / steps, -1 + 2.0 * (k + 1) / steps
        m.log((a * HALF, sag(a), 0), (b * HALF, sag(b), 0), .02, 'straw', kit.pole, 6, False)
    for k in range(6):
        u = -1 + 2.0 * (k + .5) / 6
        m.lamp(u * HALF, sag(u) - .30, 0, .17 if k % 2 else .19, 'gold' if k % 2 else 'red', 'bronze' if k % 2 else 'gold', 'red')
    even(m, TALL)
