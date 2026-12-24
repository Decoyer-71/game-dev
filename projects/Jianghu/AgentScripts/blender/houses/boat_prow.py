"""밧줄을 감은 뱃머리"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.8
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


def build(m):
    stations = [(-.646,.334,0,.269),(-.273,.32,0,.282),(.107,.262,0,.308),
                (.314,.192,.109,.339),(.478,.112,.283,.42),(.572,.041,.446,.537)]
    def point(station,k,s):
        x,r,y,h = station
        v = k/3
        return (x,y+(h-y)*v,s*r*(.74+.26*v))
    for a,b in zip(stations,stations[1:]):
        for s in (-1,1):
            for k in range(3):
                m.quad([point(a,k,s),point(a,k+1,s),point(b,k+1,s),point(b,k,s)],
                       (.32,-.27,s),'wood',kit.beam)
                def inner(st,j):
                    x,y,z = point(st,j,s)
                    return (x,y,z*.918)
                m.quad([inner(a,k),inner(a,k+1),inner(b,k+1),inner(b,k)],
                       (-.32,.27,-s),'dark',kit.beam)
            rod(m,point(a,3,s),point(b,3,s),.049,'wood')
        m.quad([point(a,0,-1),point(a,0,1),point(b,0,1),point(b,0,-1)],(0,1,0),'wood',kit.planks)
    for x,r in [(-.433,.325),(.063,.269)]:
        for s in (-1,1):
            rod(m,(x,.013,s*r*.763),(x,.273,s*r),.046,'wood')
        box(m,x,.168,0,.117,.035,r*1.91)
    path(m,[(.082,.016,0),(.269,.045,0),(.471,.266,0),(.645,.726,0)],.078,'wood')
    box(m,.65,.689,0,.189,.057,.193,'wood')
    for j in range(3):
        p = np.array([.522+j*.027,.414+j*.057,0])
        rod(m,p,p+(.024,.049,0),.144-j*.019,'straw',kit.knurl)
    finish(m, TALL, 79/50)
