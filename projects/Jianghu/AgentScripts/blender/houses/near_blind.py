"""찻방 앞 — 금실로 엮은 자줏빛 발. 밑에 매듭 술이 달렸다."""
import kit
from houses.parts_near import DUSK, FINE, Near

kit.RAMPS['near_plum'] = [(38, 8, 34), (66, 14, 58), (100, 26, 84), (134, 40, 108), (166, 62, 132), (200, 98, 164)]
TALL, SEED, FIT = 3.6 * FINE, 28, False


def grow(g):
    n = Near(g, 164, 3.6, 1.6)
    n.box(2, 162, 4, 14, -5, 5, 'wood', kit.beam)
    for u in (0, 150):
        n.box(u, u + 14, 0, 22, -7, 7, 'wood', kit.coat(3, 0.3))
    for u in (42, 122):
        n.rod([(u, 2, -6), (u, 26, -6)], 2.4, 'gold')
        n.ball(u, 20, 4.5, 'gold', -7)
    for u in (18, 146):                                          # 천장에 매단 줄. 싸움 시야에서도 끝이 보이지 않는다
        n.rod([(u, 6, 0), (u, -260, 0)], 2.6, 'gold', kit.flat(3.0), 6)
    for k in range(20):                                          # 발살 하나하나가 둥글다
        v = 28 + k * 5
        n.rod([(26, v, 0), (138, v, 0)], 2.6, 'near_plum', kit.flat(2.4 + (k * 7 % 3) * 0.6), 7)
    for u in (26, 138):
        n.box(u - 4, u + 4, 24, 128, -4, 4, 'gold', kit.knurl)
    for u in (42, 82, 122):
        n.rod([(u, 24, -4), (u, 130, -4)], 1.4, 'gold', kit.flat(4), 5)
    n.rod([(20, 136, 0), (144, 136, 0)], 10, 'near_plum', kit.pole, 12)
    for u in (23, 141):
        n.rod([(u - 4, 136, 0), (u + 4, 136, 0)], 11.5, 'gold', kit.flat(3.4), 12)
    n.rod([(82, 146, -6), (82, 154, -6)], 1.4, 'gold')
    for u, v in ((76, 158), (88, 158), (82, 153), (82, 164)):
        n.ball(u, v, 4.2, 'gold', -6)
    n.tassel(82, 170, 28, 'gold', -6)
