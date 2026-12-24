from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.9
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

    def disk(x,y,z,r,c,t=kit.flat(3)):
        m.coin((x,y,z),(0,1,0),r,c,t,16)

    profile = [(0,.226),(.131,.286),(.464,.407),(.589,.399),(.706,.334),(.758,.224),(.811,.215),(.827,.254),(.872,.247)]
    def glaze(rng,h,w):
        return 1.25+kit.smooth(rng,h,w,3)*2
    for i in range(-10,10):
        def point(j,k,d=0):
            y,r = profile[k]
            a = j*pi/10+[0,.08,-.185,.008,.098,.024,-.119,-.07,0][k]
            return (r-d)*sin(a),y,-(r-d)*cos(a)
        def limit(j):
            return {0:5,1:3,2:4,3:5,4:6,5:6}.get(j,8)
        for k in range(8):
            if k>=limit(i):
                continue
            a = (i+.5)*pi/10
            for d,s in [(0,1),(.037,-1)]:
                m.quad([point(i,k,d),point(i,k+1,d),point(i+1,k+1,d),point(i+1,k,d)],
                       (s*sin(a),s*(profile[k][1]-profile[k+1][1])*6,-s*cos(a)),'onyx',glaze if d==0 else kit.flat(1))
            if k+1==limit(i):
                m.quad([point(i,k+1),point(i,k+1,.037),point(i+1,k+1,.037),point(i+1,k+1)],(0,1,0),'soot',kit.flat(4))
            for j,s in [(i,-1),(i+1,1)]:
                if k>=limit(i+s):
                    m.quad([point(j,k),point(j,k+1),point(j,k+1,.037),point(j,k,.037)],(s*cos(a),0,s*sin(a)),'soot',kit.flat(4))
    disk(0,.015,0,.219,'onyx')
    line([(x,y,z) for x,y,z in [(.127,.595,-.386),(.045,.493,-.411),(-.012,.394,-.394),(.072,.251,-.331),(.043,.138,-.294)]],.012,'onyx',kit.flat(0))
    finish(m,TALL,68/72)
