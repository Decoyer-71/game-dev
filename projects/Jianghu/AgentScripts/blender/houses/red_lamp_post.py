"""낙양의 금운문 홍등"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 2.4
THRIFTY = False


def box(m, x, y, z, w, h, d, color='wood', brush=kit.beam):
    m.box(x-w/2, x+w/2, y, y+h, z-d/2, z+d/2, color, brush, 'd')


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


def silk(rng,h,w):
    y,x = np.mgrid[:h,:w]
    u = (x+.5)/w
    return 3.09+.68*np.cos(2*np.pi*u)-1.45*(u*10%1<.18)


def build(m):
    pole = 'red'
    trim = 'gold'
    rock = 'stone'
    box(m,0,0,0,.494,.128,.435,rock,kit.smoothstone(3.6))
    box(m,0,.127,0,.377,.133,.343,rock,kit.smoothstone(3))
    rod(m,(0,.25,0),(0,2.293,0),.086,pole)
    for y in (.617,1.664,2.128):
        turn(m,[(y,.106),(y+.059,.106),(y+.064,.084)],'gold')
    box(m,0,.257,0,.278,.161,.26,'gold',curl(2,4,3))
    m.ball(0,2.304,0,.102,trim,sides=12)
    for s in (-1,1):
        path(m,[(.26+s*u,y,0) for u,y in [(.159,2.155),(.159,1.997),(.062,1.997),(.062,2.069)]],.023,pole)
    box(m,.287,2.104,0,.837,.092,.1,pole)
    for x in (-.129,.677):
        box(m,x,2.087,0,.066,.133,.135,trim)
    with m.moved(0.49,1.514,0):
        rod(m,(0,.29,0),(0,.619,0),.021,trim)
        for y in (-.325,.258):
            turn(m,[(y,.105),(y+.074,.105),(y+.081,.018)],trim)
        turn(m,[(-.265,.104),(-.198,.216),(-.088,.261),(.077,.261),(.196,.219),(.261,.104)],
             'red',silk)
        for a in (-.56,.39):
            x,z = .266*np.sin(a),-.266*np.cos(a)
            m.block((x,a*.086,z),(.146,.126,.018),turn=-np.degrees(a),lean=39,ramp='gold',paint=curl(3,5,1))
        rod(m,(0,-.308,0),(0,-.439,0),.016,trim)
        m.ball(0,-.427,0,.041,trim,sides=10)
        turn(m,[(-.69,.067),(-.454,.046),(-.421,.018)],'gold',kit.folds(6))
    finish(m, TALL, 62/134)
