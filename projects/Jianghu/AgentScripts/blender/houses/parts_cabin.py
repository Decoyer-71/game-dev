"""눈을 인 산골 통나무집. 폭 · 키 · 문과 창의 자리를 달리해 여러 채를 짓는다."""
import numpy as np

import kit
from houses.firewood import endgrain
from houses.parts_west import fur


def drift(rng, h, w):
    """지붕에 앉은 눈의 결 — 흰 바탕에 바람이 쓸고 간 옅은 골."""
    y, x = np.mgrid[:h, :w]
    soft = kit.smooth(rng, h, w, 26) * .6 + kit.smooth(rng, h, w, 11) * .4
    sweep = np.sin((y + soft * 26 + x * .10) / 7.5) * .28
    return np.clip(3.95 + (soft - .5) * 2.2 + sweep * .7 + (rng.random((h, w)) - .5) * .7, 2.6, 4.7)


def snow_slab(m, wide, low, top, mid, eave, seed):
    """비탈을 통째로 덮은 눈 한 겹. 처마 쪽 끝은 물결지고, 녹아 흘러내린 자리에는 널이 드러난다."""
    rng = np.random.default_rng(seed + 50)
    wave = rng.uniform(0, 6.28, 6)
    melt = [(rng.uniform(-.8, -.35) * wide, .34, .30), (rng.uniform(.35, .75) * wide, .26, .20)]
    n = np.array((0, mid - eave, -(top - low))) / np.hypot(mid - eave, top - low)
    count = 26
    cut = 17                                                     # 앞 비탈에 쓰는 칸. 나머지는 용마루 너머다
    marks = [0, .015, .05, .11] + [.11 + .89 * (k + 1) / (cut - 3) for k in range(cut - 3)]

    def at(u, v):
        j = round(v * (cut + 5))
        side = u * 2 - 1
        x = np.sign(side) * (1 - (1 - abs(side)) ** 1.25) * (wide + .04)
        edge = .03 + .035 * np.sin(x * 2.1 + wave[0]) + .02 * np.sin(x * 5.3 + wave[1])
        edge += sum(tall * np.exp(-((x - c) / w) ** 2) for c, w, tall in melt)
        t0 = max(-.045, edge - .05)
        q = marks[j] if j <= cut else 1 - (j - cut) / 5
        t = t0 + (1 - t0) * q if j <= cut else q
        lump = .09 * np.sin(x * 1.7 + wave[2]) * np.sin(t * 4 + wave[3]) + .05 * np.sin(x * 3.9 + t * 6 + wave[4])
        deep = (.34 + lump + .10 * t) * np.sqrt(1 - (1 - min(1, q / .11)) ** 2)
        deep *= np.sqrt(max(0, 1 - max(0, (abs(x) - wide + .26) / .30) ** 2))
        z = mid - (mid - eave) * (1 - t) * (1 if j <= cut else -1)
        bend = min(1, (1 - t) / .16) * (1 if j <= cut else -1)
        way = np.array((0, n[1] + (1 - n[1]) * (1 - abs(bend)), n[2] * bend))
        spot = np.array((x, low + .03 + (top - low) * t - .05 * (1 - abs(bend)), z)) + way / np.linalg.norm(way) * deep
        return tuple(spot)
    m.drape(at, count, cut + 5, wide * 2.1, 3.9, 'snow', drift, False)


