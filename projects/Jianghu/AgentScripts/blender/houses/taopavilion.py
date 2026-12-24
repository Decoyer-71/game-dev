"""화산의 육각정 — 흰 돌난간을 두른 육각 기단, 검붉은 기둥, 흰 회마루."""
import math

import numpy as np

import kit

TALL = 5.6


def around(middle, r, k):
    """여섯 귀. 0 과 1 사이가 정면."""
    a = math.radians(-30 + 60 * k)
    return math.sin(a) * r, middle - math.cos(a) * r


def build(m):
    middle, base = 1.55, 0.46
    m.prism(0, middle, 6, 1.84, 1.84, 0, 0.24, 'white', kit.smoothstone(3.4))
    m.prism(0, middle, 6, 1.76, 1.76, 0.24, base, 'white', kit.smoothstone(2.8))
    for k in range(6):
        a, b = around(middle, 1.84, k), around(middle, 1.84, k + 1)
        m.quad([(a[0], .24, a[1]), (0, .24, middle), (0, .24, middle), (b[0], .24, b[1])], (0, 1, 0), 'white', kit.flat(3))
        a, b = around(middle, 1.76, k), around(middle, 1.76, k + 1)
        m.quad([(a[0], base, a[1]), (0, base, middle), (0, base, middle), (b[0], base, b[1])], (0, 1, 0), 'white', kit.bricks(12, 24, 2.4))
    for k in range(6):
        (x0, z0), (x1, z1) = around(middle, 1.66, k), around(middle, 1.66, k + 1)
        long_, a = math.hypot(x1 - x0, z1 - z0), math.atan2(z1 - z0, x1 - x0)
        first = len(m.faces)
        m.balustrade(0, long_, base, 0, 2, 0.58, 'white', kit.cloud(11, 24))
        turn_faces(m, first, a, x0, z0)
        x, z = around(middle, 1.36, k)                                      # 기둥
        m.pillar(x, z, base, 3.86, 0.125, 'door', None, 'white', 0.16)
        (x0, z0), (x1, z1) = around(middle, 1.36, k), around(middle, 1.36, k + 1)
        long_ = math.hypot(x1 - x0, z1 - z0)
        first = len(m.faces)
        m.box(0, long_, 3.48, 3.62, -0.06, 0.06, 'door', kit.beam)
        m.box(0, long_, 3.18, 3.26, -0.04, 0.04, 'door', kit.beam)
        for j in range(5):
            x = long_ * (j + 0.5) / 5
            m.box(x - 0.025, x + 0.025, 3.26, 3.48, -0.03, 0.03, 'door', kit.beam, 'bdt')
        for sign, x in ((1, 0.12), (-1, long_ - 0.12)):
            m.brace(x, 3.18, 0, sign, 0.30, 0.30, 'door', 0.035, 4)
        turn_faces(m, first, a, x0, z0)
    y = m.many_roof(0, middle, 6, 1.88, 0.14, 3.66, 0.98, 0.34, 'slate', 'white', 'log', 0.25, 0.29, 0.082, 'door', (0.085, 0.14))
    m.lathe(0, middle, [(y - 0.12, .26), (y + 0.02, .27), (y + 0.06, .19), (y + 0.16, .23), (y + 0.26, .20), (y + 0.30, .12), (y + 0.40, .16), (y + 0.52, .13), (y + 0.58, .06), (y + 0.68, .09), (y + 0.86, .003)], 'log', kit.lacquer, 10)


def turn_faces(m, first, a, x, z):
    """x 를 따라 지은 것을 a 만큼 돌려 (x, z) 에 옮긴다."""
    spin = np.array(((math.cos(a), 0, -math.sin(a)), (0, 1, 0), (math.sin(a), 0, math.cos(a))))
    for k in range(first, len(m.faces)):
        corners, normals, sheet, uv = m.faces[k]
        m.faces[k] = ([spin @ p + (x, 0, z) for p in corners], [spin @ n for n in normals], sheet, uv)
