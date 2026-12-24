"""세 단으로 쌓은 돌우물과 두 기둥에 걸친 작은 기와지붕."""
import math

import numpy as np

import kit

TALL = 1.3


def mason(rng, h, w):
    tone = kit.smoothstone(3.6)(rng, h, w)
    tone[:, 0] = tone[-1] = 0
    tone[0, 1:] = 5
    return tone


def tiles(rng, h, w):
    y, x = np.mgrid[:h, :w]
    return np.array([1, 4, 5, 2, 1, 2, 2])[x % 7] - (y % 8 == 0)*2


def water(rng, h, w):
    tone = kit.smooth(rng, h, w, 6) + .8
    tone[h//3, w//3:w//2] = 3
    tone[h//3+2, w//2:w//2+4] = 2
    return tone


def build(m):
    # 낮은 돌테 위로 물과 두레박 줄이 보이도록 뒤쪽에 도리를 건다.
    def point(a, r, y):
        return (.81*r*math.sin(a), y, .52*(1-r*math.cos(a)))

    for layer, r in enumerate((1, .96, .99)):
        for i in range(12):
            a = (i-.5*(layer % 2))*math.pi/6
            b = a + math.pi/6
            mid = (a+b)/2
            n = (math.sin(mid), 0, -1.55*math.cos(mid))
            low, high = .15*layer, .15*(layer+1)
            if n[2] < .7:
                m.quad([point(a,r,low), point(a,r,high), point(b,r,high), point(b,r,low)],
                       n, 'stone', mason)
            if layer == 2:
                m.quad([point(a,r,high), point(a,.64,high), point(b,.64,high), point(b,r,high)],
                       (0,1,0), 'stone', mason)
                m.quad([point(b,.64,.265), point(b,.64,high), point(a,.64,high), point(a,.64,.265)],
                       tuple(-v for v in n), 'ash', kit.smoothstone(1.7))
    m.box(-.535, .535, .25, .27, .18, .86, 'teal', water, 'bflrd')
    for x in (-.627, .627):
        m.box(x-.054, x+.054, .448, .998, .534, .65, 'wood', kit.beam, 'd')
        m.box(x-.071, x+.071, .451, .528, .515, .67, 'bronze', kit.knurl)
        m.box(x-.049, x+.049, .862, .944, .235, .807, 'dark', kit.beam, 'd')
    m.log((-.76,.638,.59), (.76,.638,.59), .046, 'log', kit.pole, 6)
    m.log((-.114,.638,.59), (.114,.638,.59), .077, 'straw', kit.beam, 8, False)
    m.log((0,.648,.518), (0,.26,.518), .016, 'log', kit.pole, 4, False)
    for s in (-1, 1):
        z = .21 if s < 0 else .83
        m.box(-.758, .758, (.85 if s > 0 else .93), (.924 if s > 0 else 1.0), z-.04, z+.04, 'wood', kit.beam, 'd')
        for i in range(-3, 3):
            def roof(k, top):
                return (k*(.212 if top else .271), 1.081 if top else (.924 if s > 0 else 1.0)+.078*(k/3)**4,
                        .59 if top else z)
            p, q = roof(i, False), roof(i+1, False)
            m.quad([p, roof(i, True), roof(i+1, True), q], (0,1,s*.39), 'teal', tiles)
            m.quad([(p[0],p[1]-.06,z),p,q,(q[0],q[1]-.06,z)], (0,0,s), 'teal', kit.tile_bed)
        for x in (-1, 1):
            m.log(roof(x*3, False), roof(x*3, True), .038, 'teal', kit.flat(3), 5, False)
    for i in range(-5, 6):
        x = i*.136
        y = .97+.078*(x/.813)**4
        m.box(x-.046, x+.046, y-.042, y+.038, .157, .218, 'teal', kit.disc)
    m.box(-.709, .709, 1.048, 1.139, .538, .642, 'teal', kit.beam, 'd')
