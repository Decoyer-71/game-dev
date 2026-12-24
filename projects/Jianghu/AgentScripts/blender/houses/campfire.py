"""장작불 위에 가로대를 걸치고 매단 쇠솥."""
import numpy as np
import kit
from houses.palisade import cord
from houses.parts_rock import finish

TALL = 1.5
THRIFTY = False


def embers(m,y,r):
    for i in range(8):
        a = i*np.pi*.75
        p = (np.sin(a)*r*.64,y,-np.cos(a)*r*.56)
        q = (p[0]+r*m.rng.uniform(-.25,.28),y+r*m.rng.uniform(.67,1.36),p[2])
        m.log(p,q,.36*r,'fire',kit.flat(2 if i%3 else 3),4,False,.04)
    m.log((0,y,-r*.69),(-r*.13,y+.81*r,-r*.78),.36*r,'fire',kit.flat(5),4,False,.05)


def stew(rng,h,w):
    y,x = np.mgrid[:h,:w]
    bits = kit.smooth(rng,h,w,2)
    return np.where(bits>.69,14,np.where(bits<.24,22,2.1+bits*1.53))


def build(m):
    for s in (-1,1):
        m.log((s*.535,0,0),(s*.46,1.43,0),.065,'wood',kit.pole,6,False)
        m.coin((s*.46,1.43,0),(0,1,0),.066,'log',kit.rings,6)
        m.lathe(s*.466,0,[(1.235,.091),(1.35,.091)],'straw',cord,6)
        m.log((0,1.246,0),(s*.299,.791,0),.019,'iron',kit.flat(2.7),4,False)
        for z in (-.1,.13):
            m.log((s*.28,.063,z-.109),(-s*.23,.174,z+.17),.074,'log',kit.pole,5,False)
            m.coin((s*.28,.063,z-.109),(s*.39,.08,-1),.072,'wood',kit.rings,6)
    m.log((-.603,1.303,-.06),(.603,1.303,-.06),.054,'log',kit.pole,6,False)
    m.lathe(0,-.052,[(1.22,.069),(1.374,.069)],'bronze',cord,5)
    with m.burning():
        embers(m,.102,.309)
    m.lathe(0,0,[(.445,.132),(.54,.297),(.744,.342),(.793,.366),(.793,.299)],
            'iron',lambda r,h,w: kit.lacquer(r,h,w)-1.6,8)
    m.coin((0,.769,0),(0,1,0),.316,'fire|paper|green',stew)
    m.coin((0,1.374,-.052),(0,1,0),.069,'bronze',kit.knurl,6)
    finish(m,TALL,59/72)
