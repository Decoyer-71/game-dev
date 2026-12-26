"""상단의 천막. 앞자락을 장대로 들어 올려 안이 보인다."""
import numpy as np

import kit
from houses.parts_west import RUG, rug, sack

THRIFTY = False


def pavilion(m, stripes, rugs, count=14):
    half, front, back, top = 1.95, .95, 2.85, 2.75
    mid = (front + back) / 2
    # 뒷벽과 옆벽
    m.quad([(-half, 0, back), (-half, 1.45, back), (half, 1.45, back), (half, 0, back)], (0, 0, -1), 'night', kit.folds(9, 2.6, .8))
    for s in (-1, 1):
        m.quad([(s * half, 0, back), (s * half, 1.45, back), (s * half, 1.45, front), (s * half, 0, front)], (s, 0, 0), stripes, kit.stripes(6, 2, 2.8))
        m.quad([(s * (half - .02), 0, front), (s * (half - .02), 1.45, front), (s * (half - .02), 1.45, back), (s * (half - .02), 0, back)], (-s, 0, 0), 'night', kit.folds(4, 2.8, .8))

    # 지붕 — 앞뒤 비탈과 옆 비탈. 가운데가 처진다
    def slope(sign):
        def at(u, v):
            edge, crest = half + .12, .85
            x = (u * 2 - 1) * (edge + (crest - edge) * v)
            return x, 1.42 + (top - 1.42) * (v ** 1.25) - .05 * np.sin(np.pi * u * 3) ** 2 * (1 - v), mid - sign * (1 - v) * (mid - front + .10)
        return at
    m.drape(slope(1), 14, 6, half * 2.1, 1.75, stripes, kit.stripes(count, 2, 3.4), False)
    m.drape(lambda u, v: slope(-1)(1 - u, v), 6, 3, half * 2.1, 1.75, stripes, kit.stripes(count, 2, 2.4), False)
    for s in (-1, 1):
        def hip(u, v, s=s):
            edge, crest = half + .12, .85
            deep = (mid - front + .10) * max(1 - v, .03)      # 0 이면 꼭대기의 면이 점이 되어 결이 깨지고, 게임 화면이 하얗게 번진다
            return s * (edge + (crest - edge) * v), 1.42 + (top - 1.42) * (v ** 1.25), mid + s * (u * 2 - 1) * deep
        m.drape(hip, 6, 5, 2.1, 1.75, stripes, kit.stripes(6, 2, 3.0), False)
    m.log((-.92, top, mid), (.92, top, mid), .05, 'log', kit.pole, 7)
    for x in (-.86, .86):
        m.log((x, top - .1, mid), (x, top + .22, mid), .035, 'log', kit.pole, 6)
        m.quad([(x, top + .04, mid), (x, top + .22, mid), (x + .30, top + .13, mid - .02), (x + .30, top + .11, mid - .02)], (0, 0, -1), 'red', kit.folds(2))

    # 들어 올린 앞자락
    def awning(u, v):
        return (u * 2 - 1) * (half - .15), 1.62 - .17 * (1 - v) - .06 * np.sin(np.pi * u) * (1 - v) + .012 * np.cos(u * 44), .10 + (front - .02) * v
    m.drape(awning, 14, 4, half * 1.85, .95, stripes, kit.stripes(count - 1, 2, 3.6))
    for x in (-half + .22, half - .22):
        m.log((x, 0, .16), (x, 1.50, .16), .045, 'log', kit.pole, 6)
        m.log((x + np.sign(x) * .42, .02, -.22), (x, 1.46, .16), .014, 'straw', kit.flat(3), 4, False)
        m.log((x + np.sign(x) * .42, 0, -.22), (x + np.sign(x) * .44, .18, -.24), .035, 'old', kit.pole, 5)
    for j in range(17):
        x = -half + .2 + j * (half * 2 - .4) / 16
        m.log((x, awning(.5 + x / (half * 1.7) / 2, 0)[1] + .01, .09), (x, awning(.5 + x / (half * 1.7) / 2, 0)[1] - .10, .085), .022, 'gold', kit.flat(2.5 + j % 2), 4, False, .5)
    # 안 — 양탄자, 방석, 자루, 등
    m.box(-1.55, 1.25, 0, .03, .42, 2.3, rugs, rug(20), 'bd')
    m.box(-.35, .45, .03, .30, 1.35, 1.85, 'wood', kit.beam)
    m.box(-.42, .52, .30, .35, 1.28, 1.92, 'log', kit.beam)
    m.lathe(.0, 1.6, [(.35, .10), (.44, .13), (.56, .06), (.64, .035)], 'gold', kit.lacquer, 8)
    for x in (.24, .34):
        m.lathe(x, 1.5, [(.35, .035), (.42, .05)], 'paper', kit.flat(4), 6)
    for x, z, ramp in ((-.80, 1.45, 'red'), (.90, 1.42, 'indigo')):
        m.lathe(x, z, [(.03, .24), (.09, .27), (.15, .23)], ramp, kit.folds(6, 3), 10)
        m.coin((x, .15, z), (0, 1, 0), .23, ramp, kit.flat(4), 10)
    sack(m, 1.52, 0, 1.15, .26, .74)
    sack(m, 1.50, 0, 1.70, .24, .66, 'old')
    m.lamp(-1.15, 1.18, 1.02, .13, 'fire', 'bronze', 'red')
