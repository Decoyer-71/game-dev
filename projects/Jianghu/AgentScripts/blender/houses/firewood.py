"""쪼갠 장작 아홉 토막과 날이 박힌 도끼."""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.2
THRIFTY = False


def endgrain(rng,h,w):
    y,x = np.mgrid[:h,:w]
    a = np.arctan2(y-h*.51,x-w*.56)
    return kit.rings(rng,h,w)+.85-((abs(a-.75)<.18)&(x>w*.62))*3


def build(m):
    for row in range(3):
        for i in range(4-row):
            p = np.array([.243*(i+row*.5),.118+row*.211,m.rng.uniform(0,.065)])
            q = p+(.29,0,.41)
            r = m.rng.uniform(.118,.123)
            # 비스듬히 쌓아도 자른 면은 정면을 향한다.
            for k in range(8):
                def at(c,j):
                    a = j*np.pi/4
                    return c+r*np.array([np.cos(a),np.sin(a),0])
                m.quad([at(p,k),at(q,k),at(q,k+1),at(p,k+1)],
                       (np.cos((k+.5)*np.pi/4),np.sin((k+.5)*np.pi/4),-.68*np.cos((k+.5)*np.pi/4)),
                       'old',kit.beam)
            m.coin(p,(0,0,-1),r,'straw',endgrain)
    m.log((.488,.84,.18),(1.14,1.28,.18),.046,'wood',kit.pole,6)
    m.log((.875,1.1,.18),(.906,1.121,.18),.05,'iron',kit.pole,6,False)
    m.block((.602,.912,.18),(.21,.113,.124),lean=32,ramp='iron',paint=kit.beam)
    m.quad([(.569,.656,.119),(.545,.849,.119),(.67,.929,.119),(.823,.775,.119)],
           (0,0,-1),'iron',kit.smoothstone(3.2))
    m.log((.57,.655,.119),(.823,.775,.119),.015,'iron',kit.flat(5),4,False)
    finish(m,TALL,1)
