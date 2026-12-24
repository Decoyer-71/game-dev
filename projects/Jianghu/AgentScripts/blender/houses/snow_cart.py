from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.2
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

    def pot(x,z,profile,c,t=kit.pole):
        m.lathe(x,z,profile,c,t,16)

    def box(x,y,z,w,h,d,c='wood',t=kit.beam):
        m.box(x-w/2,x+w/2,y,y+h,z-d/2,z+d/2,c,t,'')

    def oval(x,y,z,w,h,d,c,t=kit.flat(3),lean=0):
        first = len(m.faces)
        m.ball(0,0,0,w,c,t,14,h/w)
        for pts,ns,_,_ in m.faces[first:]:
            for p,n in zip(pts,ns):
                p[:] = x+p[0]+lean*p[1],y+p[1],z+p[2]*d/w
                n[1] -= lean*n[0]
                n[2] *= w/d
                n /= np.linalg.norm(n)

    def ring(x,y,z,w,h,r,c,turn=0):
        a = np.radians(turn)
        line([(x+w*cos(v)*cos(a),y+h*sin(v),z+w*cos(v)*sin(a))
              for v in np.linspace(0,2*pi,17)],r,c)

    def wheel(x,y,z,r,c):
        for f,color,w in [(1,c,.129),(.88,'dark',.046),(1.09,'iron',.044)]:
            ring(x,y,z,r*f,r*f,r*w,color)
        for a in np.arange(10)*pi/5:
            rod((x,y,z),(x+r*cos(a),y+r*sin(a),z),r*.061,'wood')
        rod((x,y,z-.082),(x,y,z+.076),r*.217,c)
        rod((x,y,z-.105),(x,y,z-.075),r*.128,'iron')

    box(.302,.073,.379,1.074,.111,.639,'old')
    for x,y,z,w,h in [(.446,.167,.247,.741,.358),(.169,.527,.432,.539,.398),(.642,.532,.391,.384,.286)]:
        box(x,y,z,w,h,.396,'old',lambda r,h,w:kit.planks(r,h,w,6,2.6))
        for s in (-1,1):
            box(x+s*w*.32,y,z,.029,h+.009,.422,'soot')
        oval(x,y+h,z,w*.607,.089,.277,'white',kit.flat(4))
        for j in range(4):
            orb(x+w*(j-1.5)*.223,y+h+.011,z-.148,.117,'white',.51,kit.flat(4))
    wheel(-.343,.467,-.167,.42,'old')
    for a in np.linspace(.526,2.61,10):
        orb(-.343+.44*cos(a),.467+.441*sin(a),-.167,.124,'white',.56,kit.flat(5))
    for x,z in [(.152,-.194),(.368,-.106),(.753,.122)]:
        orb(x,.144,z,.173,'old',.879,kit.folds(5))
        orb(x,.296,z,.079,'white',.58,kit.flat(5))
        pot(x,z,[(.239,.111),(.268,.112)],'soot')
    for x in (-.694,-.517,-.099,.693,.829):
        orb(x,.05,-.225,.142,'white',.355,kit.flat(5))
    finish(m,TALL,115/70)
