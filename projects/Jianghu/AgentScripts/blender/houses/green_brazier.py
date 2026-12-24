"""녹청이 슨 화로와 숯"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.1
THRIFTY = False


def turn(m, profile, color, brush=kit.pole, x=0, z=0, count=20):
    m.lathe(x, z, profile, color, brush, count)


def rod(m, a, b, r, color='wood', brush=kit.pole, tip=1):
    m.log(a, b, r, color, brush, 10, True, tip)


def path(m, points, r, color, brush=kit.pole):
    for a, b in zip(points, points[1:]):
        m.log(a, b, r, color, brush, 10, False)
    for p in points[1:-1]:
        m.ball(*p, r*1.04, color, kit.flat(3), 10)


def curl(base, shine, repeats):
    def paint(rng, h, w):
        y, x = np.mgrid[:h, :w]
        u = ((x+.5)*repeats/w % 1*8).astype(int)
        v = ((y+.5)*5/h).astype(int)
        mask = np.array([[int(c) for c in row] for row in
                         ('11111110','10000010','10111010','10001010','11111010')])
        on = mask[v, u] > 0
        grain = kit.smooth(rng, h, w, 4)-.5
        return np.where(on, shine+grain+(v==0), base+grain-(v==4))
    return paint


def build(m):
    metal = 'jade'
    for s in (-1,1):
        path(m,[(s*x,y,0) for x,y in [(.282,.38),(.302,.15),(.374,.046)]],.056,metal)
        m.ball(s*.374,.048,0,.079,metal,sides=12,flat_=.7)
        path(m,[(s*x,y,0) for x,y in [(.402,.635),(.546,.656),(.546,.834),(.476,.807)]],.035,metal)
    rod(m,(0,.31,.207),(0,.047,.313),.052,metal)
    turn(m,[(.266,.01),(.316,.298),(.407,.419)],metal,kit.flat(1.6))
    turn(m,[(.407,.419),(.63,.441),(.69,.413)],'jade|bronze',curl(1,13,10))
    turn(m,[(.69,.413),(.775,.35),(.82,.417),(.868,.418),(.876,.344),(.8,.317)],metal,kit.flat(1.6))
    m.coin((0,.811,0),(0,1,0),.327,'soot',kit.flat(0),20)
    for j in range(23):
        a,r = j*2.4,.267*np.sqrt(j/23)
        m.block((r*np.cos(a),.883-r*.179,r*np.sin(a)),(.133,.112,.117),turn=j*33,tilt=23,
                ramp='soot',paint=kit.flat(j%3))
    finish(m, TALL, 67/64)
    m.blaze(0, TALL*.80, TALL*.42, TALL*.85)
