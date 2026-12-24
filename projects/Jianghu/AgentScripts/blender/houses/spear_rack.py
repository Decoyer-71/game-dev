"""낙양의 창 셋과 가로로 뉜 칼"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.7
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


def edge(m, x, y, z, profile):
    # 칼의 등과 양날을 서로 다른 단으로 깎는다.
    for (a,b,r),(c,d,t) in zip(profile,profile[1:]):
        for side in (-1,1):
            for s in (-1,1):
                m.quad([(x+b,y+a,z+side*.019),(x+d,y+c,z+side*.019),
                        (x+d+s*t,y+c,z),(x+b+s*r,y+a,z)],
                       (s*.55,0,side),'iron',kit.flat(5 if s<0 else 3))


def spear(m, x, y):
    rod(m,(x,.292,-.053),(x,y,-.053),.024,'wood')
    edge(m,x,y,-.053,[(0,0,.025),(.077,0,.073),(.253,0,.002)])
    for s in (-1,0,1):
        rod(m,(x,-.042+y,-.074),(x+s*.052,y-.205,-.09),.015,'door',kit.folds(1),2)
    rod(m,(x,y-.055,-.053),(x,y+.024,-.053),.039,'bronze')


def build(m):
    wood = 'red'
    for s in (-1,1):
        x = s*0.47
        box(m,x,0,0,.205,.094,.407,wood)
        box(m,x,.092,0,.151,.088,.26,wood)
        box(m,x,.15,0,.105,0.987,.132,wood)
        for y in (.23,0.926):
            box(m,x,y,-.015,.142,.103,.189,wood)
            rod(m,(x,y+.052,-.104),(x,y+.052,-.128),.026,'gold')
        box(m,x,1.129,0,.134,.067,.161,'gold')
    for y in (.23,0.926):
        box(m,0,y,.026,0.940,.107,.097,wood)
    for x in (-.248,0,.248):
        spear(m,x,1.47 if x==0 else 1.334)
    for j in range(3):
        y = .47+j*.186
        rod(m,(-.436,y,-.165),(-.183,y,-.165),.037,['wood','iron','door'][j])
        box(m,.112,y-.039,-.165,.566,.078,.069,'iron',kit.smoothstone(4))
        for x in (-.42,-.182,.397):
            box(m,x,y-.048,-.165,.047,.096,.084,'gold')
        box(m,-.18,y-.078,-.165,.036,.156,.099,'gold')
        for x in (-.405,.382):
            box(m,x,y-.068,-.113,.04,.034,.181,'bronze')
    box(m,0,.167,-.075,.794,.19,.121,'door|gold',curl(3,13,3))
    for s in (-1,1):
        path(m,[(0,1.48,-.053),(s*.085,1.505,-.053),(s*.124,1.572,-.053)],.017,'iron',kit.flat(4))
    finish(m, TALL, 66/95)
