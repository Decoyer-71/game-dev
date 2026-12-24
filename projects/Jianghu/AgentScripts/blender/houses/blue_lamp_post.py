"""북망산의 푸른 길등"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.9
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
    return 3.75-(x%8==1)*1.6


def build(m):
    pole = 'wood'
    trim = 'dark'
    rock = 'tomb'
    box(m,0,0,0,.494,.128,.435,rock,kit.smoothstone(3.6))
    box(m,0,.127,0,.377,.133,.343,rock,kit.smoothstone(3))
    box(m,0,.236,0,.15,1.868,.154,pole)
    box(m,.256,1.864,0,.718,.12,.133,pole)
    m.block((.169,1.741,0),(.429,.079,.093),lean=42,ramp=pole,paint=kit.beam)
    m.block((.594,1.957,0),(.135,.125,.135),lean=23,ramp=pole,paint=kit.beam)
    for y in (.493,.927,1.347):
        m.block((0,y,-.079),(.162,.041,.019),lean=35,ramp='log',paint=kit.beam)
    with m.moved(0.342,1.238,0):
        rod(m,(0,.29,0),(0,.619,0),.021,trim)
        for y in (-.325,.258):
            turn(m,[(y,.105),(y+.074,.105),(y+.081,.018)],trim)
        turn(m,[(-.265,.104),(-.198,.216),(-.088,.261),(.077,.261),(.196,.219),(.261,.104)],
             'blue',silk)
        for y,r in [(-.19,.225),(-.116,.258),(-.043,.269),(.04,.269),(.112,.256),(.191,.228)]:
            turn(m,[(y,r),(y+.018,r)],'teal',kit.flat(2))
        rod(m,(0,-.308,0),(0,-.439,0),.016,trim)
        m.ball(0,-.427,0,.041,trim,sides=10)
        turn(m,[(-.69,.067),(-.454,.046),(-.421,.018)],'blue',kit.folds(6))
    finish(m, TALL, 51/103)
