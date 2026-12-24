"""암자의 투각 향로"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.6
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
    for x, z in [(-.33,.1),(.33,.1),(0,-.31)]:
        rod(m, (x*1.15,.035,z), (x,.29,z), .055, 'bronze', tip=1.5)
        m.ball(x*1.15,.035,z,.077,'bronze',kit.flat(3),12,.55)
        m.ball(x,.27,z,.115,'bronze',kit.flat(3),12,.92)
        m.coin((x,.27,z-.113),(0,0,-1),.064,'bronze',kit.disc,12)
    turn(m, [(.255,.035),(.29,.33),(.39,.47),(.48,.5)], 'bronze')
    turn(m, [(.48,.5),(.64,.51),(.71,.465)], 'bronze|bronze', curl(2,14,10))
    turn(m, [(.71,.465),(.78,.39),(.845,.39)], 'bronze')
    turn(m, [(.815,.396),(.845,.44),(.89,.45),(.905,.37)], 'bronze')
    for s in (-1,1):
        path(m, [(x*s,y,0) for x,y in [(.38,.77),(.51,.8),(.53,.995),(.64,1.04),(.64,.965)]],
             .049, 'bronze')
        m.ball(.64*s,1.025,0,.066,'bronze',sides=12)
        m.ball(.64*s,.96,0,.047,'bronze',sides=12)
    turn(m, [(.9,.37),(.95,.35),(1.085,.22),(1.12,.095)], 'bronze', kit.smoothstone(3,False))
    turn(m, [(.934,.36),(.96,.36),(.97,.335)], 'bronze')
    for a in np.arange(12)*np.pi/6:
        m.block((.289*np.sin(a),1.016,-.289*np.cos(a)),(.068,.101,.018),
                turn=-np.degrees(a),tilt=43,ramp='night',paint=kit.flat(1))
    turn(m, [(1.11,.112),(1.15,.074),(1.2,.072)], 'bronze')
    m.ball(0,1.23,0,.108,'bronze',kit.flat(4),16)
    finish(m, TALL, 102/113)
