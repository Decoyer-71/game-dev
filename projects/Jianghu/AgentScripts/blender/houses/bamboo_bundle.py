from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.8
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

    def cane(a,b,r,count):
        a,b = np.array(a),np.array(b)
        v = (b-a)/np.linalg.norm(b-a)
        rod(a,b,r,'green',kit.pole)
        for j in range(1,count):
            p = a+(b-a)*j/count
            rod(p-v*r*.18,p+v*r*.18,r*1.13,'green',kit.flat(3))
            rod(p+v*r*.12,p+v*r*.22,r*1.12,'straw',kit.flat(4))
        for p,n in [(a,-v),(b,v)]:
            m.coin(p+n*.004,n,r,'paper',kit.flat(3),12)
            m.coin(p+n*.009,n,r*.61,'bronze',kit.flat(1),12)

    for j in range(3):
        for i in range(3-j):
            z = (i-1+j*.5)*.242
            cane((-.728-z*.49,.118+j*.211,z+.214),(.733-z*.49,.118+j*.211,z-.214),.126,2)
    for x in (-.392,.391):
        path = [(x+.293*z,y,z-.293*x) for z,y in [(-.322,.03),(-.37,.151),(-.108,.647),(0,.682),(.108,.647),(.37,.151),(.322,.03),(.21,.013),(-.21,.013),(-.322,.03)]]
        line(path,.042,'straw',kit.knurl)
    finish(m,TALL,104/48)
