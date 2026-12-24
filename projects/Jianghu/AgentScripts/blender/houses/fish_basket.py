from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.6
THRIFTY = False


def build(m):
    def rod(a,b,r,c='wood',t=kit.pole,end=1):
        m.log(a,b,r,c,t,12,True,end)

    def line(points,r,c='wood',t=kit.pole):
        for a,b in zip(points,points[1:]):
            v = np.subtract(b,a)
            pad = v*(.33*r/np.linalg.norm(v))
            m.log(a-pad,b+pad,r,c,t,10,True)

    def orb(x,y,z,r,c,h=1,t=kit.flat(3)):
        m.ball(x,y,z,r,c,t,12,h)

    def disk(x,y,z,r,c,t=kit.flat(3)):
        m.coin((x,y,z),(0,1,0),r,c,t,16)

    def pot(x,z,profile,c,t=kit.pole):
        m.lathe(x,z,profile,c,t,16)

    R,H = .29,.259
    def wicker(rng,h,w):
        y,x = np.mgrid[:h,:w]
        return 3.3+((x+3*(y//3))%7==1)-1.65*((x+3*(y//3))%7==0)-1.3*(y%3==2)+rng.random((h,w))*.6
    pot(0,0,[(0,R*.68),(.04,R*.81),(H,R)],'straw',wicker)
    pot(0,0,[(H-.04,R),(H-.017,R*1.06),(H+.018,R*1.04),(H+.031,R*.91)],'log',kit.knurl)
    disk(0,H-.016,0,.99*R,'old',kit.flat(1))

    for j in range(3):
        z = (j-1)*.129
        x = -.20+.041*abs(j-1)
        y = H+.045+.017*(j%2)
        orb(x+.011,y,z,.056,'white')
        rod((x,y,z),(x+.158,y+.018,z),.057,'white',end=1.24)
        rod((x+.15,y+.018,z),(x+.418,y+.099,z),.071,'iron',kit.flat(5),.31)
        line([(x+.023,y+.043,z),(x+.156,y+.074,z),(x+.435,y+.119,z)],.022,'slate')
        orb(x+.016,y+.009,z-.055,.012,'onyx',1,kit.flat(0))
        for s in (-1,1):
            rod((x+.398,y+.094,z),(x+.484+.028*s,y+.144-.067*s,z),.034,'slate',end=.15)
    finish(m,TALL,58/53)
