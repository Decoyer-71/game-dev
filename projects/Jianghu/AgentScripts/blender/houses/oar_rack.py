"""네 자루의 나무 노"""
import kit
from houses.parts_rock import finish

TALL = 1.6
THRIFTY = False


def box(m, x, y, z, w, h, d, color='wood', brush=kit.beam):
    m.box(x-w/2, x+w/2, y, y+h, z-d/2, z+d/2, color, brush, 'd')


def rod(m, a, b, r, color='wood', brush=kit.pole, tip=1):
    m.log(a, b, r, color, brush, 10, True, tip)


def build(m):
    wood = 'wood'
    for s in (-1,1):
        x = s*0.529
        box(m,x,0,0,.205,.094,.407,wood)
        box(m,x,.092,0,.151,.088,.26,wood)
        box(m,x,.15,0,.105,0.757,.132,wood)
        for y in (.23,0.696):
            box(m,x,y,-.015,.142,.103,.189,wood)
            rod(m,(x,y+.052,-.104),(x,y+.052,-.128),.026,'dark')
        box(m,x,0.899,0,.134,.067,.161,'dark')
    for y in (.23,0.696):
        box(m,0,y,.026,1.058,.107,.097,wood)
    for x in (-.387,-.129,.129,.387):
        rod(m,(x,.296,-.084),(x,1.245,-.084),.031,'log')
        for (a,r),(b,t) in zip([(1.123,.036),(1.331,.117),(1.619,.117)],
                               [(1.331,.117),(1.619,.117),(1.651,.088)]):
            for s in (-1,1):
                for side in (-1,1):
                    m.quad([(x,a,-.084+.039*side),(x,b,-.084+.039*side),
                            (x+s*t,b,-.084),(x+s*r,a,-.084)],(s*.327,0,side),'log',kit.beam)
        box(m,x,1.636,-.084,.176,.022,.054,'wood')
        box(m,x,.723,-.045,.051,.04,.104,'bronze')
        rod(m,(x,.724,-.084),(x,.767,-.084),.043,'bronze')
    finish(m, TALL, 71/90)
