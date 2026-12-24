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

    def oval(x,y,z,w,h,d,c,t=kit.flat(3),lean=0):
        first = len(m.faces)
        m.ball(0,0,0,w,c,t,14,h/w)
        for pts,ns,_,_ in m.faces[first:]:
            for p,n in zip(pts,ns):
                p[:] = x+p[0]+lean*p[1],y+p[1],z+p[2]*d/w
                n[1] -= lean*n[0]
                n[2] *= w/d
                n /= np.linalg.norm(n)

    for x,y,z,r in [(0,.05,.34,.45),(-.248,.027,.211,.232),(.267,.026,.21,.236),(-.066,.205,.315,.301)]:
        oval(x,y,z,r,r*.68,r*.65,'old',lambda rng,h,w:2.7+kit.smooth(rng,h,w,4)*1.2)
    for x,z,r in [(-.37,.03,.082),(-.17,.01,.041),(.31,.049,.094),(.414,.204,.049)]:
        orb(x,.027,z,r,'iron',.66)
    for x,z in [(-.28,.034),(.198,.022),(.42,.117),(-.44,.171)]:
        m.tuft(x,0,z,.146,'straw')
    m.block((.105,.458,.242),(.23,.245,.041),lean=-22,ramp='iron',paint=kit.smoothstone(4))
    rod((.067,.38,.211),(.159,.599,.211),.031,'slate')
    rod((.155,.59,.211),(.293,.942,.211),.026,'wood')
    line([(.29,.912,.211),(.206,1.007,.211),(.234,1.065,.211),(.412,.991,.211),(.389,.942,.211),(.29,.912,.211)],.024)
    finish(m,TALL,65/62)
