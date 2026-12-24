"""소림사 종루 — 아래는 무지개문, 위는 큰 종이 걸린 트인 누각."""
import math

import kit

TALL = 7.4


def build(m):
    middle, half, base = 1.20, 1.10, 0.56
    z0, z1 = middle - 0.85, middle + 0.85
    red = kit.coat(2.8, 0.10)
    m.box(-1.62, 1.62, 0, 0.26, z0 - 0.42, z1 + 0.40, 'stone', kit.bricks(12, 30, 3.0), 'bd')
    m.box(-1.44, 1.44, 0.26, base, z0 - 0.26, z1 + 0.30, 'stone', kit.bricks(14, 34, 3.6), 'bd')
    m.stairs(-0.52, 0.52, z0 - 0.62, z0 - 0.22, base, 4, 'stone', 'ash', kit.smoothstone(3.4))
    # 아래층
    head = 3.7
    m.arch_wall(-half, half, base, head, z0, 0, 0.50, 1.62, 0.44, 'red|log', red, 10)
    m.arch(0, 0.50, base, 1.62, 0.44, z0, 0.22, 'ash', 0.15, 0.07, 9)
    for sign in (-1, 1):
        a, b = sorted((0, sign * 0.52))
        m.quad([(a, base, z0 + .18), (a, 2.1, z0 + .18), (b, 2.1, z0 + .18), (b, base, z0 + .18)], (0, 0, -1), 'door|gold', kit.studs)
        m.hoop(sign * 0.13, 1.20, z0 + 0.17, 0.07, 'gold')
        x = sign * half
        m.quad([(x, base, z1), (x, head, z1), (x, head, z0), (x, base, z0)], (sign, 0, 0), 'red|log', red)
        for z in (z0, z1):
            m.box(x - 0.24, x + 0.24, base - 0.02, base + 0.30, z - 0.24, z + 0.24, 'ash', kit.smoothstone(3.0), 'b')
            m.pillar(x, z, base + 0.28, 2.90, 0.15, 'red', None, None)
            m.bracket(x, 2.86, z, 'log', 'gold', 1.15)
        m.brace(x - sign * 0.15, 2.76, z0 - 0.03, -sign, 0.36, 0.26, 'log', 0.04, 4)
    m.box(-half - 0.15, half + 0.15, 2.76, 2.94, z0 - 0.10, z0, 'red', kit.beam, 'b')
    m.bracket(0, 2.92, z0, 'red', 'log', 1.0)
    m.roof(1.56, 1.16, middle - 1.42, middle - 0.98, middle, 3.32, 0.36, 0.26, 'jade', 0.27, 0.24, wood='red', radius=0.078, hip=(0.075, 0.13), horn=0.75, fine=0.8)

    # 누각
    floor = 3.70
    m.box(-1.22, 1.22, floor - 0.10, floor, middle - 1.02, middle + 1.02, 'red', lambda r, h, w: kit.planks(r, h, w, 10, 2.4) if h > 20 else kit.beam(r, h, w))
    m.rail(-1.16, 1.16, floor, middle - 0.96, 0.52, 4, True, 'red', 'red', 'log')
    for sign in (-1, 1):
        m.rail(middle - 0.96, middle + 0.96, floor, sign * 1.16, 0.52, 4, False, 'red', 'red', 'log')
    up_half, z2, z3 = 0.98, middle - 0.78, middle + 0.78
    for x in (-up_half, up_half):
        for z in (z2, z3):
            m.pillar(x, z, floor, 6.02, 0.125, 'red', None, None)
            m.bracket(x, 5.98, z, 'log', 'gold', 1.0)
    for z in (z2, z3):
        m.box(-up_half - 0.25, up_half + 0.25, 5.70, 5.86, z - 0.07, z + 0.07, 'red', kit.beam)
        for sign in (-1, 1):
            m.brace(sign * (up_half - 0.12), 5.70, z, -sign, 0.36, 0.28, 'log', 0.04, 4)
        m.box(-up_half, up_half, 6.10, 6.26, z - 0.08, z + 0.08, 'red', kit.beam)
    for x in (-up_half, up_half):
        m.box(x - 0.07, x + 0.07, 5.70, 5.86, z2, z3, 'red', kit.beam)
    # 종
    m.box(-up_half, up_half, 5.86, 6.04, middle - 0.10, middle + 0.10, 'wood', kit.beam)
    skin = lambda r, h, w: kit.lacquer(r, h, w) - 0.2
    m.lathe(0, middle, [(4.18, .56), (4.26, .58), (4.34, .53), (4.62, .50), (4.68, .52), (4.74, .49), (5.06, .44), (5.12, .46), (5.18, .43), (5.34, .33), (5.42, .20), (5.45, .003)], 'bronze', skin, 14)
    m.lathe(0, middle, [(4.20, .50), (4.21, .003)], 'night', kit.flat(1), 10)
    for k in range(7):
        a = math.radians(-90 + 30 * k)
        m.ball(math.sin(a) * 0.47, 4.92, middle - math.cos(a) * 0.47, 0.045, 'bronze', kit.flat(4), 6)
    m.cut(kit.plum(13) * 0.8 - (kit.plum(13) == 0), 0, 4.34, middle - 0.57, 'gold', 0.05, 1.1)
    for sign in (-1, 1):
        m.log((sign * 0.10, 5.42, middle), (0, 5.66, middle), 0.04, 'bronze', sides=6)
    m.log((0, 5.60, middle), (0, 5.90, middle), 0.05, 'bronze', sides=6)
    y = m.many_roof(0, middle, 4, 1.42 * math.sqrt(2), 0.14, 6.40, 0.82, 0.40, 'jade', 'jade', 'jade', 0.26, 0.28, 0.08, 'red', (0.085, 0.15))
    m.lathe(0, middle, [(y - 0.10, .20), (y + 0.04, .21), (y + 0.06, .15), (y + 0.16, .17), (y + 0.24, .11), (y + 0.32, .15), (y + 0.46, .13), (y + 0.54, .003)], 'jade', kit.lacquer, 9)
    m.lathe(0, middle, [(y - 0.02, .225), (y + 0.05, .225)], 'gold', kit.flat(3), 9)
