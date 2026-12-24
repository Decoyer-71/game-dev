"""갈림길의 두 이정표와 새끼줄 매듭."""
import numpy as np

import kit

TALL = 2.1


def board(rng, h, w):
    tone = kit.beam(rng, h, w, 3.15)
    tone[:, 0] = tone[-1] = 0
    tone[1, 1:-1] = 4
    tone[h // 2, :w // 4] = 1
    tone[-4, -7:] = 2
    return tone


def build(m):
    m.box(-.11, .11, 0, 2.213, .126, .35, 'wood', kit.beam)
    m.prism(0, .238, 4, .16, .102, 2.20, 2.27, 'log', kit.rings, True, True)
    for y in (.62, 2.045):
        for i in range(3):
            m.block((0, y + .053*i, .23), (.268, .055, .266),
                    lean=(5, -7, 3)[i], ramp='log', paint=kit.beam)
        m.log((-.09, y-.024, .083), (.07, y+.15, .083), .026, 'straw', kit.pole, 5, False)
    for s, y in ((-1, 1.84), (1, 1.36)):
        # 한 널에서 화살촉을 깎아 나뭇결이 이어진다.
        tone = board(m.rng, 16, 47)
        for row in range(16):
            edge = 39 + min(row, 15-row)
            tone[row, edge+1:] = -1
            tone[row, edge] = 0
            tone[row, edge-1] = 5 if row < 8 else 2
        tone[7:9, :4] = -1
        m.cut(tone, s*.16, y-.166, .035, 'log', .102, flip=s < 0, edge='wood')
        for dy in (-.078, .078):
            m.box(-.035, .035, y+dy-.032, y+dy+.032, 0, .04, 'bronze', kit.disc)
    for x, r in ((-.19, .14), (.18, .16), (.286, .075)):
        m.prism(x, .17, 6, r, r*.59, 0, r*1.36, 'stone', kit.smoothstone(2.5), True, True)
