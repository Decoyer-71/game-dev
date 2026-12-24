"""부두의 붉은 주름등"""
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


def silk(rng,h,w):
    y,x = np.mgrid[:h,:w]
    u = (x+.5)/w
    return 3.09+.68*np.cos(2*np.pi*u)-1.45*(u*10%1<.18)


def build(m):
    pole = 'wood'
    trim = 'bronze'
    rock = 'stone'
    box(m,0,0,0,.494,.128,.435,rock,kit.smoothstone(3.6))
    box(m,0,.127,0,.377,.133,.343,rock,kit.smoothstone(3))
    box(m,0,.236,0,.15,1.868,.154,pole)
    box(m,.256,1.864,0,.718,.12,.133,pole)
    m.block((.169,1.741,0),(.429,.079,.093),lean=42,ramp=pole,paint=kit.beam)
    box(m,0,1.992,0,.175,.069,.179,'dark')
    with m.moved(0.456,1.319,0):
        rod(m,(0,.29,0),(0,.619,0),.021,trim)
        for y in (-.325,.258):
            turn(m,[(y,.105),(y+.074,.105),(y+.081,.018)],trim)
        turn(m,[(-.265,.104),(-.198,.216),(-.088,.261),(.077,.261),(.196,.219),(.261,.104)],
             'red',silk)
        for a in np.arange(10)*np.pi/5:
            points = [(r*np.sin(a),y,r*np.cos(a)) for y,r in
                      [(-.26,.108),(-.194,.222),(-.083,.264),(.079,.264),(.195,.224),(.26,.108)]]
            for p,q in zip(points,points[1:]):
                m.log(p,q,.009,'door',kit.flat(3),10,False)
        rod(m,(0,-.308,0),(0,-.439,0),.016,trim)
        m.ball(0,-.427,0,.041,trim,sides=10)
        turn(m,[(-.69,.067),(-.454,.046),(-.421,.018)],'door',kit.folds(6))
    finish(m, TALL, 39/70)
