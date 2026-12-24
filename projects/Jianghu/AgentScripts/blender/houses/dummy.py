from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.9
THRIFTY = False


def build(m):
    def rod(a,b,r,c='wood',t=kit.pole,end=1):
        m.log(a,b,r,c,t,12,True,end)

    def disk(x,y,z,r,c,t=kit.flat(3)):
        m.coin((x,y,z),(0,1,0),r,c,t,16)

    r = .215
    rod((0,0,0),(0,1.66,0),r,'log')
    disk(0,1.664,0,r,'log',kit.rings)
    for s in (-1,1):
        for k in (-1,1):
            end = (s*.451,.061,k*.23)
            rod((0,.283,0),end,.072,'log')
    for j,(s,y) in enumerate([(-1,1.368),(1,1.194),(-1,.789),(1,.517)]):
        rod((s*.059,y,0),(s*(.509-.032*(j//2)),y+.031,-.317 if j!=3 else -.546),.066,'log',end=.85)
    finish(m,TALL,53/91)
