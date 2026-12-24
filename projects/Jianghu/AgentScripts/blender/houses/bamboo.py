"""바람에 휜 대숲. 마디 위에 한 줄씩 볕이 걸린다."""
import math
import numpy as np
import kit
from houses.parts_pine import Tree

TALL = 4.6
kit.RAMPS['bamboo_cane'] = [(5,35,20),(13,64,31),(50,102,33),
                            (117,154,35),(184,202,49),(236,235,100)]


def cane(base):
    def paint(rng,h,w):
        tone = base+kit.smooth(rng,h,w,5)*.7+rng.random((1,w))*.8
        tone[-3:] -= 1
        tone[:3] = [[1],[5],[3]]
        return tone
    return paint


def spray(t,x,y,z,reach,side):
    for i in range(5):
        a = (i-2)*.64+.23*side
        length = reach*t.m.rng.uniform(.78,1.16)
        dx = math.sin(a)*length
        dy = length*(.72*math.cos(a)+.19)
        dz = t.m.rng.uniform(-13,12)
        root = t.point(x,y,z)
        tip = t.point(x+dx,y+dy,z+dz)
        mid = t.point(x+.46*dx,y+.32*dy-.23*length,z+.43*dz)
        width = t.point(4.4*math.cos(a),-4.4*math.sin(a),0)-t.point(0,0,0)
        ridge = mid + (0,.035,-.025)
        for s in (-1,1):
            t.m.quad([root,mid+s*width,tip,ridge],(s*.5,.85,-1),
                     'bamboo_cane',kit.strand(3.05-s*.9-side*.48))


def build(m):
    t = Tree(m,221,TALL)
    for x,bend,depth,top,r in [(58,-16,1,50,6),(117,12,1,33,7),(94,16,3,8,6),
                               (79,-10,-4,16,7),(89,13,-8,53,5)]:
        def point(i,k):
            v = i/5
            a = math.tau*(k+.5)/4
            return t.point(x+bend*v*v+r*math.sin(a),221-(221-top)*v,depth-r*math.cos(a))
        for i in range(5):
            if i == 4:
                m.quad([point(5,j) for j in range(4)],(0,1,0),'bamboo_cane',kit.flat(2))
            for k in (-1,0,1):
                a = math.pi*k/2
                face = [point(i,k-1),point(i+1,k-1),point(i+1,k),point(i,k)]
                if i == 0:
                    face[0][1] = face[3][1] = 0
                m.quad(face,(math.sin(a),0,-math.cos(a)),'bamboo_cane',
                       cane(2.05-1.5*math.sin(a)-.06*depth))
    for fan in [(42,52,5,35,-1),(47,72,-4,38,-1),(51,115,4,34,-1),
                (56,157,4,25,-1),(69,15,-7,38,-1),(73,78,-15,30,-1),
                (110,8,3,25,1),(129,33,9,35,1),(127,64,5,41,1),
                (122,107,7,38,1),(118,163,9,27,1),(102,53,-15,32,1),
                (97,94,-21,33,1),(63,10,-4,24,-1),(47,104,-6,33,-1),(111,124,-10,27,1),(88,42,-12,33,-1)]:
        spray(t,*fan)
    t.finish(173)