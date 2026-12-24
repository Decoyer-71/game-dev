"""대장간의 모루와 쇠메"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.9
THRIFTY = False


def box(m, x, y, z, w, h, d, color='wood', brush=kit.beam):
    m.box(x-w/2, x+w/2, y, y+h, z-d/2, z+d/2, color, brush, 'd')


def turn(m, profile, color, brush=kit.pole, x=0, z=0, count=20):
    m.lathe(x, z, profile, color, brush, count)


def rod(m, a, b, r, color='wood', brush=kit.pole, tip=1):
    m.log(a, b, r, color, brush, 10, True, tip)


def build(m):
    def bark(rng,h,w):
        tone = kit.planks(rng,h,w,5,3.1)
        patch = kit.smooth(rng,h,w,4)+np.arange(h)[:,None]/h
        return np.where(patch>1.51,13,tone)
    turn(m,[(0,.389),(.273,.334)],'wood|rock_moss',bark)
    m.coin((0,.274,0),(0,1,0),.334,'log',kit.rings,20)
    for x in (-.178,.178):
        for z in (-.098,.098):
            box(m,x,.278,z,.149,.074,.147,'iron',kit.smoothstone(3.7))
    for s in (-1,1):
        rows = [(.315,.221,.129),(.404,.143,.087),(.495,.174,.096),(.561,.261,.137)]
        for (y,r,d),(h,q,t) in zip(rows,rows[1:]):
            m.quad([(-r,y,d*s),(-q,h,t*s),(q,h,t*s),(r,y,d*s)],
                   (0,(d-t)/(h-y),s),'iron',kit.smoothstone(3))
            m.quad([(r*s,y,-d),(q*s,h,-t),(q*s,h,t),(r*s,y,d)],
                   (s,(r-q)/(h-y),0),'iron',kit.smoothstone(3))
    box(m,.065,.555,0,.645,.114,.276,'iron',kit.smoothstone(3.6))
    rod(m,(-.249,.587,0),(-.477,.641,0),.096,'iron',tip=.24)
    box(m,-.092,.672,0,.153,.212,.138,'soot',kit.smoothstone(3))
    for z in (-.099,.069):
        box(m,-.092,.691,z,.122,.167,.053,'iron',kit.smoothstone(3.6))
    rod(m,(-.036,.782,0),(.377,.703,0),.047,'wood')
    for k in range(4):
        p = np.array([.136+k*.048,.749-k*.009,0])
        rod(m,p,p+(.033,-.006,0),.054,'straw',kit.knurl)
    finish(m, TALL, 47/50)
