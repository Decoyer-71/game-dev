"""두 통발과 옆으로 눕힌 통발"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.0
THRIFTY = False


def turn(m, profile, color, brush=kit.pole, x=0, z=0, count=20):
    m.lathe(x, z, profile, color, brush, count)


def trap(m, size):
    profile = [(0,.281),(.133,.301),(.382,.266),(.633,.181),(.724,.128)]
    for j in range(14):
        a = j*np.pi/7
        line = [(size*r*np.sin(a),size*y,size*r*np.cos(a)) for y,r in profile]
        for p,q in zip(line,line[1:]):
            m.log(p,q,.017*size,'straw',kit.pole,10,False)
    for y,r in profile:
        turn(m,[(size*(y+v),size*(r+u)) for v,u in
                [(0,.015),(.016,.032),(.044,.026),(.047,-.017),(.006,-.019)]],
             'straw',kit.knurl,count=16)
    m.coin((0,.014,0),(0,1,0),.279*size,'wood',kit.sheaf,16)
    m.coin((0,.01,0),(0,-1,0),.283*size,'wood',kit.sheaf,16)


def build(m):
    with m.moved(.044,0,.343):
        trap(m,1.19)
    with m.moved(.544,0,-.069):
        trap(m,.891)
    first = len(m.faces)
    trap(m,.777)
    rot = np.array([[.49,.871,0],[0,0,1],[.871,-.49,0]])
    for pts,ns,_,_ in m.faces[first:]:
        for p,n in zip(pts,ns):
            p[:] = rot @ p + (-.592,.241,-.131)
            n[:] = rot @ n
    finish(m, TALL, 79/56)
