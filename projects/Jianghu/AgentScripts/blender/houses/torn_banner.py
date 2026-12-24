from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 2.6
THRIFTY = False


def build(m):
    def rod(a,b,r,c='wood',t=kit.pole,end=1):
        m.log(a,b,r,c,t,12,True,end)

    def line(points,r,c='wood',t=kit.pole):
        # 꺾이는 곳에서 단면을 공유해 마디 사이에 틈이 생기지 않게 한다.
        p = np.array(points,float)
        closed = np.allclose(p[0],p[-1])
        axis = np.gradient(p,axis=0)
        if closed:
            axis[0] = axis[-1] = p[1]-p[-2]
        axis /= np.linalg.norm(axis,axis=1)[:,None]
        u = np.eye(3)[np.argmin(abs(axis[0]))]
        rings = []
        for n in axis:
            u = u-n*np.dot(u,n)
            u /= np.linalg.norm(u)
            v = np.cross(u,n)
            rings.append([u*cos(a)+v*sin(a) for a in np.arange(10)*pi/5])
        if closed:
            rings[-1] = rings[0]
        else:
            for i,s in [(0,-1),(-1,1)]:
                m.coin(p[i],s*axis[i],r,c,kit.flat(3),10)
        for j in range(len(p)-1):
            sheet = m.sheet(2*pi*r,np.linalg.norm(p[j+1]-p[j]),c,t)
            for i in range(10):
                ids = [(j,i),(j+1,i),(j+1,i+1),(j,i+1)]
                ns = [rings[k][l%10] for k,l in ids]
                m.quad([p[k]+r*n for (k,l),n in zip(ids,ns)],ns,c,t,sheet,
                       [(l/10,k-j) for k,l in ids])

    def pot(x,z,profile,c,t=kit.pole):
        m.lathe(x,z,profile,c,t,16)

    x = -.541
    pot(x,0,[(0,.142),(.068,.139),(.119,.077),(.322,.058),(.344,.086),(.397,.086),(.408,.055),(2.137,.057),(2.162,.103),(2.243,.087)],'slate',kit.pole)
    rod((x,2.223,0),(x,2.323,0),.048,'iron')
    rod((x,2.326,0),(x,2.607,0),.128,'slate',kit.flat(4),.031)
    line([(x,2.148,0),(-.067,2.069,0),(.286,2.113,0)],.033,'iron')
    for u in (x,):
        rod((u,2.144,0),(u,1.974,0),.024,'door')
    for j,(y,h,w,c) in enumerate([(1.194,.488,.916,'onyx'),(1.424,.742,1.197,'door')]):
        def flag(u,v):
            edge = .83+.151*sin(13*v+j)+.061*cos(28*v)
            return (x+w*u*edge,y+h*v-.347*u+.057*sin(6*u+v*3),-.051*j+.106*sin(8*u+4*v)*u)
        m.drape(flag,18,16,w,h,c,kit.folds(2,2.44,.74))
    for u in (-.352,.043):
        rod((u,2.095,0),(u,1.773,-.043),.021,'door')
    for y in (1.303,1.92,2.117):
        pot(x,0,[(y,.072),(y+.044,.075)],'door')
    finish(m,TALL,76/142)
