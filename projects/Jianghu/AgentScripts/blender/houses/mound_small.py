"""마른 띠풀이 덮인 봉분."""
import math

import numpy as np

import kit
from houses.rock import facet, crown, finish

TALL = 2.2
THRIFTY = False
kit.RAMPS['mound_small_grass'] = [(36,27,19),(76,56,26),(116,86,33),
                                  (158,124,48),(178,144,57),(205,174,85)]
GRASS = 'mound_small_grass'


def thatch(base):
    def paint(rng,h,w):
        y,x = np.indices((h,w))
        patch = kit.smooth(rng,h,w,5)
        clump = kit.smooth(rng,h,w,2)
        tufts = (x+y//2+np.rint(patch*4)).astype(int)
        edge = y/h + .36*patch + .19*clump + .19*rng.random(w+h+6)[tufts]
        tone = base + (patch-.5)*1.6 + (clump-.5)*1.2
        tone += (edge>1.02)*.76 - (edge>1.31)*2.15
        # 마른 풀 끝마다 그림자 길이를 달리한다.
        tips = (y+.5)/h + .31*clump + .22*rng.random(w+h+6)[tufts]
        tone -= (tips>1.14)*1.35
        tone[(tips>1.29) & (y==h-1)] = .3
        return tone
    return paint


def hill(m,r,h,count):
    last = None
    for k,(y,size) in enumerate([(0,.97),(.29,1),(.6,.9),(.86,.67),(1,.29)]):
        ring = []
        for i in range(count):
            a = math.pi + (i+.5)*math.tau/count
            f = size*r*m.rng.uniform(.94,1.055)
            ring.append((f*math.cos(a),h*y*(1+(-1)**i*.03+m.rng.uniform(-.04,.04)),
                         .86*f*math.sin(a)))
        if last:
            for i in range(-1,count-1):
                facet(m,[last[i],ring[i],ring[i+1],last[i+1]],GRASS,
                      thatch(1.21+.58*k-.6*ring[i][0]/r))
        last = ring
    crown(m,last,GRASS,thatch(3.94))


def build(m):
    hill(m,1.2,1.28,12)
    finish(m,TALL,128/96)
