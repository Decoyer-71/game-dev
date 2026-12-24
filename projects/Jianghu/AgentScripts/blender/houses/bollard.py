"""나루의 닻줄 매는 말뚝"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.9
THRIFTY = False


def turn(m, profile, color, brush=kit.pole, x=0, z=0, count=20):
    m.lathe(x, z, profile, color, brush, count)


def build(m):
    turn(m,[(0,.219),(.027,.241),(.69,.229),(.761,.247),(.809,.246),(.842,.207)],
         'wood',kit.pole,count=16)
    m.coin((0,.842,0),(0,1,0),.207,'log',kit.rings,16)
    for k in range(2):
        def coil(a,b):
            r = .242+.046*np.cos(b)
            return (r*np.sin(a),.302+k*.163+.049*np.sin(b)+(1-2*k)*.055*np.sin(a),-r*np.cos(a))
        for j in range(32):
            a,c = j*np.pi/16,(j+1)*np.pi/16
            for q in range(10):
                b,d = q*np.pi/5,(q+1)*np.pi/5
                m.quad([coil(a,b),coil(a,d),coil(c,d),coil(c,b)],
                       (np.sin(a)*np.cos(b),np.sin(b),-np.cos(a)*np.cos(b)),
                       'straw',kit.flat(2+(q+j)%3))
    finish(m, TALL, 43/69)
