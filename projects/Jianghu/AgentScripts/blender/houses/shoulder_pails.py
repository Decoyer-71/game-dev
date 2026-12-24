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

    def staves(rng,h,w):
        x = np.arange(w)*12//w
        return kit.smooth(rng,h,w,3)+2.8-(x!=np.roll(x,1))*2+(x%3)*.21
    for s in (-1,1):
        x = s*.302
        pot(x,0,[(0,.134),(.31,.169),(.336,.172),(.347,.149)],'wood',staves)
        disk(x,.318,0,.154,'teal',kit.flat(3))
        for y,r in [(.029,.144),(.215,.164)]:
            pot(x,0,[(y,r),(y+.044,r+.007),(y+.046,r-.004)],'iron',kit.knurl)
        line([(x-.163,.25,0)]+[(x-.164*cos(a),.389+.137*sin(a),0) for a in np.linspace(0,pi,13)]+[(x+.163,.25,0)],.023)
        for side in (-1,1):
            orb(x+.164*side,.277,0,.028,'bronze')
        rod((x,.526,0),(x,.847,0),.016,'straw',kit.knurl)
        for y in (.516,.834):
            pot(x,0,[(y-.03,.041),(y+.047,.041)],'straw',kit.knurl)
        orb(s*.405,.858,0,.061,'wood')
    line([(x,.93-.54*x*x,0) for x in np.linspace(-.41,.41,17)],.048)
    rod((-.082,.929,0),(.082,.929,0),.059,'straw',kit.knurl)
    finish(m,TALL,72/73)
