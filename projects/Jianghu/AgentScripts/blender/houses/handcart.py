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

    def box(x,y,z,w,h,d,c='wood',t=kit.beam):
        m.box(x-w/2,x+w/2,y,y+h,z-d/2,z+d/2,c,t,'')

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

    for z in (.035,.52):
        box(0,.245,z,1.13,.069,.068)
        box(-.204,.411,z,.838,.085,.074,'log')
        for x in (-.55,.12):
            box(x,.3,z,.064,.127,.056)
        wheel(-.278,.211,z-.074,.187,'wood')
    box(-.207,.32,.277,.79,.075,.496,'dark')
    rod((-.278,.211,-.069),(-.278,.211,.57),.045)
    box(.106,0,.301,.068,.25,.08)
    for x,y,z,w,h in [(-.354,.397,.295,.423,.417),(-.354,.815,.295,.425,.041),(.008,.396,.262,.264,.29)]:
        box(x,y,z,w,h,.388,'log',lambda r,h,w:kit.planks(r,h,w,7,3,False))
        for u in (-1,1):
            box(x+.115*w*u,y-.001,z,.025,h+.007,.403,'bronze',kit.knurl)
    finish(m,TALL,64/54)
