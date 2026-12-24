from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.4
THRIFTY = False


def build(m):
    def rod(a,b,r,c='wood',t=kit.pole,end=1):
        m.log(a,b,r,c,t,12,True,end)

    rod((0,.32,0),(.435,1.327,0),.041,'log')
    for t in (.14,.36,.72,.934):
        x,y = .435*t,.32+1.007*t
        rod((x,y,0),(x+.014,y+.032,0),.049,'bronze')
    for j in range(17):
        t = (j-8)/8
        z = .072*sin(j*2.4)
        a = (-.165+.213*t,.015+.044*t*t,z)
        b = (-.051+.135*t,.18,z*.76)
        rod(a,b,.047,'straw',kit.flat(3+j%3),.83)
        rod(b,(.047+.066*t,.417,z*.451),.041,'straw',kit.flat(3+j%3),.66)
    for j in range(3):
        rod((.017*j,.339+j*.037,0),(.017*j+.016,.376+j*.037,0),.106-j*.009,'bronze' if j!=1 else 'straw')
    for i,(x,z) in enumerate([(-.439,.07),(.147,.056),(.269,.14),(.353,-.052),(.083,-.079)]):
        for a in np.arange(7)*.898+i:
            rod((x,.015,z),(x+.111*cos(a),.048+.027*sin(3*a),z+.09*sin(a)),.026,'red',end=.04)
    finish(m,TALL,117/138)
