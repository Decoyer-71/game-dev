"""은고 앞 — 쇠사슬에 매달린 금 자물쇠."""
import numpy as np

import kit
from houses.parts_near import DUSK, FINE, Near

TALL, SEED, FIT = 3.4 * FINE, 27, False


def link(n, u, v, way, long, wide, r, flat, turns=15):
    """사슬 고리 하나. flat 이면 옆으로 누워 다음 고리에 걸린다."""
    ring = []
    for a in np.linspace(0, 2 * np.pi, turns):
        s, c = np.sin(a) * wide, np.cos(a) * long
        ring.append((u + np.sin(way) * c + (0 if flat else np.cos(way) * s), v + np.cos(way) * c - (0 if flat else np.sin(way) * s), s if flat else 0))
    n.rod(ring, r, 'blue', kit.flat(2.6), 7)


def grow(g):
    n = Near(g, 200, 3.4, 1.2)
    for s in (-1, 1):
        for k in range(20):                                        # 천장에서 팽팽하게 내려온 두 줄 — 싸움 시야에서도 사슬 끝이 보이지 않는다
            link(n, 100 + s * (21 + 3.6 * k), 112 - 17.5 * k, s * -0.2, 13, 7.5, 3.0, k % 2 == 1, 11)
    shackle = [(100 + 23 * np.sin(a), 124 - 20 * np.cos(a), 0) for a in np.linspace(-np.pi / 2, np.pi / 2, 11)]
    n.rod([(77, 142, 0)] + shackle + [(123, 142, 0)], 4.6, 'gold', kit.flat(3.4))
    outline = [(56, 134), (72, 134), (76, 140), (124, 140), (128, 134), (144, 134), (156, 148), (156, 170), (140, 184), (126, 186), (122, 196), (78, 196), (74, 186), (60, 184), (44, 170), (44, 148)]
    middle = n.at(100, 164, -13)
    front = [n.at(u, v, -11) for u, v in outline]
    back = [n.at(u, v, 11) for u, v in outline]
    for i in range(len(outline)):
        j = (i + 1) % len(outline)
        side = (front[i] + front[j]) / 2 - middle
        n.m.quad([front[i], back[i], back[j], front[j]], side / np.linalg.norm(side), 'gold', kit.flat(2.6))
        n.m.quad([middle, front[i], (front[i] + front[j]) / 2, front[j]], (0, 0.2, -1), 'gold', kit.flat(3.0))
        n.m.log(front[i] - (0, 0, .01), front[j] - (0, 0, .01), 2.8 * n.unit, 'gold', kit.flat(4.2), 6, True)
    for s in (-1, 1):                                              # 구름 무늬
        curl = [(100 + s * (30 + (15 - 2.1 * a) * np.cos(a)), 162 - (15 - 2.1 * a) * np.sin(a), -14) for a in np.linspace(0, 5.4, 15)]
        n.rod(curl, 2.0, 'gold', kit.flat(4.4), 6)
    n.ball(100, 157, 6.5, 'night', -14, 1.0, kit.flat(1))
    n.box(97, 103, 158, 176, -17, -13, 'night', kit.flat(1))
