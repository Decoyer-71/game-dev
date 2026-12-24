"""축이 꺾여 한쪽으로 기운 짐수레."""
import math
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.9
THRIFTY = False


def bale(m,at,turn,lean):
    x,y,z = at
    a = math.radians(lean)
    axis = np.array([math.cos(a)*math.cos(turn),math.sin(a),math.sin(turn)])
    p = np.array(at)
    m.log(p-axis*.395,p+axis*.395,.21,'paper',lambda g,h,w: kit.beam(g,h,w,1.7,False),8)
    for t in (-.225,.09,.141):
        m.log(p+axis*t,p+axis*(t+.045),.224,'bronze',kit.knurl,8,False)


def build(m):
    def timber(x,y,z,w,h,d,color='old',angle=0):
        m.block((x+.31*y,.666+y-.31*x,z),(w,h,d),lean=angle-17,ramp=color,paint=kit.beam)
    for z in (.24,1.03):
        timber(.12,-.186,z,2.48,.112,.102)
        for y in (0,.26,.484):
            timber(-.365,y,z,1.92,.188,.082,'wood' if y==0 else 'old')
        for x in (-1.19,-.31,.41):
            timber(x,.18,z-.071,.129,.872,.088,'old',4)
    timber(-.38,-.098,.635,1.77,.084,.79)
    bale(m,(-.336,1.447,.61),.19,-16)
    bale(m,(.764,.214,-.07),-.37,-7)
    x,y = -.709,.514
    for i in range(12):
        def point(k,r,z):
            a = k*math.pi/6
            return (x+r*math.cos(a),y+r*math.sin(a),z)
        for r,z,t,v,color in [(.385,-.172,.516,-.172,'old'),(.516,-.172,.516,.003,'iron'),
                               (.385,.003,.385,-.172,'wood')]:
            a = (i+.5)*math.pi/6
            s = 1 if r>.5 else -1
            n = (0,0,-1) if z==v else (s*math.cos(a),s*math.sin(a),0)
            m.quad([point(i,r,z),point(i,t,v),point(i+1,t,v),point(i+1,r,z)],n,color,kit.beam)
        if i%2==0:
            m.log((x,y,-.08),point(i,.403,-.08),.041,'wood',kit.pole,5,False)
    m.log((x,y,-.238),(x,y,.38),.117,'old',kit.pole,8)
    m.coin((x,y,-.244),(0,0,-1),.079,'iron',kit.disc)
    timber(.475,.106,.645,.077,.42,.76)
    for i in range(2):
        m.block((-.27+.23*i,.049,.069*i),(.286,.061,.108),turn=i*52,lean=i*7,ramp='old',paint=kit.beam)
    finish(m,TALL,122/86)
