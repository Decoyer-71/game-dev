"""푸성귀 좌판 — 풀빛 줄무늬 차양 아래 배추와 무청."""
import math

import kit

TALL = 2.9


def stall(m, half, ramp, paint, sag=0.05):
    """차양을 친 좌판의 뼈대 — 뒤 기둥은 높고 앞 기둥은 낮다."""
    for sign in (-1, 1):
        for z, tall, x in ((0.10, 2.10, half), (1.12, 2.62, half - 0.10)):
            m.box(sign * x - 0.13, sign * x + 0.13, 0, 0.16, z - 0.13, z + 0.13, 'wood', kit.beam)
            m.post(sign * x, z, 0.16, tall, 0.085, False)
            m.box(sign * x - 0.12, sign * x + 0.12, tall, tall + 0.12, z - 0.12, z + 0.12, 'wood', kit.beam)
            m.box(sign * x - 0.09, sign * x + 0.09, tall + 0.12, tall + 0.20, z - 0.09, z + 0.09, 'wood', kit.beam)
        m.log((sign * half, 1.98, 0.10), (sign * (half - 0.10), 2.48, 1.12), 0.05, 'wood')
    m.log((-half, 1.98, 0.08), (half, 1.98, 0.08), 0.045, 'wood')
    m.log((-half + 0.1, 2.50, 1.12), (half - 0.1, 2.50, 1.12), 0.045, 'wood')
    wide = half - 0.10

    def cloth(u, v):
        x = (u * 2 - 1) * wide * (1 - 0.06 * max(0, v - 0.26))
        wave = math.sin(u * math.pi * 7)
        if v < 0.26:                                         # 앞으로 늘어진 단
            return x, 1.70 + 0.38 * v / 0.26 - 0.07 * abs(wave) * (1 - v / 0.26), -0.10 - 0.05 * wave * (1 - v / 0.26)
        t = (v - 0.26) / 0.74
        return x, 2.08 + 0.48 * t - sag * math.sin(math.pi * t) * (1.3 + wave * 0.5), -0.09 + 1.22 * t
    m.drape(cloth, 28, 8, wide * 2, 1.75, ramp, paint)


def build(m):
    stall(m, 1.34, 'green|paper', kit.stripes(9))
    boards = lambda r, h, w: kit.planks(r, h, w, 7, 2.6, False)
    m.box(-1.24, 1.24, 0, 0.42, 0.18, 1.05, 'wood', boards)
    for x in (-1.24, 0.36, 1.24):
        m.box(x - 0.06, x + 0.06, 0, 0.40, 0.13, 0.20, 'wood', kit.beam, 'b')
    m.box(-1.28, 1.28, 0.40, 0.50, 0.12, 0.20, 'wood', kit.beam, 'b')
    m.quad([(-1.2, 0.44, 0.2), (-1.2, 0.86, 1.04), (1.2, 0.86, 1.04), (1.2, 0.44, 0.2)], (0, 1, -0.5), 'dark', boards)
    m.quad([(-1.24, 0.4, 1.05), (-1.24, 0.9, 1.05), (-1.24, 0.42, 0.18), (-1.24, 0.4, 0.18)], (-1, 0, 0), 'wood', kit.planks)
    m.quad([(1.24, 0.4, 1.05), (1.24, 0.9, 1.05), (1.24, 0.42, 0.18), (1.24, 0.4, 0.18)], (1, 0, 0), 'wood', kit.planks)
    leaf = lambda r, h, w: 1.3 + kit.smooth(r, h, w, 4) * 3.6
    for row in range(2):                                      # 뒤에 쌓은 배추
        for k in range(5):
            m.ball(-1.0 + k * 0.29 + row * 0.12, 0.92 + row * 0.10, 0.86 + row * 0.14, 0.17, 'green', leaf, 8, 0.85)
    for k in range(4):
        m.ball(0.55 + k * 0.17, 0.88, 0.90, 0.12, 'green', leaf, 7)
    greens = kit.coarse(kit.piece('greens'))
    m.cut(greens, -0.02, 0.46, 0.20, 'green|paper|fire', 0.16, lean=0.42, edge='green')
