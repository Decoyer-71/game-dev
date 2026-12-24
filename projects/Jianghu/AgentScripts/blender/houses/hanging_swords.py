"""화산의 흑홍 패검 세 자루"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.6
THRIFTY = False


def box(m, x, y, z, w, h, d, color='wood', brush=kit.beam):
    m.box(x-w/2, x+w/2, y, y+h, z-d/2, z+d/2, color, brush, 'd')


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


def grip(m,x,y,z,sign,color):
    rod(m,(x,y,z),(x,y+sign*.27,z),.046,color,kit.knurl)
    for h,r in [(0,.094),(.269,.059)]:
        v = y+sign*h
        rod(m,(x,v-.031,z),(x,v+.031,z),r,'gold')


def fringe(m,x,y,z):
    path(m,[(x,y,z),(x+.105,y-.061,z),(x+.12,y-.195,z)],.012,'red')
    rod(m,(x+.12,y-.185,z),(x+.12,y-.343,z),.021,'door',kit.folds(2),1.6)


def build(m):
    wood = 'dark'
    for s in (-1,1):
        x = s*0.469
        box(m,x,0,0,.205,.094,.407,wood)
        box(m,x,.092,0,.151,.088,.26,wood)
        box(m,x,.15,0,.105,1.220,.132,wood)
        for y in (.23,1.159):
            box(m,x,y,-.015,.142,.103,.189,wood)
            rod(m,(x,y+.052,-.104),(x,y+.052,-.128),.026,'dark')
        box(m,x,1.362,0,.134,.067,.161,'dark')
    for y in (.23,1.159):
        box(m,0,y,.026,0.938,.107,.097,wood)
    for x in (-.298,0,.298):
        box(m,x,1.066,-.076,.118,.044,.202,'bronze')
        box(m,x,1.099,-.028,.072,.109,.078,'dark')
        grip(m,x,1.117,-.094,1,'dark')
        rod(m,(x,.327,-.094),(x,1.102,-.094),.062,'onyx' if x else 'red')
        for y in (.32,.665,1.059):
            rod(m,(x,y,-.094),(x,y+.058,-.094),.068,'gold')
        fringe(m,x,1.369,-.109)
    box(m,0,.196,-.072,.29,.138,.073,'dark',curl(1,4,2))
    for s in (-1,1):
        path(m,[(s*x,y,0) for x,y in [(.456,1.31),(.24,1.315),(.171,1.432),(0,1.432)]],.042,'dark')
        box(m,s*.066,1.339,-.017,.123,.119,.104,'dark',curl(1,4,1))
    finish(m, TALL, 72/90)
