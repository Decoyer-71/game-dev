"""나룻길의 횃불과 쇠살"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 2.0
THRIFTY = False


def box(m, x, y, z, w, h, d, color='wood', brush=kit.beam):
    m.box(x-w/2, x+w/2, y, y+h, z-d/2, z+d/2, color, brush, 'd')


def turn(m, profile, color, brush=kit.pole, x=0, z=0, count=20):
    m.lathe(x, z, profile, color, brush, count)


def rod(m, a, b, r, color='wood', brush=kit.pole, tip=1):
    m.log(a, b, r, color, brush, 10, True, tip)


def flame(m, x, y, z, size):
    for dx, dz, height, color in [(0,0,1,1),(-.28,-.04,.48,1),(.28,0,.51,1),(0,-.173,.58,3),(.01,-.256,.34,5)]:
        line = [(0,0,.194),(.032,.2,.228),(-.048,.42,.145),(.072,.72,.081),(.128,.84,.052),(.046,1,.004)]
        def point(row, a):
            u, v, r = row
            r *= np.sqrt(height)
            return (x+size*(dx+u*height+r*np.sin(a)), y+size*v*height, z+size*(dz-r*np.cos(a)))

        for lower, upper in zip(line,line[1:]):
            for j in range(12):
                a, b = j*np.pi/6, (j+1)*np.pi/6
                m.quad([point(lower,a),point(upper,a),point(upper,b),point(lower,b)],
                       (np.sin(a),.32,-np.cos(a)),'fire',kit.flat(color+(lower[1]<.42)))


def build(m):
    box(m,0,0,0,.35,.091,.321)
    box(m,0,.09,0,.254,.078,.252)
    rod(m,(0,.14,0),(0,1.25,0),.078)
    for j in range(3):
        m.block((0,.311+j*.083,0),(.233,.067,.235),lean=(-1)**j*11,ramp='straw',paint=kit.knurl)
    for a in np.arange(10)*np.pi/5:
        def at(r,y):
            return (r*np.sin(a),y,r*np.cos(a))
        rod(m,at(.061,1.18),at(.217,1.409),.021,'dark')
        rod(m,at(.215,1.399),at(.284,1.667),.022,'soot')
    for y,r in [(1.151,.101),(1.387,.241),(1.579,.293)]:
        turn(m,[(y,r),(y+.061,r+.009),(y+.062,r-.023)],'soot',kit.knurl)
    m.coin((0,1.408,0),(0,1,0),.217,'soot',kit.flat(1),16)
    with m.burning():
        flame(m,0,1.42,0,.614)
    finish(m, TALL, 42/129)
