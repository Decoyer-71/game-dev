from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.0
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

    def disk(x,y,z,r,c,t=kit.flat(3)):
        m.coin((x,y,z),(0,1,0),r,c,t,16)

    def pot(x,z,profile,c,t=kit.pole):
        m.lathe(x,z,profile,c,t,16)

    def ring(x,y,z,w,h,r,c,turn=0):
        a = np.radians(turn)
        line([(x+w*cos(v)*cos(a),y+h*sin(v),z+w*cos(v)*sin(a))
              for v in np.linspace(0,2*pi,17)],r,c)

    pot(0,0,[(.211,.198),(.26,.38),(.34,.442),(.483,.413),(.54,.383),(.59,.439),(.64,.42),(.648,.352)],'old',kit.smoothstone(3,False))
    disk(0,.61,0,.394,'night')
    for x,z in [(-.29,-.165),(.29,-.165),(0,.309)]:
        line([(x*1.26,.043,z),(x,.075,z),(x*1.086,.19,z),(x*.94,.271,z)],.055,'old')
        orb(x,.211,z,.087,'old')
    for s in (-1,1):
        line([(s*x,y,0) for x,y in [(.384,.57),(.49,.58),(.51,.731),(.59,.727),(.592,.666),(.551,.666)]],.039,'old')
        line([(s*x,y,-.446+x*x*1.32) for x,y in [(0,.33),(.19,.33),(.19,.451),(.083,.451),(.083,.393),(.136,.393)]],.015,'bronze',kit.flat(5))
        ring(s*.289,.393,-.315,.061,.062,.016,'bronze',s*41)
    for j in range(3):
        for k in range(5-2*j):
            x = (k-2+j)*.135
            for z in (-.11,.095):
                y = .647+j*.097+.018*sin(k*3+z*5)
                m.block((x,y,z),(.164,.113,.18),turn=k*31,lean=18*cos(k+z*9),ramp='paper',paint=kit.smoothstone(3.6))
    finish(m,TALL,71/62)
    m.blaze(0, TALL*.78, TALL*.42, TALL*.6)
