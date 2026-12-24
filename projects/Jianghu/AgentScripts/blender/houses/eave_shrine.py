"""사당의 앞 처마 — 푸른 기와와 붉은 공포. 무대 앞쪽 위에 걸린다."""
import numpy as np

import kit

TALL = 3.0


def build(m):
    half, top = 7.6, 1.45                                        # 옛 그림은 15.7m 너비, 기와는 위에서 3분의 1 자리에 걸렸다
    m.ridge(5.4, 2.62, 1.55, 'blue', size=0.9)
    m.roof(half, 5.5, -0.35, 1.5, 1.5, top + 0.28, 0.85, 0.75, 'blue', 0.36, 0.32, radius=0.115)
    m.box(-6.1, 6.1, top - 0.05, top + 0.22, 0.42, 0.72, 'red', kit.beam)
    m.box(-5.9, 5.9, top - 0.52, top - 0.28, 0.50, 0.74, 'red', kit.beam)
    for x in np.linspace(-5.4, 5.4, 7):
        m.bracket(x, top - 0.32, 0.52, 'red', 'gold', 1.35)
        m.box(x - 0.13, x + 0.13, top - 0.72, top - 0.25, 0.44, 0.74, 'red', kit.beam)
        m.ball(x, top - 0.76, 0.58, 0.11, 'gold', kit.lacquer)
    for a, b in zip(np.linspace(-5.4, 5.4, 7), np.linspace(-5.4, 5.4, 7)[1:]):      # 공포 사이의 꽃창
        m.box(a + 0.3, b - 0.3, top - 0.28, top - 0.05, 0.62, 0.68, 'dark', kit.beam)
