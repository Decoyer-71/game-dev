"""털가죽 널이 — 나무 틀에 펼쳐 묶은 가죽 두 장과 걸어 둔 여우 털."""
import numpy as np

import kit
from houses.parts_west import fur

TALL = 1.8
THRIFTY = False
kit.RAMPS['fox'] = [(92, 34, 16), (142, 58, 24), (188, 88, 36), (216, 122, 56), (238, 168, 100), (252, 220, 176)]
kit.RAMPS['wolf'] = [(44, 46, 58), (74, 76, 90), (106, 108, 120), (140, 142, 150), (178, 178, 182), (220, 218, 216)]


def hide(m, x, y, z, wide, tall, ramp, lean=.10):
    """팔다리가 달린 통가죽. 털이 앞을 본다."""
    outline = [(0, 1.0), (.16, .95), (.20, .82), (.46, .90), (.52, .78), (.34, .64), (.32, .42), (.36, .26), (.54, .10), (.42, .0), (.24, .10), (.08, .06), (0, -.12)]
    pts = [(a, b) for a, b in outline]
    paint = fur(3.4, True)
    sheet = m.sheet(wide, tall * 1.12, ramp, paint)

    def at(u, v):
        return (x + u * wide, y + v * tall, z - .03 * np.cos(u * 4) + lean * v)
    for (u0, v0), (u1, v1) in zip(pts, pts[1:]):
        for s in (-1, 1):
            q = [at(0, v1), at(0, v0), at(s * u0, v0), at(s * u1, v1)]
            uv = [(.5, (v1 + .12) / 1.12), (.5, (v0 + .12) / 1.12), (.5 + s * u0 * .92, (v0 + .12) / 1.12), (.5 + s * u1 * .92, (v1 + .12) / 1.12)]
            m.quad(q, (s * .15, .1, -1), ramp, paint, sheet, uv)
    for u, v in ((.50, .84), (-.50, .84), (.48, .04), (-.48, .04)):
        a = np.array(at(u, v))
        m.log(a, a + (np.sign(u) * .17, .10 if v > .5 else -.08, .03), .011, 'straw', kit.flat(4), 4, False)


def build(m):
    for x0, x1 in ((-1.45, -.05), (.12, 1.30)):
        for x in (x0, x1):
            m.log((x, 0, .20), (x + .02, 1.74, .42), .05, 'log', kit.pole, 6)
            m.log((x, 0, .78), (x + .02, 1.60, .42), .04, 'wood', kit.pole, 6)
        for y in (.30, 1.62):
            m.log((x0 - .10, y, .22 + y * .125), (x1 + .10, y, .22 + y * .125), .042, 'log', kit.pole, 6)
    hide(m, -.74, .44, .25, .98, 1.10, 'camel_dark')
    hide(m, .71, .50, .26, .82, 1.02, 'wolf')
    for x, ramp in ((1.62, 'fox'), (1.84, 'fox')):               # 걸어 둔 여우
        m.log((x, 1.50, .34), (x + .01, 1.02, .30), .085, ramp, fur(3, True), 8, False, .8)
        m.log((x + .01, 1.02, .30), (x + .05, .52, .30), .10, ramp, fur(3.4, True), 8, False, .5)
        m.log((x + .05, .52, .30), (x + .06, .40, .30), .05, 'white', kit.flat(4), 8, False, .2)
        m.log((x, 1.62, .42), (x, 1.48, .34), .012, 'straw', kit.flat(4), 4, False)
    m.log((1.22, 1.62, .42), (2.02, 1.62, .42), .038, 'log', kit.pole, 6)
    m.log((1.98, 0, .42), (1.98, 1.72, .42), .05, 'log', kit.pole, 6)
