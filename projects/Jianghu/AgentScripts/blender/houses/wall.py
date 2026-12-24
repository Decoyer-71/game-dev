"""마을 담 — 회벽에 나무 기둥, 푸른 기와. 옆으로 이어 세울 수 있다."""
import numpy as np

import kit

TALL = 2.4
HALF = 246 / 115 * TALL * 0.98 / 2


def build(m):
    front, middle = 0.06, 0.34
    even = lambda r, h, w: np.repeat(np.linspace(4.4, 1.0, h)[:, None], w, 1)
    m.box(-HALF, HALF, 0, 0.14, front - 0.06, middle + 0.3, 'stone', kit.bricks(8, 24, 2.8), 'bdlr')
    m.wall(-HALF + 0.30, HALF - 0.30, 0.14, 1.75, front, None, 'plaster', lambda r, h, w: kit.coat(3.6)(r, h, w) - (kit.smooth(r, h, w, 11) > 0.68) * 1.3)
    for sign in (-1, 1):                                     # 이음새에서 반쪽 기둥 둘이 하나가 된다
        a, b = sorted((sign * HALF, sign * (HALF - 0.32)))
        m.box(a, b, 0, 1.75, front - 0.07, front + 0.1, 'wood', kit.beam, 'bd' + ('l' if sign < 0 else 'r'))
    m.box(-HALF, HALF, 1.55, 1.75, front - 0.10, front, 'wood', even, 'blr')
    m.quad([(-HALF, 1.7, front), (-HALF, 2.1, front), (HALF, 2.1, front), (HALF, 1.7, front)], (0, 0, -1), 'dark', kit.flat(1.5))
    for sign in (-1, 1):                                     # 줄의 끝을 막는 마구리
        x = sign * HALF
        m.quad([(x, 0, front), (x, 2.1, front), (x, 2.1, middle + .3), (x, 0, middle + .3)], (sign, 0, 0), 'plaster', kit.coat(3.2))
        m.quad([(x, 2.02, -.20), (x, 2.44, middle), (x, 2.44, middle), (x, 2.02, middle * 2 + .20)], (sign, 0, 0), 'dark', kit.flat(1.6))
    y = m.roof(HALF, HALF, -0.22, middle, middle, 2.02, 0.42, 0.0, 'teal', HALF * 2 / 13, 0.30, gable=0, ends=False, radius=0.115, fine=0.8)
    m.box(-HALF, HALF, y - 0.05, y + 0.18, middle - 0.12, middle + 0.12, 'teal', lambda r, h, w: np.where((np.arange(w) % max(1, round(w / 13)))[None] < 1, 0.6, even(r, h, w)), 'blr')
