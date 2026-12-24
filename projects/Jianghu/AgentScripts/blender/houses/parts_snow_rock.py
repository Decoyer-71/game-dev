"""푸른 그늘이 진 눈덩이와 반쯤 묻힌 바위."""
import numpy as np

import kit
from houses.parts_rock import facet, crown, finish, grain

TALL = 1.2
THRIFTY = False
kit.RAMPS['snow_rock_ice'] = [(26,38,67),(73,104,146),(130,169,209),
                              (186,214,244),(227,241,255),(255,255,255)]
kit.RAMPS['snow_rock_basalt'] = [(16,15,28),(38,38,53),(63,63,81),
                                 (86,87,109),(121,123,144),(164,168,187)]
ICE = 'snow_rock_ice'
DARK = 'snow_rock_basalt'


def powder(base, drop=False):
    def paint(rng,h,w):
        y,x = np.indices((h,w))
        drift = kit.smooth(rng,h,w,6)*.73 + kit.smooth(rng,h,w,2)*.27
        tone = base + (drift-.5)*1.55
        if drop:
            tone -= np.floor(np.clip(y/h*3.6-drift*1.8,0,3))
            tone[-1] = 0
        return tone
    return paint


def drift(m,x,z,w,d,h,lean=0,base=0,white=False):
    rings = []
    for y,r in ([(0,1),(1,.35)] if white else [(0,1),(.5,.94),(.66,.91),(1,.38)]):
        ring = []
        for u,v in [(-1,-.1),(-.66,-.83),(.19,-1),(.85,-.62),(1,.25),(.59,.9),(-.3,1),(-.87,.57)]:
            f = r*m.rng.uniform(.9,1.06)
            ring.append((x+lean*y+u*w*f/2,base+y*h*m.rng.uniform(.86,1.07),z+v*d*f/2))
        rings.append(ring)
    for k,(low,high) in enumerate(zip(rings,rings[1:])):
        for i in range(-1,5):
            snowy = white or k==2
            shade = min(3,max(i,0))*.38
            facet(m,[low[i],high[i],high[i+1],low[i+1]],ICE if snowy else DARK,
                  powder(4.34-shade*.69,k==0 or not white) if snowy else
                  grain(2.9+k*.7-shade,0,i==1,k==0))
    crown(m,rings[-1],ICE,powder(5))


def build(m):
    drift(m,0,.61,1.38,.96,1.03,.1)
    drift(m,-.31,.31,.94,.63,.78,.27)
    drift(m,.31,.27,.89,.58,.61,.22)
    drift(m,-.51,.07,.67,.32,.18,.05,white=True)
    drift(m,.49,.06,.57,.29,.14,white=True)
    finish(m,TALL,82/62)
