from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.8
THRIFTY = False


def build(m):
    def rod(a,b,r,c='wood',t=kit.pole,end=1):
        m.log(a,b,r,c,t,12,True,end)

    def orb(x,y,z,r,c,h=1,t=kit.flat(3)):
        m.ball(x,y,z,r,c,t,12,h)

    def disk(x,y,z,r,c,t=kit.flat(3)):
        m.coin((x,y,z),(0,1,0),r,c,t,16)

    def pot(x,z,profile,c,t=kit.pole):
        m.lathe(x,z,profile,c,t,16)

    pot(0,0,[(0,.343),(.105,.398),(.238,.361),(.422,.321),(.489,.276),(.568,.323)],'paper',kit.folds(8,1.5,1.8))
    pot(0,0,[(.442,.319),(.501,.356),(.592,.351),(.621,.304),(.614,.245)],'paper',kit.folds(8,2.1))
    disk(0,.556,0,.293,'night')
    for i in range(8):
        a = i*pi*.75
        m.block((.174*cos(a),.594+.042*sin(i*4),.165*sin(a)),(.174,.176,.172),turn=i*47,lean=i*21,ramp='soot',paint=kit.smoothstone(1.5))
    orb(0,.697,0,.134,'soot',.91,kit.smoothstone(2,False))
    def patch(u,v):
        a = .05+.59*u-.12*v
        r = .414-.081*v
        return r*sin(a),.115+.214*v+.046*u,-r*cos(a)
    m.drape(patch,6,4,.23,.217,'wood',kit.smoothstone(2.7),False)
    for i in range(5):
        for v in (.01,.98):
            u = .08+i*.2
            rod(patch(u,v-.07),patch(u,v+.07),.009,'dark')
    finish(m,TALL,52/50)
