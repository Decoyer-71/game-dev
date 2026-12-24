"""층층이 벼린 화강암 절벽과 벼랑 끝의 노송."""
import numpy as np

import kit
from houses.rock import crown, facet, finish, grain

TALL = 8
THRIFTY = False
STONE = 'rockpeak_granite|rockpeak_lichen'
kit.RAMPS['rockpeak_granite'] = [(27, 35, 51), (55, 70, 93), (87, 103, 127),
                                (137, 141, 152), (194, 187, 183), (242, 228, 207)]
kit.RAMPS['rockpeak_lichen'] = [(41, 50, 46), (66, 71, 53), (94, 99, 67),
                               (129, 132, 87), (164, 166, 112), (202, 197, 148)]
kit.RAMPS['rockpeak_pine'] = [(9, 20, 32), (15, 35, 44), (25, 55, 58),
                             (41, 78, 74), (60, 101, 88), (104, 139, 111)]


def at(x, row, z):
    return np.array([(x-123) / 54, kit.up((432-row) / 54, z / 54), z / 54])


def spire(m, x, row, width, depth, base, spread, rake):
    # 작은 봉우리의 뿌리는 뒤 봉우리의 옆구리에 묻는다.
    top, foot = [], []
    for u, v in [(-.5, .39), (-.29, 0), (.13, .03), (.5, .45), (.33, .95), (-.24, .86)]:
        z = depth + v * width * .65
        top.append(at(x + u*width, row + rake*(.5-u) + (1-v)*width*.17, z))
        foot.append(((base + u*spread - 123)/54, 0, (depth * .45 + v*spread*.64)/54))
    for i, shade in zip([-1, 0, 1, 2, 3], [2.2, 4.3, 3.6, 2.3, 1.4]):
        if i == -1 and depth >= 49:
            continue
        facet(m, [foot[i], top[i], top[i+1], foot[i+1]], STONE,
              grain(shade, 0, i in (0, 1, 2), True, True))
    crown(m, top, STONE, grain(4.9, .45, True))


def needles(base):
    def paint(rng, h, w):
        tone = base + (kit.smooth(rng, h, w, 3) - .5)*2.6 + (rng.random((h,w))-.5)*1.7
        tone[-1] = .2
        return tone
    return paint


def pine(m):
    for path in [[(129, 239, 74, 4), (165, 202, 38, 4), (183, 197, 37, 3),
                  (191, 186, 39, 3), (175, 174, 41, 2), (187, 148, 45, 1)],
                 [(165, 202, 38, 3), (151, 186, 31, 1)],
                 [(191, 186, 39, 2), (214, 191, 31, 1)],
                 [(175, 174, 41, 2), (210, 162, 42, 1)]]:
        last = None
        for x, y, z, r in path:
            ring = [at(x-r, y-r*.55, z), at(x+r, y+r*.55, z), at(x, y, z+2*r)]
            if last:
                for i in (-1, 0):
                    facet(m, [last[i], ring[i], ring[i+1], last[i+1]], 'old', grain(2-i, rim=True))
            last = ring
    for x, y, z, width in [(142, 185, 29, 57), (217, 191, 29, 55),
                           (168, 158, 38, 62), (210, 162, 39, 64), (181, 144, 43, 55)]:
        outer, inner = [], []
        for u, v in [(-.52, .3), (-.28, 0), (.16, -.04), (.51, .3), (.23, .6), (-.27, .54)]:
            outer.append(at(x+width*u, y+m.rng.uniform(4, 11), z+width*v*.87))
            inner.append(at(x+width*u*.49, y-6+u*6, z+width*(.13+v*.44)))
        for i in (-1, 0, 1, 2, 3, 4):
            facet(m, [outer[i], inner[i], inner[(i+1)%6], outer[(i+1)%6]],
                  'rockpeak_pine', needles(2.35-.16*i))
        crown(m, inner, 'rockpeak_pine', needles(3.3))


def build(m):
    for spec in [
            (140, 0, 35, 106, 119, 123, 36), (111, 68, 17, 96, 94, 54, 17),
            (138, 63, 74, 71, 119, 156, 38), (84, 138, 15, 69, 69, 58, 21),
            (120, 102, 38, 56, 88, 89, 45), (70, 211, 34, 49, 57, 56, 24),
            (137, 222, 56, 39, 131, 108, 28), (192, 259, 21, 65, 199, 61, -21),
            (94, 279, 66, 23, 87, 117, 14), (184, 311, 35, 10, 181, 88, -5),
            (41, 343, 44, 7, 34, 68, 12), (119, 342, 51, 6, 127, 108, 9),
            (215, 344, 26, 9, 214, 63, 16), (81, 387, 37, 0, 77, 56, 10)]:
        spire(m, *spec)
    pine(m)
    finish(m, TALL, 247 / 432)

