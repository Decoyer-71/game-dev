"""신교 앞 — 금술로 묶은 붉은 휘장. 밑단에 금빛 불꽃을 수놓았다."""
import numpy as np

import kit
from houses.parts_near import DUSK, FINE, Near

TALL, SEED, FIT = 4.0 * FINE, 25, False


def grow(g):
    n = Near(g, 116, 4.0, 1.4)
    hem = kit.folds(9, 3.0, 1.9)

    def silk(rng, h, w):
        tone = hem(rng, h, w)
        y, x = np.mgrid[0:h, 0:w]
        lick = 5 + 5 * np.abs(np.sin(x * 0.42)) + 2 * np.sin(x * 1.1)          # 밑단의 불꽃 무늬
        low = h - 1 - y
        tone[(low < 2) | ((low > 3) & (low < lick) & (low > lick - 3))] = 14
        return tone

    def edge(v):
        """그 높이에서 천의 오른쪽 끝(칸)."""
        return np.interp(v, (-260, 0, 30, 62, 74, 120, 170, 200), (150, 116, 92, 40, 36, 50, 66, 80))

    def cloth(u, k):
        v = 200 - 460 * k                                        # 싸움 시야에서도 위 끝이 보이지 않게 천장까지 올린다
        deep = 9 * np.sin(u * 30) * np.interp(v, (-260, 0, 60, 74, 200), (1.2, 1, 0.35, 0.25, 1.1))
        return n.at(-4 + (edge(v) + 4) * u, v, deep - 10 * np.sin(np.pi * u))
    n.m.drape(cloth, 34, 40, 150 * n.unit, 460 * n.unit, 'red|gold', silk)
    ring = [(17 + 24 * np.sin(a), 70 + 5 * np.sin(a), -4 - 18 * np.cos(a)) for a in np.linspace(0, 2 * np.pi, 17)]
    n.rod(ring, 3.6, 'gold', kit.flat(3.6))
    for a in np.arange(6) * np.pi / 3:
        n.ball(27 + 7 * np.sin(a), 70 - 7 * np.cos(a), 4.2, 'gold', -24)
    n.ball(27, 70, 5, 'red', -27)
    n.rod([(27, 78, -24), (27, 102, -25)], 1.6, 'gold')
    n.tassel(27, 106, 42, 'gold', -25)
