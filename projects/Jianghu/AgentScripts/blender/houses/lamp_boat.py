"""등 단 뜸배 — 뜸배(boat2)의 이물에 등대를 세우고 뜸 앞뒤에 등을 달았다. 물에 비치라고 짓는다."""
import kit
from houses import boat2

TALL = 2.6
THRIFTY = False


def build(m):
    boat2.build(m)
    z = .78
    m.log((-2.35, .42, z), (-2.35, 1.86, z), .045, 'wood', kit.pole, 8, True, .8)
    m.log((-2.42, 1.80, z), (-1.78, 1.86, z), .03, 'wood', kit.pole, 7)
    m.lamp(-1.86, 1.52, z, .20, 'red', 'gold', 'red')
    m.lamp(-.36, 1.34, .30, .16, 'gold', 'bronze', 'red')
    m.lamp(1.95, 1.34, .30, .16, 'gold', 'bronze', 'red')
    # 뱃전에 걸친 그물과 통
    m.lathe(-1.25, z, [(.42, .15), (.62, .18), (.80, .16)], 'log', kit.planks, 12)
    m.lathe(-1.25, z, [(.56, .182), (.61, .184)], 'straw', kit.knurl, 12)
