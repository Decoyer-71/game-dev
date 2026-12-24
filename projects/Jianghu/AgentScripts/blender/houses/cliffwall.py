"""마디를 따라 길게 쪼개진 화산의 흰 벼랑."""
import numpy as np

import kit
from houses.rock import crown, facet, finish, grain
from houses.rockpeak import STONE

TALL = 6
THRIFTY = False


def seam(base,green,top):
    def paint(rng,h,w):
        y,x = np.indices((h,w))
        cloud = kit.smooth(rng,h,w,9)
        cut = x/w + y/h*.68 + cloud*.13
        shade = grain(base,0,False,True,not green)(rng,h,w)
        shade = shade*.57 + base*.43 - (cut>1.07)*.84
        shade[abs(cut-1.07)<1.2/w] = .65
        shade[:,-1] = .35
        if green and top:
            fringe = .09+cloud*.26+kit.smooth(rng,h,w,3)*.12
            fringe *= rng.uniform(.24,1.36)
            shade = np.where(y/h<fringe,12+cloud*2.4-y/h*3,
                             shade-(y/h<fringe+.045)*1.37)
        return shade
    return paint


def pillar(m,x,z,w,d,h,lean,ramp=STONE,green=False):
    rings = []
    joggle = m.rng.random()<.47
    for y in (0,.57,1):
        ring = []
        for u,v in [(-.55,-.06),(-.29,-.53),(.18,-.46),(.53,-.21),(.39,.51),(-.4,.55)]:
            r = m.rng.uniform(.82,1.19)*(1.12-.17*y)
            ring.append((x+u*w*r+lean*y + (.13*w if joggle and y==.53 else 0),h*y*m.rng.uniform(.97,1.03),z+d*v*r))
        rings.append(ring)
    for j,(low,high) in enumerate(zip(rings,rings[1:])):
        for i in (-1,0,1,2,3):
            base = [4.4,3.7,2.3,1.6,1.2,2.9][i]-.56*(1-j)
            facet(m,[low[i],high[i],high[i+1],low[i+1]],ramp,
                  seam(base-.62 if green else base,green,j))
    crown(m,rings[-1],ramp,grain(4.85,.87 if green else .37,not green))


def build(m):
    for i,h in enumerate([5.42,5.35,5.38,5.46,5.33,5.44,5.36]):
        pillar(m,i*1.06-3.18,1.71,1.62,1.74,h,.19)
    for x,z,w,h in [(-3.31,.78,1.05,3.62),(-2.36,.64,1.13,2.67),
                    (-1.45,.93,1.43,4.73),(-.61,.51,.91,3.14),
                    (.35,.85,1.14,4.99),(1.29,.49,1.28,3.8),
                    (2.27,.95,.98,4.8),(3.13,.57,1.13,2.23),(.04,.14,.83,1.18)]:
        pillar(m,x,z,w,1.23,h,.25)
    finish(m,TALL,363/288)
