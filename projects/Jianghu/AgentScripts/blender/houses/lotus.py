"""물에 뜬 연잎과 연꽃 — 한 송이는 피고 한 송이는 봉오리다."""
import math

import numpy as np

import kit

TALL, SEED, FIT = 0.7, 258, False
kit.RAMPS['lotus_pad'] = [(12, 48, 30), (20, 76, 42), (34, 108, 50), (62, 142, 58), (112, 176, 70), (176, 214, 104)]
kit.RAMPS['lotus_petal'] = [(150, 38, 88), (196, 62, 116), (228, 98, 146), (246, 144, 176), (252, 190, 206), (255, 228, 232)]


def veins(rng, h, w):
    y, x = np.mgrid[0:h, 0:w]
    a = np.arctan2(y - h / 2 + 0.5, x - w / 2 + 0.5)
    r = np.hypot((y + 0.5) / h - 0.5, (x + 0.5) / w - 0.5) * 2
    return 2.4 + (np.cos(a * 11) > 0.82) * 1.6 + (r > 0.84) * 1.0 + (kit.smooth(rng, h, w, 5) - 0.5) * 1.2 - (r < 0.12) * 2


def blush(rng, h, w):
    return np.linspace(4.6, 1.4, h)[:, None] * -1 + 7.4 + rng.random((1, w)) * 0.8 - 0.4


def pad(m, x, y, z, r, tip, notch):
    """한쪽이 갈라진 둥근 잎. 가장자리가 살짝 들린다."""
    n = 14
    sheet = m.sheet(r * 2, r * 2, 'lotus_pad', veins)
    rim = [notch + 0.16 + (2 * math.pi - 0.32) * k / n for k in range(n + 1)]
    spot = lambda a, s: (x + math.sin(a) * r * s, y + 0.045 * s ** 3 + tip * math.sin(a + 1) * s * r, z + math.cos(a) * r * s)
    uv = lambda a, s: (0.5 + 0.5 * s * math.sin(a), 0.5 + 0.5 * s * math.cos(a))
    for a, b in zip(rim, rim[1:]):
        for lo, hi in ((0.0, 0.55), (0.55, 1.0)):
            m.quad([spot(a, lo), spot(a, hi), spot(b, hi), spot(b, lo)], (0, 1, -0.15), 'lotus_pad', veins, sheet, [uv(a, lo), uv(a, hi), uv(b, hi), uv(b, lo)])
        p, q = np.array(spot(a, 1.0)), np.array(spot(b, 1.0))
        m.quad([p - (0, 0.022, 0), p, q, q - (0, 0.022, 0)], (math.sin(a), 0, math.cos(a)), 'lotus_pad', kit.flat(1))


def petal(m, at, a, open_, long, wide):
    """안쪽으로 오목한 꽃잎."""
    out, side, at = np.array((math.sin(a), 0, math.cos(a))), np.array((math.cos(a), 0, -math.sin(a))), np.array(at, float)
    line = [at + out * long * (0.10 + open_ * s ** 0.8) + (0, long * (1 - open_ * 0.75) * s, 0) for s in (0, 0.35, 0.7, 1.0)]
    half = [wide * k for k in (0.30, 0.95, 0.80, 0.03)]
    sheet = m.sheet(wide * 2, long, 'lotus_petal', blush)
    for turn in (1, -1):
        for k in range(3):
            for s in (-1, 1):
                p, q = line[k], line[k + 1]
                lift = -out * 0.012 * turn
                e0, e1 = p + side * s * half[k] - out * half[k] * 0.35, q + side * s * half[k + 1] - out * half[k + 1] * 0.35
                m.quad([p + lift, q + lift, e1 + lift, e0 + lift], tuple(-out * turn * 0.8 + np.array((0, 0.7 * turn if turn > 0 else 0.2, 0)) + side * s * 0.3 * turn), 'lotus_petal', blush, sheet, [(0.5, k / 3), (0.5, (k + 1) / 3), (0.5 + s * 0.5, (k + 1) / 3), (0.5 + s * 0.5, k / 3)])


def grow(g):
    m = g.model
    for x, y, z, r, tip, notch in ((-0.36, 0.03, 0.42, 0.34, 0.05, 2.4), (0.34, 0.04, 0.46, 0.31, -0.06, 3.6), (0.02, 0.02, 0.06, 0.29, 0.04, 3.1), (-0.52, 0.02, -0.02, 0.20, 0.03, 0.8), (0.56, 0.02, 0.0, 0.18, 0.03, 5.2)):
        pad(m, x, y, z, r, tip, notch)
    m.log((0.16, 0, 0.12), (0.17, 0.26, 0.10), 0.022, 'lotus_pad', kit.flat(2), 6)
    for count, open_, long, wide, turn in ((9, 0.95, 0.25, 0.080, 0.0), (8, 0.66, 0.26, 0.078, 0.35), (6, 0.36, 0.24, 0.070, 0.1)):
        for k in range(count):
            petal(m, (0.17, 0.26, 0.10), turn + k * 2 * math.pi / count, open_, long, wide)
    m.lathe(0.17, 0.10, [(0.27, 0.035), (0.34, 0.060), (0.355, 0.058), (0.356, 0.002)], 'gold', kit.knurl, 10)
    m.log((-0.20, 0, 0.22), (-0.22, 0.40, 0.20), 0.020, 'lotus_pad', kit.flat(2), 6)
    for k in range(6):
        petal(m, (-0.22, 0.39, 0.20), k * math.pi / 3, 0.16, 0.27, 0.072)
    m.lathe(-0.22, 0.20, [(0.39, 0.03), (0.47, 0.066), (0.56, 0.050), (0.65, 0.004)], 'lotus_petal', blush, 10)
