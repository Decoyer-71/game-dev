"""금빛 불꽃을 수놓은 교기."""
import numpy as np

import kit
from houses.stele import Carver

TALL = 4.0
kit.RAMPS['cultbanner_silk'] = [(29,6,18),(79,0,19),(124,3,23),
                                (157,5,29),(187,17,32),(219,48,38)]


def build(m):
    c = Carver(m, 'cultbanner', TALL, 'cultbanner_silk|gold|onyx|fire')
    m.log((0,0,.22),(0,4.01,.22),.061,'onyx',kit.lacquer,8,False)
    m.log((-.61,3.71,.20),(.61,3.71,.20),.052,'onyx',kit.lacquer,6,False)
    m.lathe(0,.22,[(0,.24),(.09,.24),(.13,.14),(.32,.1)],'onyx',kit.beam,8)
    m.lathe(0,.22,[(.31,.115),(.38,.11)],'gold',kit.knurl,8)
    m.lathe(0,.22,[(3.86,.04),(4,.12),(4.07,.08),(4.36,.004)],'gold',kit.lacquer,8)
    for s in (-1,1):
        m.log((s*.54,3.71,.2),(s*.72,3.71,.2),.096,'gold',kit.lacquer,7,False,.05)
    # 아랫단의 두 갈래 홈과 중앙 꼬리
    def edge(i,top):
        x = 10+i*37/12
        y = 32 if top else (121,116,109,105,111,119,128,119,111,105,109,116,121)[i]
        return x,y,3+1.2*np.cos(i*1.65)
    with m.moved(x=-28.5*c.unit):
        for i in range(12):
            c.face([edge(i,False),edge(i,True),edge(i+1,True),edge(i+1,False)],(0,0,-1))
    for x in (-.4,-.2,0,.2,.4):
        m.box(x-.031,x+.031,3.52,3.78,.11,.25,'red',kit.beam)
    c.done()
