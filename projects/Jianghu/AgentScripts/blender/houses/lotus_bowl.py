from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.1
THRIFTY = False


def build(m):
    def rod(a,b,r,c='wood',t=kit.pole,end=1):
        m.log(a,b,r,c,t,12,True,end)

    def orb(x,y,z,r,c,h=1,t=kit.flat(3)):
        m.ball(x,y,z,r,c,t,12,h)

    def disk(x,y,z,r,c,t=kit.flat(3)):
        m.coin((x,y,z),(0,1,0),r,c,t,16)

    def pot(x,z,profile,c,t=kit.pole):
        m.lathe(x,z,profile,c,t,16)

    pot(0,0,[(.146,.173),(.181,.316),(.277,.403),(.456,.438)],'ash',kit.carved(kit.fret(5),3.6))
    pot(0,0,[(.434,.452),(.494,.455),(.511,.413)],'stone',kit.smoothstone(4,False))
    disk(0,.482,0,.427,'jade',kit.flat(1))
    for a in np.arange(6)*pi/3:
        x,z = .296*sin(a),-.296*cos(a)
        orb(x,.131,z,.084,'stone',1.22)
        rod((x,0,z),(x,.128,z),.061,'stone')
    for x,y,z,r in [(-.173,.738,-.156,.14),(.068,.844,.051,.175),(.279,.678,-.095,.069)]:
        rod((x,.471,z),(x,y,z),.013,'green')
        for j in range(2):
            for a in np.arange(7)*2*pi/7+j*.39:
                u = r*(.642-.307*j)
                first = len(m.faces)
                pot(0,0,[(-.31*r,.063*r),(-.12*r,.31*r),(.177*r,.284*r),(.447*r,.017*r)],'rose',kit.flat(3+j))
                for pts,ns,_,_ in m.faces[first:]:
                    for p in pts:
                        d = u+p[1]*(1.07-.5*j)
                        p[:] = x+p[0]+d*sin(a),y+p[1]+j*.028,z+p[2]-d*cos(a)
        orb(x,y+r*.43,z,r*.37,'gold',.63,kit.flat(5))
    for i in range(10):
        a = i*2.4
        r = .097+.021*(i%3)
        orb(.262*sin(a),.511+.029*(i%4),.26*cos(a),r,'green',.343,kit.flat(2+i%3))
    finish(m,TALL,61/73)
