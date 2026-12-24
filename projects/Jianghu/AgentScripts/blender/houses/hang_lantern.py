"""처마에 매단 종이등. 줄이 위로 길다."""
import numpy as np

import kit
from houses.dock_lamp import rod, silk, turn

kit.RAMPS['papergold'] = [(120, 44, 12), (186, 84, 18), (232, 128, 30), (250, 172, 62), (255, 212, 118), (255, 244, 196)]
TALL, FIT, RATIO = 2.1, False, 1
THRIFTY = False


def build(m):
    y0 = 0.52
    rod(m, (0, y0 + 0.36, 0), (0, 2.1, 0), 0.012, 'dark')
    for y in (y0 - 0.33, y0 + 0.27):
        turn(m, [(y, .10), (y + .06, .13), (y + .085, .10), (y + .1, .02)], 'bronze')
    turn(m, [(y0 - .27, .12), (y0 - .19, .22), (y0 - .07, .265), (y0 + .07, .265), (y0 + .19, .22), (y0 + .27, .12)], 'papergold', lambda r, h, w: silk(r, h, w) + 0.9)
    for a in np.arange(12) * np.pi / 6:
        points = [(r * np.sin(a), y0 + y, r * np.cos(a)) for y, r in [(-.27, .125), (-.19, .225), (-.07, .27), (.07, .27), (.19, .225), (.27, .125)]]
        for p, q in zip(points, points[1:]):
            m.log(p, q, .008, 'wood', kit.flat(2), 6, False)
    rod(m, (0, y0 - .33, 0), (0, y0 - .42, 0), .012, 'bronze')
    turn(m, [(.0, .045), (.05, .04), (.09, .015)], 'red', kit.folds(6))
