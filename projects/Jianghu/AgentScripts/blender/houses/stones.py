"""이끼 앉은 돌 세 개."""
import kit
from houses.rock import facet, crown, finish, grain

TALL = .9
THRIFTY = False
kit.RAMPS['stones_olive'] = [(25,30,27),(57,69,30),(98,113,33),
                             (147,157,42),(185,191,64),(216,215,113)]


def block(m, x, z, width, depth, height, ramp, moss=0, lean=0, bottom=0, light=0):
    # 넓은 윗면 아래로 한 번 꺾어 깎는다.
    rings = []
    for y, size in [(0,.96),(.48,1),(1,.72)]:
        ring = []
        for u,v in [(-1,-.19),(-.53,-.96),(.45,-.88),(1,-.24),(.65,.86),(-.57,.94)]:
            f = size*m.rng.uniform(.84,1.1)
            ring.append((x+width*u*f/2+lean*y, bottom+height*y*m.rng.uniform(.88,1.08),
                         z+depth*v*f/2))
        rings.append(ring)
    for k,(low,high) in enumerate(zip(rings,rings[1:])):
        for i in range(-1,5):
            base = [3.6,2.9,1.65,1.4,2,2.8][i] + light - (1-k)*1.25
            facet(m,[low[i],high[i],high[i+1],low[i+1]],ramp,
                  grain(base,moss*.36*k,k and i==1,not k))
    crown(m,rings[-1],ramp,grain(4.1+light,moss,True))


def build(m):
    for spec in [(0,.57,.85,.67,.59),(-.36,.24,.73,.58,.32),(.34,.22,.72,.53,.38)]:
        block(m,*spec,'rock_shale|stones_olive',.5,lean=-.065)
    finish(m,TALL,56/38)
