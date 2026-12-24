"""객잔 앞 — 붉은 기둥과 도리, 도리 끝에 매단 등롱."""
import kit
from houses.parts_near import DUSK, FINE, Near

TALL, SEED, FIT = 4.2 * FINE, 11, False


def grow(g):
    n = Near(g, 104, 4.2, 0.6)
    n.box(2, 25, 0, 200, -11, 11, 'red', kit.coat(3, 0.5))
    for v in (72, 162):
        n.box(0, 27, v - 6, v + 5, -13, 13, 'iron', kit.studs)
    n.box(0, 29, 188, 200, -15, 15, 'stone', kit.smoothstone(3))
    n.box(0, 104, 4, 18, -8, 8, 'red', kit.coat(3, 0.4))
    n.box(98, 106, 2, 21, -10, 10, 'gold', kit.lacquer)
    for u, v in ((25, 60), (36, 50), (47, 40), (58, 30)):                   # 까치발 — 계단처럼 물린다
        n.box(u, u + 13, 18, v, -4, 4, 'red', kit.beam)
        n.box(u + 1, u + 14, v - 4, v, -5, 5, 'gold', kit.flat(3))
    n.rod([(82, 18, 0), (82, 38, 0)], 1.4, 'iron')
    n.turn(82, [(77, 9), (73, 13), (62, 17), (52, 17), (43, 13), (39, 9)], 'red', kit.folds(9, 3.6, 1.6))
    for a, b, r in ((80, 75, 10), (41, 37, 10)):
        n.turn(82, [(a, r * 0.8), ((a + b) / 2, r), (b, r * 0.6)], 'gold', kit.lacquer)
    n.tassel(82, 83, 20, 'red')
