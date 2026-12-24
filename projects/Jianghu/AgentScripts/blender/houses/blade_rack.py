"""마을의 월도와 창과 검"""
import kit
from houses.parts_rock import finish

TALL = 1.5
THRIFTY = False


def box(m, x, y, z, w, h, d, color='wood', brush=kit.beam):
    m.box(x-w/2, x+w/2, y, y+h, z-d/2, z+d/2, color, brush, 'd')


def rod(m, a, b, r, color='wood', brush=kit.pole, tip=1):
    m.log(a, b, r, color, brush, 10, True, tip)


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


def grip(m,x,y,z,sign,color):
    rod(m,(x,y,z),(x,y+sign*.27,z),.046,color,kit.knurl)
    for h,r in [(0,.094),(.269,.059)]:
        v = y+sign*h
        rod(m,(x,v-.031,z),(x,v+.031,z),r,'gold')


def build(m):
    wood = 'wood'
    for s in (-1,1):
        x = s*0.479
        box(m,x,0,0,.205,.094,.407,wood)
        box(m,x,.092,0,.151,.088,.26,wood)
        box(m,x,.15,0,.105,0.782,.132,wood)
        for y in (.23,0.721):
            box(m,x,y,-.015,.142,.103,.189,wood)
            rod(m,(x,y+.052,-.104),(x,y+.052,-.128),.026,'log')
        box(m,x,0.924,0,.134,.067,.161,'log')
    for y in (.23,0.721):
        box(m,0,y,.026,0.958,.107,.097,wood)
    spear(m,0,1.334)
    grip(m,-.251,.919,-.086,-1,'door')
    rod(m,(-.251,.302,-.086),(-.251,.67,-.086),.029,'wood')
    edge(m,-.251,.919,-.086,[(0,0,.039),(.298,.007,.076),(.411,-.029,.069),(.506,-.122,.003)])
    grip(m,.265,1.096,-.086,1,'door')
    edge(m,.265,1.096,-.086,[(0,0,.051),(-.735,0,.044),(-.825,0,.001)])
    for x in (-.251,.265):
        box(m,x,.286,-.082,.115,.085,.123,'gold')
    finish(m, TALL, 62/84)
