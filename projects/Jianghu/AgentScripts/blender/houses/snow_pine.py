"""눈을 이고 비스듬히 뻗은 노송."""
import math

import numpy as np

import kit
from houses.pine import Tree, leaves
from houses.rock import facet, crown
from houses.snow_rock import ICE, powder, drift

TALL = 6.0
THRIFTY = False
kit.RAMPS['snow_pine_leaf'] = [(3,13,23),(4,36,41),(6,62,61),
                               (10,88,79),(27,118,108),(83,157,143)]


def mantle(tree,x,row,z,r,h,count=8,depth=.56):
    m = tree.m
    center = tree.point(x,row,z)
    rings = [[],[],[],[]]
    for i in range(count):
        a = (i+.35)*math.tau/count + math.pi
        ray = np.array([math.cos(a),0,depth*math.sin(a)])*r*tree.scale
        lift = np.array([0,h*tree.scale,0])
        reach = m.rng.uniform(.91,1.1)
        sag = m.rng.uniform(-.19,.08)
        for ring,size,y in zip(rings,(.39,reach,reach*.95,.39),
                               (-.34,sag,.15+sag,.78+m.rng.uniform(-.1,.1))):
            ring.append(center+ray*size+lift*y)
    leaf = 'snow_pine_leaf'
    for i in range(-1,count-1):
        light = -math.cos((i+.85)*math.tau/count+math.pi)
        for k,(low,high) in enumerate(zip(rings,rings[1:])):
            facet(m,[low[i],high[i],high[i+1],low[i+1]],ICE if k==2 else leaf,
                  powder(4.54+.5*light,True) if k==2 else leaves(1.05+k+.6*light,True,k==1))
        a,b = rings[1][i],rings[1][i+1]
        c,d = rings[2][i],rings[2][i+1]
        tip = (a+b)/2
        tip += (tip-center)*m.rng.uniform(.12,.26)-lift*m.rng.uniform(.11,.36)
        facet(m,[tip,a,(c+d)/2,b],leaf,leaves(1.9+.45*light,True,True))
    crown(m,rings[-1],ICE,powder(5))


def build(m):
    tree = Tree(m,134,TALL)
    tree.limb([(52,134,0,15),(55,114,1,10),(49,98,0,9),(70,80,1,7),
               (94,68,0,6),(105,47,1,5),(99,18,0,3)],6)
    for path in [[(54,100,1,5),(34,92,-2,4),(22,87,-2,2)],
                 [(73,80,0,5),(62,61,-1,4),(44,57,0,2)],
                 [(93,69,0,4),(110,75,-2,3),(129,70,-3,2)],
                 [(105,49,1,5),(124,40,2,4),(145,46,1,3),(169,31,0,1)]]:
        tree.limb(path)
    for pad in [(24,93,-2,24,14),(48,60,3,28,14),(68,52,-3,30,17),
                (128,73,-3,18,11),(161,35,4,27,14),(137,32,-5,25,15),(104,20,0,31,19)]:
        mantle(tree,*pad)
    s = tree.scale
    drift(m,55*s,0,76*s,32*s,14*s,white=True)
    tree.finish(189)
