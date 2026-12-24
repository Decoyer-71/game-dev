from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.3
THRIFTY = False


def build(m):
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

    def orb(x,y,z,r,c,h=1,t=kit.flat(3)):
        m.ball(x,y,z,r,c,t,12,h)

    def pot(x,z,profile,c,t=kit.pole):
        m.lathe(x,z,profile,c,t,16)

    def box(x,y,z,w,h,d,c='wood',t=kit.beam):
        m.box(x-w/2,x+w/2,y,y+h,z-d/2,z+d/2,c,t,'')

    def ring(x,y,z,w,h,r,c,turn=0):
        a = np.radians(turn)
        line([(x+w*cos(v)*cos(a),y+h*sin(v),z+w*cos(v)*sin(a))
              for v in np.linspace(0,2*pi,17)],r,c)

    box(-.231,0,0,.482,.153,.429,'iron',kit.smoothstone(3))
    pot(-.231,0,[(.144,.201),(.219,.197),(.259,.142),(.318,.139),(.345,.113),(.72,.113),(.754,.181),(.882,.184),(.94,.102),(.971,.087)],'iron',kit.smoothstone(3,False))
    orb(-.231,1.081,0,.131,'iron',1,kit.smoothstone(3,False))
    for s in (-1,1):
        orb(-.231+s*.161,.079,-.213,.032,'iron')
        ring(-.231+s*.096,.818,-.151,.049,.047,.016,'soot',s*29)
    for i in range(6):
        a = i/5
        x,y = -.03+.487*a,.811-.192*sin(a*2.39)
        ring(x,y,0,.078,.054,.017,'iron',17 if i%2 else -22)
    finish(m,TALL,63/73)
