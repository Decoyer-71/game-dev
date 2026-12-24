"""주칠한 종틀과 세 금종"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.5
THRIFTY = False


def box(m, x, y, z, w, h, d, color='wood', brush=kit.beam):
    m.box(x-w/2, x+w/2, y, y+h, z-d/2, z+d/2, color, brush, 'd')


def turn(m, profile, color, brush=kit.pole, x=0, z=0, count=20):
    m.lathe(x, z, profile, color, brush, count)


def rod(m, a, b, r, color='wood', brush=kit.pole, tip=1):
    m.log(a, b, r, color, brush, 10, True, tip)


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
    frame = 'door'
    bell = 'gold'
    for x in (-.59,.59):
        box(m,x,0,0,.294,.135,.47,frame)
        box(m,x,.13,0,.22,.105,.35,frame)
        box(m,x,.207,0,.118,1.24,.14,frame,kit.smoothstone(3))
        for y in (.226,1.232):
            box(m,x,y,0,.2,.105,.212,bell,kit.smoothstone(3.6))
        box(m,x,.32,0,.159,.089,.17,bell)
        box(m,1.08*x,1.328,0,.222,.2,.21,bell,curl(1,3,1))
    box(m,0,1.248,0,1.4,.145,.177,frame,kit.beam)
    box(m,0,.147,0,1.21,.149,.156,frame)
    box(m,0,.15,-.09,.32,.136,.04,'door|gold',curl(2,13,2))
    for x in (-.349,0,.349):
        rod(m,(x,1.13,0),(x,1.27,0),.022,'gold')
        m.ball(x,1.103,0,.058,bell,sides=10)
        turn(m, [(.61,.15),(.65,.133),(.942,.13),(1,.094),(1.022,.034),(1.09,.026)],bell,x=x)
        turn(m, [(.75,.134),(.92,.134)],bell,curl(2,4,6),x)
        for y,r in [(.624,.155),(.719,.14),(.943,.138)]:
            turn(m, [(y,r),(y+.029,r)], bell, kit.flat(4), x)
        m.ball(x,.62,0,.038,'bronze',sides=10)
    finish(m, TALL, 78/75)
