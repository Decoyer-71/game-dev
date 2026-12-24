"""빗장으로 받친 가로대에 걸린 살등."""
import numpy as np

import kit

TALL = 2.4


def silk(rng, h, w):
    x = (np.arange(w) + .5) / w
    return np.tile(4.1 - 1.7*np.sin(np.pi*x)**2 - (x*10 % 1 < .14)*1.3, (h, 1))


def build(m):
    x, z, hook = -.433, .27, .348
    m.box(x-.185, x+.185, 0, .153, z-.18, z+.18, 'dark', kit.beam, 'd')
    m.box(x-.136, x+.136, .15, .245, z-.14, z+.14, 'wood', kit.beam)
    m.box(x-.104, x+.104, .22, 2.55, z-.1, z+.1, 'wood', kit.beam, 'd')
    m.prism(x, z, 4, .183, .12, 2.52, 2.6, 'wood', kit.rings, True, True)
    m.box(x-.04, .52, 2.295, 2.452, .174, .35, 'wood', kit.beam, 'd')
    m.block((-.06, 2.06, z), (.82, .12, .125), lean=43, ramp='wood', paint=kit.beam)
    for y in (.51, 2.36):
        for k in range(3):
            m.block((x, y+.064*k, z), (.28, .064, .285), lean=(7, -9, 5)[k],
                    ramp='log', paint=kit.beam)
        m.log((x-.106, y-.029, .108), (x+.104, y+.16, .108), .032, 'log', kit.pole, 6, False)
    m.box(.328, .402, 2.18, 2.478, .154, .37, 'bronze', kit.knurl)
    m.log((hook, 2.25, z), (hook, 2.02, z), .029, 'dark', kit.pole, 5, False)
    for y in (1.265, 1.993):
        m.prism(hook, z, 10, .143, .143, y, y+.084, 'dark', kit.beam, True, True)
    m.thrifty = False
    m.lathe(hook, z, [(1.34, .13), (1.46, .235), (1.66, .262), (1.885, .235),
                      (2, .13)], 'straw', silk, 12)
    for y, r in ((1.445, .237), (1.645, .27), (1.869, .244)):
        m.lathe(hook, z, [(y, r), (y+.032, r)], 'wood', kit.flat(2), 12)
    m.prism(hook, z, 6, .062, .034, 1.165, 1.27, 'bronze', kit.knurl, False, True)
