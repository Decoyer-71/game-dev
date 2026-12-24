from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.9
THRIFTY = False


def build(m):
    def rod(a,b,r,c='wood',t=kit.pole,end=1):
        m.log(a,b,r,c,t,12,True,end)

    def disk(x,y,z,r,c,t=kit.flat(3)):
        m.coin((x,y,z),(0,1,0),r,c,t,16)

    def pot(x,z,profile,c,t=kit.pole):
        m.lathe(x,z,profile,c,t,16)

    R,H = .384,.369
    def wicker(rng,h,w):
        y,x = np.mgrid[:h,:w]
        return 3.3+((x+3*(y//3))%7==1)-1.65*((x+3*(y//3))%7==0)-1.3*(y%3==2)+rng.random((h,w))*.6
    pot(0,0,[(0,R*.68),(.04,R*.81),(H,R)],'straw',wicker)
    pot(0,0,[(H-.04,R),(H-.017,R*1.06),(H+.018,R*1.04),(H+.031,R*.91)],'log',kit.knurl)
    disk(0,H-.016,0,.99*R,'old',kit.flat(1))

    for x,z,s,h in [(-.129,-.106,-1,.728),(.026,.128,.29,.849),(.122,-.093,1,.707)]:
        for j in range(4):
            u = j/4
            v = u+.355
            a = (x+.132*s*u,.315+u*(h-.315),z)
            b = (x+.132*s*v,.315+v*(h-.315),z)
            rod(a,b,.148*(1-u*.88),'straw' if j==0 else 'log',kit.flat(4-j*.78),.71 if j<3 else .035)
            for d in (-1,1):
                rod((a[0]+d*.061*(1-u),a[1],z-.087*(1-u)),(b[0]-d*.039*(1-u),b[1],z-.101*(1-u)),.032*(1-u),'wood',end=.1)
    finish(m,TALL,76/85)
