"""竹篷 — 대오리를 엮은 둥근 차양."""
import math
import numpy as np
import kit
from houses.boat3 import hull
from houses.parts_rock import finish

TALL = 2.6


def weave(rng,h,w):
    y,x = np.mgrid[:h,:w]
    warp = ((x//4+y//3)%2 == 0)
    return 3.25 + rng.random((h,w)) + np.where(warp, (x%4==1)*1.1-(x%4==3)*1.6,
                                               (y%3==0)*.9-(y%3==2)*1.3)


def build(m):
    hull(m,3.54,1.24,.59)
    def arch(x,i,r):
        a = i*math.pi/10
        return (x,.5+1.56*r*math.sin(a),-1.12*r*math.cos(a))
    for i in range(10):
        a = (i+.5)*math.pi/10
        n = (0,math.sin(a),-math.cos(a))
        for r, side, color in [(1,n,'straw'),(.955,tuple(-v for v in n),'bronze')]:
            m.quad([arch(-.32,i,r),arch(-.32,i+1,r),arch(2.48,i+1,r),arch(2.48,i,r)],
                   side,color,weave)
        for x in (-.32,.59,1.97,2.48):
            m.quad([arch(x-.065,i,1.035),arch(x-.065,i+1,1.035),
                    arch(x+.065,i+1,1.035),arch(x+.065,i,1.035)], n,'log',kit.beam)
            if x in (-.32,2.48):
                sign = -1 if x < 0 else 1
                edge = x+.065*sign
                m.quad([arch(edge,i,.93),arch(edge,i+1,.93),arch(edge,i+1,1.035),
                        arch(edge,i,1.035)],(sign,0,0),'wood',kit.beam)
    for s in (-1,1):
        for x in (-1.7,-.32,.59,1.97,2.48,2.93):
            z = s*(1.18 if abs(x)<2.1 else 1.08 if x<2.7 else .96)
            m.box(x-.07,x+.07,.31,.89,z-.068,z+.068,'log',kit.beam,'d')
    finish(m,TALL,340/125)
