"""일곱 말뚝을 두 줄 가로장에 새끼로 묶은 목책."""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 3.4


def bark(rng,h,w):
    x = np.arange(w)/w
    tone = kit.beam(rng,h,w,2.7,False) + 1.6*np.cos((x+.07)*np.pi*2)
    tone[-2:] = 0
    return tone


def cord(rng,h,w):
    y,x = np.mgrid[:h,:w]
    return np.where((x+y)%4==0,1,4.4)-1.5*(x==w-1)


def knot(m,x,y,z,r):
    for s in (-1,1):
        m.quad([(x-s*r-.37*r,y-r,z),(x+s*r-.37*r,y+r,z),
                (x+s*r+.37*r,y+r,z),(x-s*r+.37*r,y-r,z)],(0,0,-1),'straw',cord)
        z -= r*.31


def stake(m,x,z,h,r,lean=0):
    p = (x+lean,h-r*2,z)
    m.log((x,0,z),p,r,'wood',bark,6,False)
    m.log(p,(x+lean*1.25,h,z),r,'log',lambda g,h,w: kit.beam(g,h,w,4.3,False),6,False,.028)


def build(m):
    for y in (.63,2.01):
        m.log((-2.56,y,-.39),(2.56,y,-.39),.21,'wood',kit.pole,8)
    for i in range(-3,4):
        x = i*.70
        stake(m,x,0,3.48,.347)
        for y in (.63,2.01):
            knot(m,x,y,-.617,.172)
    finish(m,TALL,249/163)
