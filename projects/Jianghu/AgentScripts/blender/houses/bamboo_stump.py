from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.8
THRIFTY = False


def build(m):
    def disk(x,y,z,r,c,t=kit.flat(3)):
        m.coin((x,y,z),(0,1,0),r,c,t,16)

    def pot(x,z,profile,c,t=kit.pole):
        m.lathe(x,z,profile,c,t,16)

    pot(0,0,[(0,.241),(.297,.234),(.315,.269),(.354,.268),(.369,.237),(.684,.249)],'green',kit.pole)
    pot(0,0,[(.677,.255),(.711,.253),(.71,.151)],'paper',kit.flat(3))
    disk(0,.691,0,.168,'bronze',kit.flat(2))
    finish(m,TALL,35/51)
