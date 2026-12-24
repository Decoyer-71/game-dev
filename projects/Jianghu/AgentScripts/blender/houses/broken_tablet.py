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

    def box(x,y,z,w,h,d,c='wood',t=kit.beam):
        m.box(x-w/2,x+w/2,y,y+h,z-d/2,z+d/2,c,t,'')

    for y,w,h in [(0,1,.105),(.105,.91,.153)]:
        box(0,y,.165,w,h,.415-y,'tomb',kit.cracked(3,1))
    outline = [(-.39,.25),(-.39,.992),(-.23,1.175),(-.06,1.189),(.049,1.075),(.063,.974),(.131,.955),(.148,.809),(.26,.899),(.343,.82),(.343,.25)]
    for (x,y),(u,v) in zip(outline,outline[1:]):
        if u>x:
            m.quad([(x,.25,0),(x,y,0),(u,v,0),(u,.25,0)],(0,0,-1),'tomb',kit.smoothstone(3,False))
        m.quad([(x,y,0),(x,y,.223),(u,v,.223),(u,v,0)],(y-v,u-x,0),'tomb',kit.smoothstone(4))
    line([(x,y,-.01) for x,y in [(-.261,.524),(-.261,.871),(-.177,.957),(.004,.957),(.11,.868)]],.023,'tomb')
    line([(x,y,-.01) for x,y in [(-.263,.444),(-.26,.314),(.231,.314),(.246,.794)]],.022,'tomb')
    for pts in [[(-.35,.56),(-.182,.541),(-.051,.397)],[(.14,.818),(.093,.78),(.051,.714)],[(.036,1.057),(-.064,.99)]]:
        line([(x,y,-.013) for x,y in pts],.012,'slate',kit.flat(0))
    for x,z,r in [(-.531,.114,.108),(.518,.077,.118),(.379,-.084,.092),(-.342,-.014,.065)]:
        orb(x,.022,z,r,'tomb',.75)
    finish(m,TALL,83/84)
