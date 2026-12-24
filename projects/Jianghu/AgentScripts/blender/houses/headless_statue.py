from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 2.3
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

    def oval(x,y,z,w,h,d,c,t=kit.flat(3),lean=0):
        first = len(m.faces)
        m.ball(0,0,0,w,c,t,14,h/w)
        for pts,ns,_,_ in m.faces[first:]:
            for p,n in zip(pts,ns):
                p[:] = x+p[0]+lean*p[1],y+p[1],z+p[2]*d/w
                n[1] -= lean*n[0]
                n[2] *= w/d
                n /= np.linalg.norm(n)

    def granite(rng,h,w):
        return 2.8+kit.smooth(rng,h,w,3)*1.3+rng.random((h,w))*.45
    for y,w,h,d in [(0,1.53,.164,.978),(.164,1.323,.325,.81),(.489,1.417,.174,.915)]:
        box(0,y,.453,w,h,d,'slate',kit.carved(kit.cloud(10,31)) if y==.164 else kit.cracked(3.3,1))
    line([(x,y,-.042 if y<.16 else .036 if y<.48 else -.015) for x,y in [(0,0),(.09,.155),(.042,.228),(.149,.361),(.083,.467),(.122,.51),(.16,.658)]],.019,'onyx')
    c = 'slate'
    oval(0,1.042,.46,.522,.518,.383,c,granite)
    oval(-.027,1.563,.499,.384,.539,.292,c,granite,-.079)
    oval(-.062,1.842,.47,.435,.245,.284,c,granite)
    pot(-.066,.462,[(1.973,.182),(2.179,.135),(2.197,.104)],c,granite)
    disk(-.066,2.189,.462,.11,'onyx',kit.flat(1))
    for i in range(3):
        line([(-.339+i*.134,1.459,.188),(-.176+i*.115,1.667,.161),(.123+i*.074,1.948,.236)],.056,c,granite)
    line([(-.314,1.972,.34),(-.175,1.827,.167),(-.028,1.695,.157)],.068,c,granite)
    oval(.337,1.823,.468,.151,.135,.176,c,granite,.65)
    oval(-.422,1.554,.419,.186,.451,.246,c,granite,.28)
    oval(-.462,1.285,.229,.203,.351,.237,c,granite,.55)
    oval(-.344,1.019,.263,.21,.342,.238,c,granite)
    oval(-.347,.731,.161,.164,.114,.197,c,granite)
    oval(-.257,1.284,.047,.137,.168,.111,c,granite,-.72)
    for j in range(4):
        oval(-.326+j*.052,1.216,-.023,.031,.086,.045,c,granite,-.34)
    oval(.396,.856,.296,.194,.287,.276,c,granite,-.55)
    for j in range(3):
        line([(-.19,1.34-j*.144,.111),(-.084,1.149-j*.153,.046),(.081,1.025-j*.157,.043),(.21,1.124-j*.137,.071),(.284,1.365-j*.117,.168)],.053,c,granite)
    oval(0,1.422,.442,.496,.074,.433,'onyx',kit.flat(4))
    orb(.024,1.426,.022,.098,c)
    rod((.014,1.414,.058),(-.029,1.193,.033),.047,c)
    for x,y,z in [(-.376,1.79,.348),(-.463,1.7,.358),(.43,1.042,.168),(-.532,.631,-.002),(.555,.619,.01),(-.587,.103,-.02),(.516,.106,-.021)]:
        for i in range(5):
            orb(x+.053*cos(i*2),y+.045*sin(i*3),z,.047,'green',.62,kit.flat(1+i%2))
    finish(m,TALL,105/148)
