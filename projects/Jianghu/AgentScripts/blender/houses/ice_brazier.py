"""설산의 청석 화로"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.2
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
    for s in (-1,1):
        box(m,s*.273,0,0,.219,.072,.31,'slate',kit.smoothstone(3))
        m.block((s*.221,.101,0),(.142,.193,.28),lean=-s*28,ramp='slate')
    box(m,0,.143,0,.599,.108,.402,'slate',kit.smoothstone(3.5))
    turn(m,[(.249,.241),(.32,.17),(.375,.24)],'slate')
    turn(m,[(.365,.214),(.4,.315),(.529,.391)],'slate',curl(2,4,8))
    turn(m,[(.524,.386),(.559,.429),(.606,.426),(.62,.346),(.563,.308)],'slate')
    m.coin((0,.57,0),(0,1,0),.321,'soot',kit.flat(1),20)
    with m.burning():
        flame(m,0,.589,0,.626)
    finish(m, TALL, 48/71)
