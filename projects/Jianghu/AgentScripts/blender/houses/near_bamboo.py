"""대숲 앞 — 굵은 대나무 두 그루와 옆으로 뻗은 댓잎."""
import math

import kit
from houses import bamboo                                        # 댓살의 빛깔을 함께 쓴다
from houses.parts_near import DUSK, FINE, Near

TALL, SEED, FIT = 4.6 * FINE, 14, False


def fan(n, u, v, reach, z):
    """마디에서 난 댓잎 한 손."""
    for k in range(6):
        a = 0.35 + k * 0.42
        long = reach * n.g.rng.uniform(0.8, 1.15)
        root, tip = n.at(u, v, z), n.at(u + math.sin(a) * long, v - math.cos(a) * long * 0.8, z - 6 + 3 * k)
        mid = (root * 0.55 + tip * 0.45) + (0, 0.03 * long * n.unit, 0)
        wide = (n.at(u + math.cos(a) * 3.4, v + math.sin(a) * 3.4, z) - root)
        for s in (-1, 1):
            n.m.quad([root, mid + s * wide, tip, mid + (0, 0.02, -2 * n.unit)], (s * 0.4, 0.7, -1), 'bamboo_cane', kit.strand(3.2 - 0.7 * s))


def grow(g):
    n = Near(g, 182, 4.6, 0.6)
    for u, r, z, joints in ((12, 9, 0, (-4, 18, 58, 100, 145, 178, 204)), (30, 5.5, 8, (-4, 32, 78, 118, 160, 204))):
        for a, b in zip(joints, joints[1:]):
            n.turn(u, [(b, r), (b - 2.5, r * 1.16), (b - 5, r), (a + 3, r * 0.95), (a, r)], 'bamboo_cane', bamboo.cane(2.4), z, 14)
    for path in ([(34, 32, 6), (62, 18, 2), (100, 30, -2), (140, 52, -2), (168, 78, -2)], [(34, 78, 6), (58, 68, 0), (84, 84, -4), (100, 104, -4)], [(18, 18, -4), (52, 6, -8), (90, 10, -8)]):
        n.rod(path, 1.5, 'bamboo_cane', kit.flat(3), 5)
        for u, v, z in path[1:]:
            fan(n, u, v, 30, z)
            fan(n, u - 14, v - 1, 24, z + 3)
