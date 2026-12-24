""" 팔뚝만 한 축으로 앞채와 이어진 물레방아."""
import math
import numpy as np
import kit
from houses.parts_rock import finish
from houses.teahut import roof, window

TALL = 4.6
THRIFTY = False


def wheel(m):
    center = np.array((1.05,1.36,.32))
    def ray(i):
        a = i*math.tau/12
        return np.array((math.sin(a),math.cos(a),0))
    for i in range(12):
        a,b = ray(i),ray(i+1)
        n = (a+b)/2
        p,q = center+a*1.25,center+b*1.25
        back = np.array((0,0,.46))
        m.quad([p-.21*a,p,q,q-.21*b],(0,0,-1),'log',kit.beam)
        m.quad([p,p+back,q+back,q],n,'wood',kit.beam)
        m.quad([p-.21*a,p+back-.21*a,q+back-.21*b,q-.21*b],-n,'dark',kit.beam)
        #  물받이 판과 살
        v = ray(i+3)*.047
        t = p+a*.10
        m.quad([t-v,t+back-v,t+back+v,t+v],a,'log',kit.beam)
        m.quad([p-v,t-v,t+v,p+v],(0,0,-1),'wood',kit.beam)
        for s in (1 if v[1]>=0 else -1,):
            m.quad([p+s*v,t+s*v,t+back+s*v,p+back+s*v],v*s,'wood',kit.pole)
    for i in range(4):
        arm = ray(i*1.5)*1.16
        hub = center+[0,0,.12]
        m.log(hub-arm,hub+arm,.102,'log',kit.beam,4,False)
    m.log((1.05,1.36,.17),(1.05,1.36,1.67),.29,'wood',kit.beam,8)
    m.log((1.05,1.36,.03),(1.05,1.36,.18),.16,'log',kit.beam,6)
    for x in [.72,1.38]:
        m.log((x,.04,.15),(1.05,1.36,.21),.118,'log',kit.beam,3,False)


def build(m):
    m.box(-2.4,1.72,0,.54,.91,2.56,'ash',kit.bricks(12,21))
    m.box(-2.32,1.66,.54,1.88,1,2.51,'plaster',kit.plaster)
    m.box(-1.81,-.83,.48,1.91,.88,1,'wood',kit.planks)
    m.box(-.27,1.83,.24,2.48,.96,2.52,'dark',kit.planks)
    m.box(-1.83,1.64,1.84,3.35,1.65,2.45,'plaster',kit.plaster)
    for x in [-1.19,-.31]:
        window(m,x,2.17,1.64,.31,.82)
    for x in [-2.31,-1.85,-.8,-.26,1.76]:
        m.box(x-.07,x+.07,.51,1.89,.87,1.06,'wood',kit.beam,'bdt')
    for x in [-1.81,.3,1.61]:
        m.box(x-.08,x+.08,1.89,3.33,1.57,1.76,'wood',kit.beam,'bdt')
    for y in [1.86,3.12]:
        m.box(-1.95,1.78,y,y+.15,1.53,2.54,'wood',kit.beam,'bdt')
    roof(m,-.12,3.3,1.42,2.13,.92,.58)
    roof(m,-1.36,1.96,.71,1.22,.87,.24)
    roof(m,.97,2.59,.82,1.3,.65,.24)
    wheel(m)
    finish(m,TALL,297/259)
