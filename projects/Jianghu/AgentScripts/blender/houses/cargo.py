"""나룻짐 — 빗장을 댄 나무 상자와 쇠테를 두른 통."""
import numpy as np
import kit
from houses.parts_rock import finish
from houses.palisade import cord

TALL = 1.6
THRIFTY = False


def crate(rng,h,w):
    y,x = np.mgrid[:h,:w]
    tone = kit.planks(rng,h,w,6,3.1)
    edge = np.minimum(np.minimum(y,h-y-1),np.minimum(x,w-x-1))
    return np.where(edge<4,np.choose(edge.clip(0,3),[0,5,4,1]),tone)


def staves(rng,h,w):
    y,x = np.mgrid[:h,:w]
    tone = kit.planks(rng,h,w,6,3.4)
    band = abs(y-h//2)
    return np.where(band<=2,10+np.choose(band.clip(0,2),[2,3,0])+(x%8==2)*2,tone)


def build(m):
    for x,y,z in [(-.87,0,.23),(.87,0,.23),(-.47,.565,.887),
                  (-.467,0,.86),(.36,0,.86)]:
        m.box(x-.35,x+.35,y,y+.56,z,z+.59,'log',crate)
        m.block((x,y+.28,z-.02),(.666,.087,.053),lean=38,ramp='log',paint=kit.beam)
    for x,y,z,r in [(-.29,0,.214,.263),(.279,0,.223,.277),(.385,.565,.946,.358)]:
        m.lathe(x,z,[(y,.86*r),(y+.33,r),(y+.66,.86*r)],'log|iron',staves,10)
        m.coin((x,y+.66,z),(0,1,0),.86*r,'wood',crate,10)
        m.lathe(x,z,[(y+.61,.91*r),(y+.696,.91*r),(y+.696,.73*r)],'iron',kit.flat(1.6),10)
        for i in range(-3,3):
            def tie(k,h):
                a = k*np.pi/6
                return (x+r*1.03*np.sin(a),y+h,z-r*1.03*np.cos(a))
            m.quad([tie(i,.302),tie(i,.387),tie(i+1,.387),tie(i+1,.302)],
                   (np.sin((i+.5)*np.pi/6),0,-np.cos((i+.5)*np.pi/6)),'straw',cord)
    m.box(-1.23,-.288,.295,.368,.182,.222,'straw',cord,'bd')
    finish(m,TALL,118/77)
