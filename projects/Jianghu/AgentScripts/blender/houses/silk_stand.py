from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.0
THRIFTY = False


def build(m):
    def rod(a,b,r,c='wood',t=kit.pole,end=1):
        m.log(a,b,r,c,t,12,True,end)

    def pot(x,z,profile,c,t=kit.pole):
        m.lathe(x,z,profile,c,t,16)

    def box(x,y,z,w,h,d,c='wood',t=kit.beam):
        m.box(x-w/2,x+w/2,y,y+h,z-d/2,z+d/2,c,t,'')

    for s in (-1,1):
        for z in (.12,.62):
            box(.592*s,0,z,.104,.537,.108)
            box(.55*s,.305,z,.18,.107,.116,'dark')
        box(0,.14,z,1.23,.064,.08,'dark')
    box(0,.44,.37,1.32,.09,.703)
    box(0,.52,.37,1.39,.096,.758,'log')
    for j,c in enumerate(('jade','rose','gold')):
        x = (j-1)*.343
        for k,z in enumerate((.34,.53,.64)):
            y = .687+k*.112
            rod((x-.175,y,z),(x+.175,y,z),.09,(c,('rose','gold','jade')[j],c)[k],kit.folds(2))
        def cloth(u,v):
            a = v*pi/2
            return x+.337*(u-.5),.31+.489*sin(a)+.012*cos(u*12),-.082+.416*(1-cos(a))**2+.014*sin(u*12)
        def brocade(rng,h,w):
            y,xs = np.mgrid[:h,:w]
            a,b = xs-w*.5,y%15-7
            r = np.hypot(a,b)
            return np.where(((r+np.arctan2(b,a)*.84)%5.28<1.8)&(r<7)|(y==h-3)|(y==h-6),14,kit.folds(2)(rng,h,w))
        m.drape(cloth,9,10,.34,.68,c+'|'+('rose' if j==1 else 'paper'),brocade)
    finish(m,TALL,80/59)
