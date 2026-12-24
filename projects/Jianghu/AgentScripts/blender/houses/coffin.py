from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.8
THRIFTY = False


def build(m):
    def line(points,r,c='wood',t=kit.pole):
        for a,b in zip(points,points[1:]):
            m.log(a,b,r,c,t,10,False)

    def box(x,y,z,w,h,d,c='wood',t=kit.beam):
        m.box(x-w/2,x+w/2,y,y+h,z-d/2,z+d/2,c,t,'')

    for s in (-1,1):
        for z in (0,.426):
            box(.68*s,0,z,.143,.117,.105,'door')
        box(.727*s,.087,.222,.074,.307,.478,'door')
        box(.727*s,.39,.222,.086,.034,.494,'red')
    box(0,.085,.218,1.481,.063,.467,'night')
    for z in (0,.445):
        box(0,.081,z,1.535,.31,.063,'door',kit.coat(3,.25))
        box(0,.38,z,1.56,.049,.083,'red')
    for s in (-1,1):
        line([(s*x,y,-.042) for x,y in [(.59,.307),(.59,.256),(.64,.256),(.64,.35),(.718,.35),(.718,.31),(.682,.31)]],.01,'log')
        line([(s*x,.452-y,-.042) for x,y in [(.59,.307),(.59,.256),(.64,.256),(.64,.329),(.718,.329),(.718,.292),(.682,.292)]],.01,'log')
    for y in (.128,.329):
        box(0,y,-.037,1.19,.015,.013,'wood')
    m.block((0,.537,.543),(1.54,.078,.48),tilt=52,ramp='door',paint=kit.coat(3,.21))
    finish(m,TALL,105/54)
