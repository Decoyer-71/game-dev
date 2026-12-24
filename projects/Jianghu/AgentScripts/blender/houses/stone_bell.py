"""연꽃 대좌 위의 석종"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.7
THRIFTY = False


def box(m, x, y, z, w, h, d, color='wood', brush=kit.beam):
    m.box(x-w/2, x+w/2, y, y+h, z-d/2, z+d/2, color, brush, 'd')


def turn(m, profile, color, brush=kit.pole, x=0, z=0, count=20):
    m.lathe(x, z, profile, color, brush, count)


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
    frame = 'stone'
    bell = 'stone'
    for x in (-.59,.59):
        box(m,x,0,0,.294,.135,.47,frame)
        box(m,x,.132,0,.27,.399,.391,frame)
        box(m,x,.585,0,.141,.943,.14,frame,kit.smoothstone(3))
        for y in (.72,1.232):
            box(m,x,y,0,.2,.105,.212,bell,kit.smoothstone(3.6))
        m.ball(x,1.58,0,.122,frame,kit.flat(4),12)
    box(m,0,1.248,0,1.4,.145,.177,frame,curl(2,4,7))
    box(m,0,0,0,1.45,.17,.43,frame,curl(2,4,5))
    box(m,0,.158,0,1.428,.37,.38,frame,kit.carved(kit.lotus(),3))
    box(m,0,.525,0,1.57,.111,.48,frame,kit.smoothstone(4))
    for x in (-.59,.59):
        box(m,x,.628,0,.284,.134,.273,frame)
        box(m,x,1.197,-.047,.295,.218,.233,frame,curl(2,4,1))
    m.hoop(0,1.17,.03,.077,'bronze',.034)
    turn(m, [(.697,.322),(.755,.31),(1.013,.25),(1.074,.164),(1.095,.037)], bell, kit.smoothstone(3,False))
    turn(m, [(.762,.315),(.826,.306)],bell,curl(2,4,10))
    for y,r in [(.7,.334),(.826,.312),(.997,.271)]:
        turn(m, [(y,r),(y+.028,r)],bell,kit.flat(4))
    m.coin((0,.92,-.309),(0,0,-1),.109,bell,kit.disc,16)
    finish(m, TALL, 72/101)
