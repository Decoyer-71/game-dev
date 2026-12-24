from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.7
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

    def disk(x,y,z,r,c,t=kit.flat(3)):
        m.coin((x,y,z),(0,1,0),r,c,t,16)

    def pot(x,z,profile,c,t=kit.pole):
        m.lathe(x,z,profile,c,t,16)

    def box(x,y,z,w,h,d,c='wood',t=kit.beam):
        m.box(x-w/2,x+w/2,y,y+h,z-d/2,z+d/2,c,t,'')

    r = .183
    rod((0,0,0),(0,1.66,0),r,'wood')
    disk(0,1.664,0,r,'log',kit.rings)
    for s in (-1,1):
        for k in (-1,1):
            end = (s*.451,.061,k*.23)
            line([(0,.502,0),(s*.22,.456,k*.07),end],.057)
            box(s*.437,0,k*.23,.172,.122,.145)
            box(s*.246,.027,k*.23,.409,.071,.071)
    for j,(s,y) in enumerate([(-1,1.227),(1,1.04),(-1,.816)]):
        rod((s*.059,y,0),(s*(.509-.032*(j//2)),y+.031,-.317 if j!=3 else -.546),.066,'log',end=.85)
    for y in (.584,1.34):
        for j in range(3):
            a = y+.042*j
            pot(0,0,[(a,.19),(a+.019,.2),(a+.038,.191)],'straw',kit.knurl)
    finish(m,TALL,64/95)
