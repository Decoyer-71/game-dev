from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.8
THRIFTY = False


def build(m):
    def orb(x,y,z,r,c,h=1,t=kit.flat(3)):
        m.ball(x,y,z,r,c,t,12,h)

    def box(x,y,z,w,h,d,c='wood',t=kit.beam):
        m.box(x-w/2,x+w/2,y,y+h,z-d/2,z+d/2,c,t,'')

    for y,w,h,c in [(0,.521,.089,'old'),(.089,.434,.083,'stone'),(.172,.337,.167,'stone'),(.339,.451,.072,'ash'),(.411,.797,.128,'stone'),(.539,.822,.059,'stone')]:
        box(0,y,0,w,h,w,c,kit.carved(kit.fret(3),3.1) if y in (.172,.411) else kit.cracked(3.8,1))
    box(0,.598,0,.713,.021,.713,'paper',kit.smoothstone(2))
    for j in range(-4,5):
        box(j*.079,.62,0,.01,.005,.653,'old',kit.flat(2))
        box(0,.622,j*.079,.653,.005,.01,'old',kit.flat(2))
    for i,(x,z) in enumerate([(-2,3),(-1,2),(-1,0),(-2,-2),(-3,-1),(0,-1),(2,0),(3,2),(1,-2),(1,1)]):
        orb(x*.079,.638,z*.079,.034,'white' if i%2 else 'onyx',.54,kit.flat(5 if i%2 else 1))
    for x,y,z in [(-.174,.052,-.249),(.326,.555,-.394),(-.101,.576,-.396)]:
        for j in range(4):
            orb(x+j*.019,y+.014*sin(j*4),z,.024,'green',.64,kit.flat(2))
    finish(m,TALL,62/62)
