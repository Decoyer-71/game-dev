from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.9
THRIFTY = False


def build(m):
    def disk(x,y,z,r,c,t=kit.flat(3)):
        m.coin((x,y,z),(0,1,0),r,c,t,16)

    def stone(i,r,y):
        a = i*pi/10+.156*(y-.25)+.065*cos(i*2.513)
        d = 1+.067*sin(a*7)+.04*cos(3*a)
        return r*d*sin(a),y+.042*sin(8*a),-.68*r*d*cos(a)
    for i in range(20):
        a = (i+.5)*pi/10
        profile = [(.723,.028),(.877,.223),(.834,.453),(.632,.468),(.594,.231)]
        for j,((r,y),(u,v)) in enumerate(zip(profile,profile[1:])):
            s = -1 if j==3 else 1
            m.quad([stone(i,r,y),stone(i,u,v),stone(i+1,u,v),stone(i+1,r,y)],
                   (s*sin(a),4*(r-u),-s*cos(a)),'ash',kit.smoothstone(4 if j==2 else 2.5+sin(a*7),False))
    def ripples(rng,h,w):
        y,x = np.mgrid[:h,:w]
        return 1.1+kit.smooth(rng,h,w,6)+((y%5==1)&(np.sin(x*.5+y)>.63))*1.35
    first = len(m.faces)
    disk(0,.381,0,.691,'azure',ripples)
    for pts,ns,_,_ in m.faces[first:]:
        for p in pts:
            p[2] *= .68
    finish(m,TALL,142/72)
