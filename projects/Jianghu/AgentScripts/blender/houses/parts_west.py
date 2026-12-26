"""서역 길의 물건이 함께 쓰는 칠과 부품 — 양탄자 무늬 · 낙타 털 · 굵기가 변하는 살."""
import math

import numpy as np

import kit

kit.RAMPS['camel'] = [(62, 34, 22), (98, 60, 36), (136, 88, 52), (168, 116, 70), (200, 150, 98), (230, 192, 142)]
kit.RAMPS['camel_dark'] = [(48, 28, 20), (78, 48, 32), (108, 68, 42), (138, 92, 56), (168, 118, 76), (198, 152, 106)]
kit.RAMPS['indigo'] = [(16, 20, 46), (28, 38, 78), (42, 58, 108), (62, 84, 138), (96, 122, 168), (150, 174, 202)]
kit.RAMPS['sand'] = [(104, 72, 46), (150, 110, 72), (192, 150, 102), (218, 182, 132), (236, 208, 162), (250, 232, 198)]
kit.RAMPS['snow'] = [(58, 82, 126), (104, 136, 182), (156, 186, 220), (200, 220, 242), (232, 242, 252), (255, 255, 255)]

RUG = 'red|indigo|paper|gold'


def rug(step=16, base=3.0):
    """양탄자 — 테 · 별이 박힌 띠 · 마름모. 색은 바탕|띠|흰 실|금실 순서의 네 가지다."""
    def paint(rng, h, w):
        y, x = np.mgrid[:h, :w]
        edge = np.minimum(np.minimum(y, h - 1 - y), np.minimum(x, w - 1 - x))
        weave = (kit.smooth(rng, h, w, 7) - .5) * .9 + ((x + y) % 2) * .25
        u, v = abs((x - w // 2 + step // 2) % step - step // 2), abs((y - h // 2 + step // 2) % step - step // 2)
        gem = u + v
        tone = base + weave
        tone = np.where(gem == step // 2 - 1, 20 + 3 + weave, tone)
        tone = np.where(gem < 5, 10 + 3 + weave, tone)
        tone = np.where(gem < 2, 30 + 4, tone)
        tone = np.where(edge < 8, 10 + 2.6 + weave, tone)
        tone = np.where((edge >= 3) & (edge < 6) & ((x + y) % 6 < 2), 30 + 4, tone)
        tone = np.where((edge == 7) | (edge == 1), 20 + 3.4, tone)
        return np.where(edge < 1, 1, tone)
    return paint


def fur(base=3.0, long=False):
    """누운 털의 결. 등은 밝고 배는 어둡다."""
    def paint(rng, h, w):
        y, x = np.mgrid[:h, :w]
        lock = kit.smooth(rng, h, w, 9) * .6 + kit.smooth(rng, h, w, 4) * .4
        tuft = rng.random(w + h + 8)[(x + (y * .4 + lock * 5).astype(int)) % (w + h)]
        tone = base + (lock - .5) * 2.2 + (tuft - .5) * (1.3 if long else .7)
        return tone - np.linspace(-.5, 1.1, h)[:, None]
    return paint


def tube(m, path, ramp, paint, sides=12, squash=1.0):
    """굵기가 변하는 살이나 목. path 는 (x, y, z, 반지름)."""
    path = np.array(path, float)
    at = np.linspace(0, len(path) - 1, (len(path) - 1) * 3 + 1)
    spine = np.stack([np.interp(at, range(len(path)), path[:, k]) for k in range(4)], 1)
    for _ in range(2):
        spine[1:-1] = spine[1:-1] * .5 + (spine[:-2] + spine[2:]) * .25
    rings, outs = [], []
    for i in range(len(spine)):
        way = spine[min(i + 1, len(spine) - 1), :3] - spine[max(i - 1, 0), :3]
        way /= np.linalg.norm(way)
        a = np.cross(way, (0, 0, 1.0))
        a /= max(1e-6, np.linalg.norm(a))
        b = np.cross(way, a)
        turn = [2 * math.pi * k / sides for k in range(sides + 1)]
        out = [a * math.cos(q) + b * math.sin(q) for q in turn]
        outs.append(out)
        rings.append([spine[i, :3] + (o * (1, 1, squash)) * spine[i, 3] for o in out])
    long = np.linalg.norm(np.diff(spine[:, :3], axis=0), axis=1).sum()
    sheet = m.sheet(2 * math.pi * spine[:, 3].max(), long, ramp, paint)
    n = len(spine) - 1
    for i in range(n):
        for k in range(sides):
            ids = ((i, k), (i + 1, k), (i + 1, k + 1), (i, k + 1))
            m.quad([rings[p][q] for p, q in ids], [outs[p][q] for p, q in ids], ramp, paint, sheet, [(q / sides, p / n) for p, q in ids])
    return rings


def oval(m, x, y, z, w, h, d, ramp, paint, sides=14, square=0.0):
    """둥근 살. 반지름 셋. square 는 자루처럼 네모진 정도."""
    first = len(m.faces)
    m.ball(0, 0, 0, 1, ramp, paint, sides)
    index = {f[2] for f in m.faces[first:]}
    for i in index:                                           # 물감판을 실제 크기로
        hh, ww, r, p = m.sheets[i]
        m.sheets[i] = (max(1, round(hh * h)), max(1, round(ww * (w + d) / 2)), r, p)
    for points, normals, _, _ in m.faces[first:]:
        for p, n in zip(points, normals):
            p[:] = np.sign(p) * np.abs(p) ** (1 - square)
            p[:] = x + p[0] * w, y + p[1] * h, z + p[2] * d
            n[:] = n / (w, h, d)
            n /= np.linalg.norm(n)


def roll(m, x0, x1, y, z, r, ramp=RUG, paint=None):
    """둘둘 만 양탄자. 가로로 눕는다."""
    def end(rng, h, w):
        yy, xx = np.mgrid[:h, :w]
        q = np.hypot(yy - h / 2, xx - w / 2) + np.arctan2(yy - h / 2, xx - w / 2) * .5
        return np.where(q % 4 < 1.6, 1.4, np.where(q % 8 < 4, 23, 3))
    m.log((x0, y, z), (x1, y, z), r, ramp, paint or rug(14), 10, False)
    m.coin((x0, y, z), (-1, 0, 0), r, ramp, end, 10)
    m.coin((x1, y, z), (1, 0, 0), r, ramp, end, 10)
    for x in (x0 + (x1 - x0) * .25, x0 + (x1 - x0) * .75):
        m.log((x - .025, y, z), (x + .025, y, z), r * 1.05, 'straw', kit.flat(2.4), 10, False)


def sack(m, x, y, z, r, tall, ramp='sand', top=True):
    """주둥이를 묶은 자루."""
    m.lathe(x, z, [(y, r * .82), (y + tall * .3, r), (y + tall * .68, r * .86), (y + tall * .84, r * .38)], ramp, kit.folds(5, 3, 1), 10)
    if top:
        m.lathe(x, z, [(y + tall * .82, r * .42), (y + tall * .88, r * .42)], 'bronze', kit.flat(2), 10)
        m.lathe(x, z, [(y + tall * .87, r * .34), (y + tall, r * .56)], ramp, kit.folds(4, 3.6, 1), 10)


def bale(m, x, y, z, w, h, d, ramp, rope='bronze'):
    """밧줄로 동여맨 짐 자루."""
    oval(m, x, y, z, w, h, d, ramp, kit.folds(5, 3, 1.1), 16, .34)

    def skin(a, b, c):
        p = np.array((a, b, c), float)
        p /= np.linalg.norm(p)
        p = np.sign(p) * np.abs(p) ** .66
        return p * (w * 1.02, h * 1.03, d * 1.03) + (x, y, z)
    for lean in (-.55, .55):                                    # 세로로 두 줄
        for k in range(16):
            q0, q1 = -.5 + k * math.pi * 1.2 / 16, -.5 + (k + 1) * math.pi * 1.2 / 16
            pts = [skin(lean + s, math.sin(q), -math.cos(q)) for q, s in ((q0, -.045), (q1, -.045), (q1, .045), (q0, .045))]
            out = (lean * .5, math.sin(q0), -math.cos(q0))
            m.quad(pts, out, rope, kit.flat(3 + k % 2))
    for k in range(16):                                         # 가로로 한 줄
        q0, q1 = -math.pi / 2 + k * math.pi / 16, -math.pi / 2 + (k + 1) * math.pi / 16
        pts = [skin(math.sin(q), s, -math.cos(q)) for q, s in ((q0, -.05), (q0, .05), (q1, .05), (q1, -.05))]
        m.quad(pts, (math.sin(q0), 0, -math.cos(q0)), rope, kit.flat(3 + k % 2))
