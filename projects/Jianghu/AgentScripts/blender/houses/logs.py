"""부러진 가지와 이끼가 남은 쓰러진 나무."""
import numpy as np
import kit
from houses.rock import finish,grain


TALL = 1.2
THRIFTY = False


def bark(rng,h,w):
    y,x = np.mgrid[:h,:w]
    stripe = (x+np.rint(kit.smooth(rng,h,w,8)*4))%8
    return kit.beam(rng,h,w,2.9,False)-(stripe<2)*1.8+(stripe==2)*1.2


def build(m):
    p = np.array((-1.23,.39,.31))
    q = np.array((1.09,.32,.84))
    # 앞쪽 마구리만 비스듬히 베어 나이테를 드러낸다.
    def ring(c,r,i):
        a = i*np.pi/6
        return c+r*np.array((.72*np.cos(a),np.sin(a),-.694*np.cos(a)))
    for i in range(12):
        a = (i+.5)*np.pi/6
        m.quad([ring(p,.396,i),ring(q,.28,i),ring(q,.28,i+1),ring(p,.396,i+1)],
               (np.cos(a)*.22,np.sin(a),-np.cos(a)),'dark',bark)
    m.coin(p,(-.694,0,-.72),.396,'log',kit.rings,12)
    for a,b,r in [((.1,.54,.76),(.76,1.02,.9),.138),((.56,.858,.85),(.55,1.11,.92),.051),
                  ((.53,.41,.72),(1.49,.89,.91),.177),((.84,.33,.87),(1.6,.115,.84),.241),
                  ((.84,.26,.69),(1.45,.35,.57),.122),((-.27,.43,.47),(-.59,.074,.23),.078)]:
        m.log(a,b,r,'dark',bark,6,False,.12)
    for x,z,y,r in [(-.93,.43,.749,.28),(-.51,.5,.727,.327),(-.22,.46,.675,.19),
                    (-.65,.184,.524,.142),(-.68,.152,.355,.084),(-.25,.235,.096,.273)]:
        m.lathe(x,z,[(y-r*.41,r*.78),(y,r),(y+.46*r,.018)],'rock_moss',grain(3.2),6)
    for x,y,z in [(-.74,.69,.19),(-.68,.49,.11),(-.42,.71,.22),(-.23,.68,.32)]:
        m.tuft(x,y,z,.126,'rock_moss',5)
    finish(m,TALL,153/58)
