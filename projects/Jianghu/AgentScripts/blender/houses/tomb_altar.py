from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.0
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

    def orb(x,y,z,r,c,h=1,t=kit.flat(3)):
        m.ball(x,y,z,r,c,t,12,h)

    def disk(x,y,z,r,c,t=kit.flat(3)):
        m.coin((x,y,z),(0,1,0),r,c,t,16)

    def pot(x,z,profile,c,t=kit.pole):
        m.lathe(x,z,profile,c,t,16)

    def box(x,y,z,w,h,d,c='wood',t=kit.beam):
        m.box(x-w/2,x+w/2,y,y+h,z-d/2,z+d/2,c,t,'')

    for s in (-1,1):
        x = s*.323
        box(x,0,.219,.172,.089,.359,'tomb',kit.smoothstone(3))
        box(x,.082,.219,.112,.278,.26,'tomb',kit.cracked())
        box(x,.313,.219,.166,.107,.31,'tomb')
        m.block((x*.741,.325,.168),(.24,.063,.119),lean=-s*42,ramp='tomb')
        box(.41*s,.506,.212,.116,.101,.411,'tomb',kit.cracked())
    box(0,.363,.22,.801,.071,.333,'tomb',kit.carved(kit.fret(3)))
    box(0,.408,.217,.937,.114,.441,'tomb',kit.smoothstone(4))
    pot(0,.221,[(.552,.116),(.624,.169),(.695,.135),(.72,.156),(.744,.118)],'bronze')
    disk(0,.73,.221,.127,'old')
    for x in (-.09,0,.09):
        rod((x,.736,.21),(x,1.012-abs(x)*.32,.21),.011,'red')
        orb(x,1.012-abs(x)*.32,.21,.014,'gold')
    for s in (-1,1):
        line([(s*.129,.644,.223),(s*.198,.654,.223),(s*.21,.743,.223),(s*.23,.743,.223)],.023,'bronze')
        rod((s*.098,.522,.166),(s*.082,.605,.166),.024,'bronze')
    finish(m,TALL,55/59)
