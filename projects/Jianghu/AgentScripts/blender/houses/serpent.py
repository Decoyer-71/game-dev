"""구름을 밟고 여의주를 찾는 흑룡 석상."""
import math
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 2.8
THRIFTY = False
STONE = 'onyx'


def scales(base):
    def paint(rng,h,w):
        y,x = np.indices((h,w))
        v = (x+2*(y//4%2))%5
        edge = y%4 + abs(v-2)*.6
        return base + kit.smooth(rng,h,w,3)-.5 - (edge>=4)*1.7 + (edge<1)*.8
    return paint


def cloud(rng,h,w):
    y,x = np.indices((h,w))
    u,v = (x+.5)/w-.5,(y+.5)/h-.5
    spiral = (np.hypot(u,v)*4-np.arctan2(v,u)/math.tau)%1
    return np.where(spiral<.19,.4,3.8-spiral)


def build(m):
    def at(x,y,z=0):
        return np.array([x-55,kit.up(173-y,z),z])*TALL/173

    def horn(path,sides=3):
        for a,b in zip(path,path[1:]):
            m.log(at(*a[:3]),at(*b[:3]),a[3]*.016,STONE,kit.pole,sides,False,b[3]/a[3])

    for y,h,w in [(0,.08,.88),(.08,.19,.81),(.27,.075,.88)]:
        m.box(-w,w,y,y+h,-.28,.36,STONE,kit.smoothstone(3.2),'d')
    for x,y,r in [(22,126,15),(76,139,13),(92,141,10),(55,143,14),(46,161,12),(65,161,12)]:
        p = at(x,y,-21 if y>130 else 0)
        m.log(p,p+[0,0,.36],r*.016,STONE,kit.beam,6,False)
        m.coin(p-[0,0,.003],(0,0,-1),r*.016,STONE,cloud,6)
    # 그림의 열과 행을 따라 가며 목을 앞으로 내민다.
    path = [(39,158,0,10),(34,140,0,11),(42,129,1,12),
            (80,121,6,13),(91,113,7,13),(91,103,6,13),(82,96,4,12),
            (64,96,0,12),(42,99,-3,12),(28,94,-6,11),(24,85,-5,10),
            (31,77,-3,10),(51,72,1,10),(69,68,4,11),(80,61,5,11),
            (84,47,4,10),(78,35,0,10),(67,30,-5,10),(57,31,-9,9)]
    centers = [at(*p[:3]) for p in path]
    for j,(c,(_,_,_,r)) in enumerate(zip(centers,path)):
        d = centers[min(j+1,len(path)-1)]-centers[max(0,j-1)]
        v = np.array([-d[1],d[0],0])
        v /= np.linalg.norm(v)
        ring = []
        for i in range(7):
            a = i*math.tau/7
            ring.append(c+r*.018*(v*math.sin(a)-np.array([0,0,math.cos(a)])))
        if j:
            for i in range(-1,6):
                n = (ring[i]+ring[i+1])/2-c
                light = np.dot(n/np.linalg.norm(n),[-.9,1.65,-.6])
                m.quad([prev[i],ring[i],ring[i+1],prev[i+1]],n,STONE,scales(2.35+light))
        prev = ring

    for j,s in [(4,-1),(5,-1),(10,1),(11,1),(16,-1)]:
        x,y,z,r = path[j]
        a,b = path[j-1],path[j+1]
        dx,dy = b[0]-a[0],b[1]-a[1]
        f = -s*r/math.hypot(dx,dy)
        horn([(x-dy*f*.68,y+dx*f*.68,z,4),(x-dy*f*1.68-dx*.34,y+dx*f*1.68-dy*.34,z,.2)])
    # 이마, 콧등과 벌어진 아래턱
    horn([(68,30,-8,10),(54,30,-12,12),(40,37,-15,6),(28,40,-16,5),(24,36,-16,1)],6)
    horn([(56,34,-11,6),(42,47,-14,3),(30,51,-14,2)],4)
    horn([(44,30,-17,3),(55,24,-22,4),(68,24,-17,.2)])
    for z in [-14,-2]:
        horn([(48,25,z,4),(57,15,z,3),(70,9,z,2),(76,2,z,.2)])
        horn([(56,16,z,2),(55,6,z,.2)])
        horn([(59,30,z,6),(77,25,z,4),(89,19,z,2),(95,10,z,.1)])
    m.coin(at(49,32,-25),(0,0,-1),.044,STONE,kit.disc,6)
    m.coin(at(30,38,-22),(0,0,-1),.033,STONE,kit.flat(0),4)
    # 콧수염은 아래턱과 떨어뜨려 휘어지게 한다.
    for curve in [[(29,41),(16,34),(9,39),(18,48),(7,54),(13,60),(20,55)],
                  [(36,43),(25,49),(26,56),(35,61),(40,56),(36,54)]]:
        for i,((x,y),(u,v)) in enumerate(zip(curve,curve[1:])):
            d = 1.9-.2*i
            m.quad([at(x,y+d,-23),at(x,y-d,-23),at(u,v-d+.2,-23),at(u,v+d-.2,-23)],
                   (0,0,-1),STONE,kit.flat(2.3))
    finish(m,TALL,110/173)
