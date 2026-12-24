"""나루에 널어 말리는 그물"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.6
THRIFTY = False


def box(m, x, y, z, w, h, d, color='wood', brush=kit.beam):
    m.box(x-w/2, x+w/2, y, y+h, z-d/2, z+d/2, color, brush, 'd')


def turn(m, profile, color, brush=kit.pole, x=0, z=0, count=20):
    m.lathe(x, z, profile, color, brush, count)


def rod(m, a, b, r, color='wood', brush=kit.pole, tip=1):
    m.log(a, b, r, color, brush, 10, True, tip)


def build(m):
    for x in (-.803,.803):
        box(m,x,0,0,.347,.09,.407)
        box(m,x,.084,0,.227,.074,.279)
        rod(m,(x,.119,0),(x,1.581,0),.09)
        rod(m,(x, .949,0),(x*.62,1.358,0),.049)
        for y in (1.291,1.372,1.453):
            turn(m,[(y,.135),(y+.061,.135)],'straw',kit.knurl,x)
    rod(m,(-1.056,1.382,0),(1.056,1.382,0),.072)
    def knot(j,k):
        u = j/3
        v = k/5
        sag = (1-u*u)*(.32+.276*v)
        return (.037+.491*u,1.447-.498*v-sag,-.098-.127*np.sin(v*np.pi)*(1-u*u))
    for j in range(-3,4):
        for k in range(6):
            p = knot(j,k)
            if k<5:
                m.log(p,knot(j,k+1),.021,'straw',kit.knurl,10,False)
            if j<3:
                m.log(p,knot(j+1,k),.019,'straw',kit.knurl,10,False)
            m.ball(*p,.029,'straw',kit.flat(4),10)
        p = knot(j,0)
        if abs(j)==3:
            rod(m,p,(p[0],1.459,.045),.019,'straw')
        if abs(j)==3:
            m.ball(*knot(j,5),.052,'bronze',sides=10)
    finish(m, TALL, 111/84)
