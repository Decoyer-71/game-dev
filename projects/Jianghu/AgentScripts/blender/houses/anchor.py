"""수채의 닻과 밧줄"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.4
THRIFTY = False


def rod(m, a, b, r, color='wood', brush=kit.pole, tip=1):
    m.log(a, b, r, color, brush, 10, True, tip)


def path(m, points, r, color, brush=kit.pole):
    for a, b in zip(points, points[1:]):
        m.log(a, b, r, color, brush, 10, False)
    for p in points[1:-1]:
        m.ball(*p, r*1.04, color, kit.flat(3), 10)


def edge(m, x, y, z, profile):
    # 칼의 등과 양날을 서로 다른 단으로 깎는다.
    for (a,b,r),(c,d,t) in zip(profile,profile[1:]):
        for side in (-1,1):
            for s in (-1,1):
                m.quad([(x+b,y+a,z+side*.019),(x+d,y+c,z+side*.019),
                        (x+d+s*t,y+c,z),(x+b+s*r,y+a,z)],
                       (s*.55,0,side),'iron',kit.flat(5 if s<0 else 3))


def build(m):
    iron = 'iron'
    rod(m,(0,.113,0),(0,1.122,0),.106,iron,tip=.69)
    rod(m,(-.245,.918,0),(.245,.918,0),.056,iron)
    def rim(a,b):
        r = .163+.049*np.cos(b)
        return (r*np.sin(a),1.214+r*np.cos(a),.049*np.sin(b))
    for a in np.arange(16)*np.pi/8:
        for b in np.arange(10)*np.pi/5:
            c,d = a+np.pi/8,b+np.pi/5
            m.quad([rim(a,b),rim(a,d),rim(c,d),rim(c,b)],
                   (np.sin(a)*np.cos(b),np.cos(a)*np.cos(b),np.sin(b)),iron,kit.flat(2.4))
    rod(m,(0,.199,0),(0,0,0),.151,iron,tip=.035)
    for s in (-1,1):
        path(m,[(x*s,y,0) for x,y in [(0,.154),(.208,.21),(.347,.302),(.437,.463)]],.064,iron)
        edge(m,s*.439,.364,0,[(0,0,.129),(.244,s*.034,.004)])
    rope = [(.106,1.283,.056),(.045,1.152,-.014),(.198,1.047,-.074),(.206,.887,-.094),
            (.094,.796,-.134),(-.108,.732,-.119),(-.157,.665,-.031),(-.078,.579,.1),
            (.14,.362,.077),(.228,.23,-.082),(.257,.042,-.079)]
    path(m,rope,.033,'straw',kit.knurl)
    finish(m, TALL, 63/85)
