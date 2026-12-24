"""천마신교의 성화대 — 삼층 검은 돌탑 꼭대기에 꺼지지 않는 불."""
import kit

TALL = 7.6


def build(m):
    middle, rock = 1.75, kit.smoothstone(3.2)
    m.prism(0, middle, 8, 1.96, 1.96, 0, 0.30, 'onyx', kit.cracked(3.2, 1), True)
    m.prism(0, middle, 8, 1.78, 1.78, 0.30, 0.56, 'onyx', rock, True)
    y, body = 0.56, 1.30
    for k, tall in enumerate((1.70, 1.25, 1.05)):
        m.prism(0, middle, 8, body, body * 0.95, y, y + tall, 'onyx', kit.bricks(16, 28, 2.8))
        m.prism(0, middle, 8, body * 1.02, body * 1.04, y + tall - 0.30, y + tall - 0.16, 'door', kit.flat(3))
        m.prism(0, middle, 8, body * 1.06, body * 1.10, y + tall - 0.10, y + tall, 'gold', kit.flat(3), True)
        y += tall
        m.stone_eave(0, middle, 8, body * 1.12, body * 1.46, body * 0.84, y, 0.30, 'soot', 6)
        y += 0.28
        body *= 0.80
    m.box(-0.40, 0.40, 0.56, 1.70, middle - 1.32, middle - 1.12, 'night', kit.flat(1), 'bd')
    m.arch(0, 0.40, 0.56, 1.40, 0.34, middle - 1.30, 0.16, 'door', 0.13, 0.06, 8)
    # 불그릇과 불
    m.lathe(0, middle, [(y - 0.1, .40), (y + 0.12, .34), (y + 0.22, .30), (y + 0.42, .66), (y + 0.62, .84), (y + 0.70, .86), (y + 0.71, .70)], 'bronze', kit.lacquer, 12)
    m.lathe(0, middle, [(y + 0.60, .72), (y + 0.62, .004)], 'fire', kit.flat(1.4), 12)              # 달아오른 숯
    for k in range(14):
        a, r = k * 2.4, 0.16 + 0.035 * k
        m.ball(r * kit.np.cos(a), y + 0.62, middle + r * kit.np.sin(a), 0.10, ('fire', 'night')[k % 2], kit.flat(2.2), 6)
    for x, z, tall in ((0, 0.05, 1.50), (-.40, -.10, .95), (.40, -.06, 1.05), (.04, -.38, .80)):        # 타오르는 불은 게임이 피운다(Blaze.cs)
        m.blaze(x, y + 0.58, middle + z, tall)
