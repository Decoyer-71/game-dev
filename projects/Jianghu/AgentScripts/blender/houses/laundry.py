from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.9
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

    for x in (-1.602,1.602):
        rod((x,0,0),(x,1.758,0),.093)
        for y in (0,1.408,1.593):
            rod((x,y,0),(x,y+.091,0),.132,'wood' if y==0 else 'paper',kit.knurl)
    def rope(x):
        return 1.329+.083*x*x
    line([(x,rope(x),0) for x in np.linspace(-1.6,1.6,17)],.026,'paper')
    for x,c,trim in [(-.934,'blue','white'),(0,'white','paper'),(.934,'red','door')]:
        y = rope(x)
        def cloth(u,v):
            w = .289-.08*sin(pi*v)
            return x+(u*2-1)*w,y-.061-1.131*(1-v)+.029*cos(4*pi*u)+.067*x*(u-.5),-.053+.028*sin(6*pi*u)
        m.drape(cloth,16,7,.536,1.157,c,kit.folds(4,2.6,.8))
        for s in (-1,1):
            a = x+s*.194
            m.block((x+s*.321,y-.392,0),(.214,.682,.185),lean=s*17,ramp=c,paint=kit.folds(2,2.6))
            m.block((x+s*.409,y-.684,0),(.228,.065,.196),lean=s*17,ramp=trim,paint=kit.beam)
            rod((a,rope(a)+.056,-.044),(a,rope(a)-.123,-.073),.034,'log')
            rod((a,y-.037,-.11),(x-s*.045,y-.344,-.124),.038,trim)
        rod((x-.239,y-.482,-.096),(x+.239,y-.482,-.096),.048,trim)
        rod((x-.049,y-.307,-.123),(x-.249,y-1.16,-.122),.024,trim)
    finish(m,TALL,174/91)
