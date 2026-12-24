"""서로 엇갈리며 활처럼 휘어진 마른 가시."""
import numpy as np
import kit
from houses.pine import Tree

TALL = 1.0
kit.RAMPS['thornbush_dry'] = [(30,19,13),(68,41,19),(110,69,30),
                              (162,109,47),(213,163,83),(245,202,124)]


def build(m):
    t = Tree(m,48,TALL)
    for i in range(21):
        s = 1 if i%2 else -1
        x = 30+s*m.rng.uniform(-6,10)
        dx = s*m.rng.uniform(10,25)
        height = m.rng.uniform(33,46) if i<8 else m.rng.uniform(13,32)
        z = (10-i)*.68
        for j in range(5):
            v = j/4
            # 끝으로 갈수록 눕는 줄기에 직각으로 폭을 잰다.
            p = np.array([x+dx*v**1.34,height*(1.95*v-.95*v*v),z+v*(i%3-1)*7])*t.scale
            w = np.array([1-.68*v,-s*v,.23*s])*(1.93-1.83*v)*t.scale
            if j:
                light = 1.48+j*.6+m.rng.uniform(-.54,.54)
                m.quad([q-u,p-w,p+w,q+u],(-s*.25,.5,-1),'thornbush_dry',kit.strand(light))
                if j<4:
                    sign = s if (j+i//2)%2 else -s
                    tip = p+t.scale*np.array([sign*m.rng.uniform(3,7),m.rng.uniform(3,8),sign*3])
                    m.quad([p,tip,tip,p*.68+q*.32],(.25*sign,.8,-1),'thornbush_dry',kit.flat(light+.15))
            q,u = p,w
    t.finish(60)