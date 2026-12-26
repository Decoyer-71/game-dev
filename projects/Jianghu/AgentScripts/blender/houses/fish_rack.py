"""생선 덕장 — 가로대 둘에 꿰어 말리는 생선과 아래에 받친 광주리."""
import kit
from houses.fish_stall import even, hung

TALL = 1.7
THRIFTY = False


def build(m):
    for s in (-1, 1):
        m.log((1.2 * s, 0, .02), (1.2 * s, 1.78, .34), .055, 'wood', kit.pole, 8, True, .85)
        m.log((1.2 * s, 0, .68), (1.2 * s, 1.78, .36), .055, 'wood', kit.pole, 8, True, .85)
        m.log((1.2 * s, 1.52, .26), (1.2 * s, 1.64, .44), .085, 'straw', kit.knurl, 8)
        m.log((1.2 * s, .84, .16), (1.2 * s, .84, .54), .04, 'log', kit.pole, 7)
    m.log((-1.42, 1.62, .35), (1.42, 1.62, .35), .045, 'log', kit.pole, 8)
    m.log((-1.34, .90, .16), (1.34, .90, .16), .036, 'log', kit.pole, 8)
    for j in range(9):
        hung(m, -1.0 + j * .25, 1.59, .35, .42 + .05 * (j % 3), ('log', 'bronze', 'iron')[j % 3])
    for j in range(8):
        hung(m, -.92 + j * .26, .87, .16, .30 + .04 * (j % 2), ('bronze', 'log')[j % 2])
    m.lathe(.2, .40, [(0, .24), (.10, .32), (.17, .34)], 'straw', kit.knurl, 14)
    m.coin((.2, .14, .40), (0, 1, 0), .30, 'old', kit.flat(2), 14)
    even(m, TALL)
