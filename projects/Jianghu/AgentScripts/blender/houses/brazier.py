"""신교의 성화로. 흑철 몸통의 불꽃 문양과 휘어 오르는 불길."""
import math

import numpy as np

import kit

TALL = 1.9


def emblem(rng, h, w):
    tone = kit.smoothstone(1.7)(rng, h, w)
    y, x = np.mgrid[:h, :w]
    u = abs(x-(w-1)/2)
    v = y/h
    stem = (u < 1.2) & (v > .16)
    for row in (.27, .53, .79):
        stem |= (abs(v-row+u*.048) < .064) & (u < w*.34) & (y > 1)
    return np.where(stem, 12+(y % 4 < 2), tone)


def flame(m, x, z, height, width, turn, heat):
    # 불혀마다 꺾이는 높이와 방향이 달라 옆에서도 불길이 갈라져 보인다.
    def ring(level, offset, radius):
        return [(x+turn*offset+width*radius*math.sin(i*math.pi/3),
                 1.207+height*level, z-width*radius*math.cos(i*math.pi/3))
                for i in range(6)]
    low = ring(0, 0, .76)
    for high, tone in ((ring(.31, .45, 1), heat), (ring(.68, -.3, .53), heat-1),
                       (ring(1, 1, .035), heat-2)):
        for i in range(6):
            a = (i-.5)*math.pi/3
            m.quad([low[i-1], high[i-1], high[i], low[i]], (math.sin(a), .26, -math.cos(a)),
                   'fire', kit.flat(tone-(i in (2,3,4))))
        low = high


def bowl(rng, h, w):
    y, x = np.mgrid[:h, :w]
    u = abs((x+w//6) % (w//3)-w//6)
    band = (u < 15) & (abs(y-(7-u*.22-u%5*.6)) < 1.3)
    return np.where(band, 14-(y % 3 == 0), kit.lacquer(rng, h, w)-.55)


def build(m):
    z = .44
    for y, top, half, tone in ((0,.108,.421,2.3), (.108,.164,.375,1.3),
                               (.164,.24,.305,2.8), (.814,.881,.272,1.7), (.881,.935,.311,3)):
        m.box(-half, half, y, top, z-half, z+half, 'onyx', kit.smoothstone(tone), 'd')
    m.prism(0,z,4,.321,.24,.24,.814,'onyx|red',emblem,False,True)
    for s in (-1,1):
        m.log((s*.216,.231,.223), (s*.162,.822,.274), .034, 'onyx', kit.flat(3), 5, False)
        m.block((s*.391,1.20,z), (.084,.405,.105), lean=-s*23, ramp='onyx', paint=kit.beam)
        m.box(*sorted((s*.39,s*.514)), 1.346,1.419,.369,.511, 'onyx', kit.beam, 'd')
    m.thrifty = False
    m.lathe(0,z,[(.935,.237), (1.003,.345), (1.196,.427)],'onyx|red',bowl,12)
    m.lathe(0,z,[(1.175,.44),(1.242,.44),(1.242,.359)],'onyx',kit.beam,12)
    m.prism(0,z,12,.372,.374,1.187,1.213,'fire',kit.flat(1),True,True)
    with m.burning():
        flame(m, -.034,.484,.715,.203,.104,2.8)
        flame(m, -.186,.398,.477,.115,-.067,2.45)
        flame(m, .172,.446,.537,.128,.105,2.45)
        flame(m, .052,.301,.519,.144,-.089,4.8)
        flame(m, -.122,.255,.284,.094,-.065,4)
        flame(m, .176,.269,.269,.071,.076,4)
