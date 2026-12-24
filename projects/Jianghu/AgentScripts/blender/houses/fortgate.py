from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 4.6
THRIFTY = False


def build(m):
    def rod(a,b,r,c='wood',t=kit.pole,end=1):
        m.log(a,b,r,c,t,12,True,end)

    def orb(x,y,z,r,c,h=1,t=kit.flat(3)):
        m.ball(x,y,z,r,c,t,12,h)

    def pot(x,z,profile,c,t=kit.pole):
        m.lathe(x,z,profile,c,t,16)

    def box(x,y,z,w,h,d,c='wood',t=kit.beam):
        m.box(x-w/2,x+w/2,y,y+h,z-d/2,z+d/2,c,t,'')

    def oval(x,y,z,w,h,d,c,t=kit.flat(3),lean=0):
        first = len(m.faces)
        m.ball(0,0,0,w,c,t,14,h/w)
        for pts,ns,_,_ in m.faces[first:]:
            for p,n in zip(pts,ns):
                p[:] = x+p[0]+lean*p[1],y+p[1],z+p[2]*d/w
                n[1] -= lean*n[0]
                n[2] *= w/d
                n /= np.linalg.norm(n)

    def bone(a,b,r):
        rod(a,b,r,'paper',kit.flat(3),.87)
        for p in (a,b):
            for s in (-1,1):
                orb(p[0]+s*r*.68,p[1]+s*r*.37,p[2],r*.967,'paper')
    def horn(points,r):
        for j,(a,b) in enumerate(zip(points,points[1:])):
            rod(a,b,r[j],'paper',kit.flat(3.3),r[j+1]/r[j])
            if j:
                orb(*a,r[j],'paper')
    rod((-2.04,2.552,0),(2.04,2.552,0),.236,'wood')
    rod((-1.796,2.208,0),(1.796,2.208,0),.123,'dark')
    for s in (-1,1):
        x = 1.449*s
        for i in range(3):
            a = s*(1.921+.362*i)
            rod((a,0,.018),(a,1.527,.018),.183)
            rod((a,1.517,.018),(a,1.89,.018),.178,'log',kit.pole,.054)
            for y in (.249,1.083):
                for d in (-1,1):
                    rod((a-.078,y+d*.079,-.271),(a+.078,y-d*.079,-.271),.02,'straw')
        for y in (.249,1.083):
            rod((s*1.551,y,-.171),(s*2.922,y,-.171),.101)
        box(x,0,0,.568,.273,.614,'stone',kit.cracked(2,1))
        rod((x,.259,0),(x,2.964,0),.248)
        rod((s*1.046,0,.018),(s*1.046,2.413,.018),.084,'dark')
        for y in (.451,.546):
            pot(x,0,[(y,.267),(y+.077,.27)],'straw',kit.knurl)
        for d in (-1,1):
            rod((x-.215,2.536+d*.225,-.269),(x+.215,2.536-d*.225,-.269),.04,'straw',kit.knurl)
        bone((x-.141*s,1.456,-.276),(x+.132*s,1.598,-.277),.049)
        bone((x-.129*s,1.158,-.281),(x+.129*s,1.306,-.278),.055)
        horn([(x-.118*s,1.166,-.281),(x-.093*s,1.017,-.265),(x+.045*s,.877,-.29)],[.062,.041,.008])
        bone((.647*s,2.006,-.221),(1.116*s,2.146,-.204),.071)
        for a in (.456,.78,1.072):
            rod((s*a,2.348,-.126),(s*a,2.026,-.234),.032,'straw',kit.knurl)
            horn([(a*s,2.062,-.23),(s*(a+.036),1.928,-.221),(s*(a-.04),1.776+.091*cos(a*11),-.231)],[.059,.046,.008])
        a = x-.114
        rod((a,2.792,.101),(a,4.589,.101),.061,'dark')
        for y in (3.513,4.323):
            pot(a,.101,[(y,.086),(y+.072,.086)],'log',kit.knurl)
        def flag(u,v):
            f = .737+.212*sin(16*v)+.116*cos(v*27+s)
            return a+u*f,3.553+.819*v-.307*u+.064*sin(7*u+v*2),.107+.117*u*sin(7*u+v*3)
        m.drape(flag,16,23,1.017,.859,'onyx',kit.folds(4,1.773,1.29))
        horn([(s*.179,2.828,-.337),(s*.402,2.803,-.352),(s*.617,2.884,-.374),(s*.746,3.029,-.392),(s*.746,3.187,-.402),(s*.653,3.32,-.427)],[.117,.115,.093,.062,.04,.006])
    oval(0,2.669,-.337,.297,.305,.167,'paper',kit.smoothstone(3.3,False))
    oval(0,2.424,-.391,.163,.299,.141,'paper')
    box(0,2.117,-.394,.178,.217,.157,'paper')
    for s in (-1,1):
        oval(s*.172,2.548,-.481,.067,.086,.032,'night',kit.flat(0),s*.541)
        oval(s*.054,2.218,-.509,.028,.049,.021,'night',kit.flat(0),s*.29)
        rod((s*.072,2.126,-.463),(s*.065,2.066,-.465),.026,'white')
        rod((s*.121,2.637,-.481),(s*.253,2.719,-.446),.041,'paper')
    rod((0,2.319,-.53),(0,2.903,-.486),.019,'bronze')
    finish(m,TALL,372/288)
