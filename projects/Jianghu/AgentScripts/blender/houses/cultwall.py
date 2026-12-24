"""천마신교의 담 — 여장을 두른 검은 돌담. 옆으로 이어 세운다."""
import kit

TALL = 3.0
HALF = 2.2


def build(m):
    front, back = 0.0, 0.78
    m.box(-HALF, HALF, 0, 0.34, front - 0.06, back, 'onyx', kit.bricks(16, 40, 3.4), 'bdlr')
    m.wall(-HALF, HALF, 0.34, 2.20, front, None, 'onyx', kit.bricks(15, 33, 2.6))
    for sign in (-1, 1):
        x = sign * HALF
        m.quad([(x, 0, front), (x, 2.2, front), (x, 2.2, back), (x, 0, back)], (sign, 0, 0), 'onyx', kit.bricks(15, 33, 2.6))
    m.box(-HALF, HALF, 2.18, 2.34, front - 0.10, back + 0.06, 'door', kit.beam, 'blr')
    count = 4
    step = HALF * 2 / count
    for k in range(count):
        x = -HALF + step * (k + 0.5)
        m.box(x - 0.34, x + 0.34, 2.34, 2.86, front - 0.02, front + 0.36, 'onyx', kit.smoothstone(3.0), 'd')
        m.box(x - 0.38, x + 0.38, 2.86, 3.00, front - 0.06, front + 0.40, 'onyx', kit.smoothstone(4.0), 'd')
    m.quad([(-HALF, 2.34, front), (-HALF, 2.34, back), (HALF, 2.34, back), (HALF, 2.34, front)], (0, 1, 0), 'onyx', kit.bricks(12, 30, 3.8))