def cabin(g, half=2.25, top=3.95, door=(-.95, -.05), pane=(.72, 1.62), wood=-2.06, bare=((.10, 1), (.38, 3)), chimney=1.15, seed=3, cover='wood'):
    m = g.model
    front, back, head = .75, 3.55, 2.15
    # 돌 기단과 통나무 벽
    m.box(-half - .15, half + .15, 0, .22, front - .15, back, 'onyx', kit.rubble(15, 3.0))
    logs = 10
    r = (head - .22) / logs / 2
    for i in range(logs):
        y = .22 + r * (2 * i + 1)
        cuts = [(-half - .16, half + .16)]
        for a, b, lo, hi in ((door[0], door[1], .2, 1.86), (pane[0], pane[1], .92, 1.70)):
            if lo < y < hi:
                cuts = [q for p0, p1 in cuts for q in ((p0, min(p1, a)), (max(p0, b), p1)) if q[1] - q[0] > .05]
        for a, b in cuts:
            m.log((a, y, front), (b, y, front), r * 1.06, 'old' if i % 3 else 'wood', kit.pole, 8)
        for s in (-1, 1):
            m.log((s * half, y + r * .5, front - .16), (s * half, y + r * .5, back), r * 1.06, 'old', kit.pole, 8)
    # 문과 창
    m.door(door[0], door[1], .22, 1.84, front + .02, 1, 'wood', lambda q, h, w: kit.planks(q, h, w, 8, 2.7), 'dark', ring='iron')
    m.quad([(pane[0], .92, front + .05), (pane[0], 1.70, front + .05), (pane[1], 1.70, front + .05), (pane[1], .92, front + .05)], (0, 0, -1), 'fire|night', kit.grille(9, thick=2))
    for x in (door[0] - .05, door[1] + .05):
        m.box(x - .06, x + .06, .22, 1.92, front - .16, front, 'dark', kit.beam, 'bd')
    m.box(door[0] - .16, door[1] + .16, 1.84, 1.98, front - .18, front, 'dark', kit.beam, 'b')
    for y in (.86, 1.70):
        m.box(pane[0] - .10, pane[1] + .10, y, y + .08, front - .18, front, 'dark', kit.beam, 'b')
    for x in (pane[0] - .04, pane[1] + .04):
        m.box(x - .045, x + .045, .90, 1.74, front - .16, front, 'dark', kit.beam, 'b')
    m.lamp((door[1] + pane[0]) / 2, 1.62, front - .34, .15, 'red', 'iron', 'red')
    for x, ramp in ((half - .33, 'camel_dark'), (half - .17, 'camel')):       # 벽에 건 털
        m.log((x, 1.66, front - .14), (x, .98, front - .16), .08, ramp, fur(3, True), 7, False, .6)
    # 처마 밑 장작
    rng = np.random.default_rng(seed)
    for row in range(4 if wood < 4 else 0):
        for i in range(5 - row % 2):
            q = rng.uniform(.085, .10)
            x, y = wood + .19 * (i + .5 * (row % 2)), .10 + row * .165
            m.log((x, y, front - .52), (x, y, front - .12), q, 'wood', kit.pole, 6, False)
            m.coin((x, y, front - .52), (0, 0, -1), q, 'straw', endgrain, 8)
    # 박공벽
    mid = (front + back) / 2
    eave = front - .52
    for s in (-1, 1):
        for k in range(5):
            t0, t1 = k / 5, (k + 1) / 5
            wide0, wide1 = (mid - front) * (1 - t0), (mid - front) * (1 - t1)
            y0, y1 = head + (top - .3 - head) * t0, head + (top - .3 - head) * t1
            m.quad([(s * half, y0, mid - wide0), (s * half, y1, mid - wide1), (s * half, y1, mid + wide1), (s * half, y0, mid + wide0)], (s, 0, 0), 'old', kit.beam)
    # 널지붕. 눈 사이로 널이 드러난다
    low = head - .14
    wide = half + .42

    def slope(sign):
        return lambda u, v: ((u * 2 - 1) * wide * sign, low + (top - low) * v, mid - sign * (mid - eave) * (1 - v))
    boards = lambda q, h, w: kit.planks(q, h, w, 9, 2.6)
    m.drape(slope(1), 4, 4, wide * 2, 2.6, cover, boards, False)
    m.drape(slope(-1), 4, 4, wide * 2, 2.6, 'dark', boards, False)
    m.box(-wide, wide, low - .09, low + .02, eave - .02, eave + .06, 'dark', kit.beam, 'b')
    for s in (-1, 1):
        m.log((s * wide, low - .02, eave - .04), (s * wide, top + .14, mid + .06), .065, 'log', kit.pole, 6)
        m.log((s * wide, low - .02, mid * 2 - eave), (s * wide, top + .14, mid - .06), .065, 'log', kit.pole, 6)
    snow_slab(m, wide, low, top, mid, eave, seed)
    for i in range(15):                                          # 고드름
        x = -wide + .18 + i * (wide * 2 - .36) / 14
        t = .10 + .16 * ((i * 7) % 5) / 4
        m.log((x, low - .04, eave), (x, low - .06 - t, eave), .028, 'snow', kit.flat(3.4), 5, False, .1)
    # 굴뚝과 발치의 눈
    m.box(chimney, chimney + .47, top - 1, top + .42, mid + .10, mid + .55, 'onyx', kit.rubble(12, 3.0), 'd')
    g.rock((chimney + .235, top + .37, mid + .32), (.62, .2, .6), 'mat_snow', cuts=6, budget=80, seed=160, sink=.2)
    for i, (x, z, w) in enumerate(((-half - .2, .40, .8), (pane[0] + .1, .42, 1.1), (half - .4, .38, 1.0))):
        g.rock((x, 0, z), (w, .24, .46), 'mat_snow', cuts=7, rough=.03, budget=100, seed=170 + i, sink=.4)
