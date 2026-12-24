from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.4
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

    for x,h,s,z in [(-.113,.812,-1,.049),(-.045,1.114,-1,.101),(.04,1.339,-1,.004),(.132,1.063,1,.061),(0,.949,1,.164)]:
        rod((x,0,z),(x*1.34,h-.168,z),.033,'wood')
        a = x*1.34
        line([(a,h-.19,z),(a,h-.061,z)]+[(a+s*.068*(1-cos(t)),h-.061+.068*sin(t),z) for t in np.linspace(0,pi,9)[1:]],.028,'iron',kit.flat(4))
        rod((a+s*.136,h-.061,z),(a+s*.145,h-.122,z),.028,'iron',end=.08)
    for y in (.098,.391):
        pot(.01,.06,[(y,.194),(y+.026,.202),(y+.073,.19),(y+.075,.14)],'straw',kit.knurl)
    finish(m,TALL,34/75)
