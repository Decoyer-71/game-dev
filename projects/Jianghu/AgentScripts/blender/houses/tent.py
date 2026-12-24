"""두 장을 덧기운 길손의 천막."""
import numpy as np
import kit
from houses.parts_rock import finish
from houses.palisade import cord

TALL = 2.6
THRIFTY = False


def canvas(patch):
    def paint(rng,h,w):
        y,x = np.mgrid[:h,:w]
        tone = kit.folds(2,2.68,.37)(rng,h,w)
        tone[:2] = tone[-2:] = tone[:,0] = .1
        if patch:
            u,v = x-w*.48+(y-h*.67)*.17,y-h*.67-(x-w*.48)*.17
            edge = np.minimum(.24*w-abs(u),.097*h-abs(v))
            tone = np.where(edge>0,13.55+kit.smooth(rng,h,w,5),tone)
            tone[(abs(edge)<1.5)&((x+y)%4<2)] = 11
        return tone
    return paint


def build(m):
    for s in (-1,1):
        def panel(i,t):
            # 앞자락을 양쪽으로 걷어 안쪽의 어둠을 드러낸다.
            a = [.196,.51,1.18,1.65,2.37,np.pi][i]
            r = 1.38*(1-t)**1.22+.053
            return (.139*t+s*r*np.sin(a),2.11*t+.04*(i%2)*(1-t),-r*.81*np.cos(a))
        for i in range(5):
            def cloth(u,v):
                a,b = np.array(panel(i,v)),np.array(panel(i+1,v))
                p = a+(b-a)*(u if s>0 else 1-u)
                p[1] -= .052*np.sin(np.pi*u)*(1-v)
                return p
            m.drape(cloth,2,3,[.46,.94,.59,1,.98][i],2.56,
                    'paper|old',canvas(i==1),i>=3)
        for i in (0,2):
            for a,b in [(0,1/3),(1/3,2/3),(2/3,1)]:
                m.log(panel(i,a),panel(i,b),.019,'bronze',cord,4,False)
        m.log((s*1.59,.142,-.58),panel(2,.68),.019,'bronze',cord,4,False)
        m.log((s*.65,.148,-1.27),panel(1,.76),.016,'bronze',cord,4,False)
        for x,z in [(1.59,-.58),(.65,-1.27)]:
            m.log((s*x,0,z),(s*(x+.047),.253,z),.044,'old',kit.pole,4,False)
        m.log((.14-s*.82,0,.066),(.14+s*.13,2.38,.066),.048,'old',kit.pole,5,False)
    m.coin((0,.003,0),(0,1,0),1.12,'night',kit.flat(2),10)
    m.quad([(-1,0,.18),(.094,1.94,.18),(.193,1.94,.18),(1,0,.18)],
           (0,0,-1),'night',kit.folds(3,2,.53))
    m.lathe(.14,.05,[(2.065,.109),(2.176,.109)],'bronze',cord,6)
    finish(m,TALL,159/125)
