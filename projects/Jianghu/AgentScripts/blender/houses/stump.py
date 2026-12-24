"""쪼개진 껍질과 켜켜이 드러난 나이테."""
import math
import numpy as np
import kit
from houses.pine import bark
from houses.rock import finish

TALL = .7


def cut(rng,h,w):
    y,x = np.indices((h,w))
    u,v = (x+.5)/w-.46,(y+.5)/h-.52
    r = np.hypot(u,v)*2 + .065*kit.smooth(rng,h,w,5)
    rings = np.where((r*4)%1 < .22,2,5)
    rings[(abs(u+v*.6)<.017)&(v>.18)] = 1
    return np.where(r>.91,1,rings)


def build(m):
    count = 14
    top = m.sheet(.8,.8,'log',cut)
    def at(i,y,r):
        a = math.tau*i/count
        return np.array([math.sin(a)*r,y,-math.cos(a)*r])
    base = [at(i,0,.50 if i%2 else .41) for i in range(count)]
    waist = [at(i,.18,.36+.052*(i%2)) for i in range(count)]
    lip = [at(i,.41,.38+m.rng.uniform(-.016,.016)) for i in range(count)]
    for i in range(count):
        n = at(i-.5,0,1)
        light = 1.83-n[0]
        for k,(low,high) in enumerate([(base,waist),(waist,lip)]):
            m.quad([low[i-1],high[i-1],high[i],low[i]],n,'wood',bark(light+k*.66))
        mid = at(0,.41,0)
        if not i%2:
            face = [mid,lip[i-1],lip[i],lip[i+1]]
            m.quad(face,(0,1,0),'log',cut,top,[(.5+x/.8,.5+z/.8) for x,y,z in face])
        if i%2:
            for s in (-1,1):
                m.quad([base[i],waist[i],lip[i]+at(i,-.06,.022),base[(i+s)%count]],
                       at(i+s*.72,.5,1),'dark',bark(light+1-s))
    finish(m,TALL,51/34)