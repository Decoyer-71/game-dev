"""흑풍채 망루 — 통나무를 새끼로 묶어 올린 다리, 대나무 지붕, 검은 깃발."""
import math

import kit

TALL = 7.0


def build(m):
    middle, deck = 0.92, 3.42
    low, high = 0.95, 0.76
    timber = lambda r, h, w: kit.beam(r, h, w, 2.6, False)

    def leg(sx, sz, y):
        t = y / 5.6
        reach = low + (high - low) * t
        return sx * reach, y, middle + sz * (reach - 0.10)

    def tie(p, r=0.17):
        for dy in (-0.07, 0, 0.07):
            m.lathe(p[0], p[2], [(p[1] + dy - .035, r - .02), (p[1] + dy, r + .02), (p[1] + dy + .035, r - .02)], 'straw', kit.flat(3), 8)
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.log(leg(sx, sz, 0), leg(sx, sz, 5.70), 0.135, 'log', timber, 9)
            m.lathe(*[leg(sx, sz, 0)[k] for k in (0, 2)], [(0, .19), (0.24, .19), (0.25, .13)], 'log', kit.pole, 9)
            for y in (1.62, 3.12, 4.42, 5.20):
                tie(leg(sx, sz, y))
    for sz in (-1, 1):                                                  # 앞뒤의 가새
        m.log(leg(-1, sz, 1.62), leg(1, sz, 1.62), 0.085, 'log', timber)
        for a, b in ((0.30, 1.50), (1.80, 3.05)):
            for sign in (-1, 1):
                p, q = leg(-sign, sz, a), leg(sign, sz, b)
                off = sz * 0.10 + (0.05 if sign > 0 else 0)
                m.log((p[0], p[1], p[2] + off), (q[0], q[1], q[2] + off), 0.075, 'log', timber)
    for sx in (-1, 1):
        m.log(leg(sx, -1, 1.62), leg(sx, 1, 1.62), 0.085, 'log', timber)
        for a, b in ((0.30, 1.50), (1.80, 3.05)):
            m.log(leg(sx, -1, a), leg(sx, 1, b), 0.07, 'log', timber)
            m.log(leg(sx, 1, a), leg(sx, -1, b), 0.07, 'log', timber)

    # 다락
    reach = 1.10
    z0, z1 = middle - reach + 0.06, middle + reach - 0.06
    m.box(-reach, reach, deck - 0.20, deck, z0, z1, 'log', lambda r, h, w: kit.planks(r, h, w, 9, 2.6) if h > 20 else timber(r, h, w))
    for x in (-0.8, -0.3, 0.3, 0.8):
        m.log((x, deck - 0.28, z0 - 0.08), (x, deck - 0.28, z1 + 0.05), 0.07, 'log', timber)
    m.log((-reach + 0.02, deck + 0.68, z0 + 0.04), (reach - 0.02, deck + 0.68, z0 + 0.04), 0.07, 'log', timber)
    m.log((-reach + 0.02, deck + 0.68, z1 - 0.04), (reach - 0.02, deck + 0.68, z1 - 0.04), 0.07, 'log', timber)
    for k in range(7):
        x = -0.90 + 0.30 * k
        m.box(x - 0.055, x + 0.055, deck, deck + 0.64, z0 + 0.02, z0 + 0.08, 'log', timber, 'bdt')
        m.box(x - 0.055, x + 0.055, deck, deck + 0.64, z1 - 0.08, z1 - 0.02, 'dark', timber, 'bdt')
    for sign in (-1, 1):
        x = sign * (reach - 0.05)
        m.log((x, deck + 0.68, z0), (x, deck + 0.68, z1), 0.07, 'log', timber)
        for k in range(6):
            z = z0 + (z1 - z0) * (k + 0.5) / 6
            m.box(x - 0.03, x + 0.03, deck, deck + 0.64, z - 0.055, z + 0.055, 'log', timber, 'dt')
    m.lathe(0.48, middle + 0.2, [(deck, .17), (deck + .30, .20), (deck + .34, .16), (deck + .35, .003)], 'bronze', kit.lacquer, 9)      # 경계 북
    for sz in (-1, 1):
        a, b = leg(-1, sz, 5.42), leg(1, sz, 5.42)
        m.log((a[0] - .25, a[1], a[2]), (b[0] + .25, b[1], b[2]), 0.075, 'log', timber)
    y = m.many_roof(0, middle, 4, 1.26 * math.sqrt(2), 0.12, 5.52, 0.86, 0.10, 'log', 'straw', 'log', 0.17, 0.62, 0.066, 'log', (0.075, 0.11))
    tie((0, y + 0.02, middle), 0.20)
    m.log((0, y - 0.1, middle), (0, 7.62, middle), 0.055, 'log', timber)
    for dy in (6.62, 6.95):
        tie((0, dy, middle), 0.07)

    def flag(u, v):
        wave = math.sin(u * 7) * 0.10 * u
        rag = 0.10 * abs(math.sin(u * 9)) * u
        return 0.05 + u * 0.98, 6.98 + 0.46 * v * (1 - 0.45 * u) + wave + rag * (1 - v), middle - 0.12 * math.sin(u * 5)
    m.drape(flag, 12, 4, 1.0, 0.5, 'soot', kit.folds(3, 1.3, 0.8))
