from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 2.0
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

    def box(x,y,z,w,h,d,c='wood',t=kit.beam):
        m.box(x-w/2,x+w/2,y,y+h,z-d/2,z+d/2,c,t,'')

    for s in (-1,1):
        x = .84*s
        for z in (.13,.83):
            box(x,0,z,.15,.6,.15)
        box(x,.52,.72,.115,1.48,.12)
        box(x*.89,.27,.15,.24,.13,.18,'dark')
        box(x*.89,.34,.14,.18,.09,.22,'log')
    box(0,.12,.13,1.7,.09,.09)
    box(0,.39,.49,1.78,.2,.74,'dark')
    box(0,.53,.49,1.98,.115,.89,'log')
    rod((-.99,1.89,.72),(.99,1.89,.72),.054,'log')
    def clouds(rng,h,w):
        y,x = np.mgrid[:h,:w]
        t = 3+kit.smooth(rng,h,w,4)
        a,b = (x%32-15),y-h*.51
        angle = np.arctan2(b,a)
        swirl = ((np.hypot(a,b)+angle*1.25)%7.85<2.6)&(np.hypot(a,b)<10)
        return np.where((x<5)|(x>=w-5)|swirl|(abs(b-6*sin_wave(x))<1.3),13,t)
    def sin_wave(x):
        return np.sin(x*.2)
    def shade(u,v):
        return (1.91*(u-.5),1.63+.27*v-.08*sin(pi*u)+.024*cos(10*pi*u),.02+.89*v)
    m.drape(shade,30,5,1.91,.94,'jade|paper',clouds)
    for j in range(11):
        x = (j-5)*.173
        y = shade((j+.5)/11,0)[1]
        box(x,y-.126,.025,.17,.15,.052,'paper' if j%2==0 else 'jade',kit.folds(1))
    for x,r,c in [(-.61,.163,'straw'),(-.31,.14,'paper'),(.12,.195,'jade'),(.42,.128,'teal'),(.67,.114,'door')]:
        pot(x,.674,[(.645,r*.64),(.67+r,r),(.67+1.52*r,.86*r),(.68+1.8*r,.53*r),(.7+1.96*r,.64*r)],c,kit.folds(5))
        disk(x,.7+1.96*r,.674,.64*r,'paper' if x<.3 else c)
        pot(x,.674,[(.675+1.75*r,.66*r),(.709+1.75*r,.64*r)],'bronze')
        if c=='jade':
            pot(x,.674,[(.78,r),(.89,r*1.01)],'paper',kit.carved(kit.fret(2)))
    for j,c in enumerate(['green','red','paper','straw']):
        x = (j-1.5)*.425
        box(x,.645,.29,.418,.086,.39,'log')
        for u in (-1,0,1):
            for v in (-1,0,1):
                a,b = x+.11*u,.29+.093*v
                y = .748+.046*(1-abs(u))+.03*v
                if j==2:
                    rod((a,y-.025,b-.046),(a+.055,y+.102,b+.02),.045,c,end=.4)
                else:
                    orb(a,y,b,.065,c,1.3 if j==0 else .9,kit.flat(2+(u+v)%3))
    finish(m,TALL,102/106)
