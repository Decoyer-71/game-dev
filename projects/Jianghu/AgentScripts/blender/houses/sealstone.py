"""네 귀에 뇌문을 새기고 연꽃 대좌 위를 파낸 석등."""
import math
import numpy as np
import kit
from houses.parts_rock import finish, crown

TALL = 1.5
THRIFTY = False


def seal(rng,h,w):
    y,x = np.indices((h,w))
    u,v = abs((x+.5)*32/w-16),abs((y+.5)*32/h-16)
    tone = kit.smoothstone(3.1)(rng,h,w)
    d = u+v
    line = ((d<11)&(d>8)) | (d<4) | ((np.maximum(u,v)>12)&(np.maximum(u,v)<14))
    line |= ((u>6)&(u<10)&(v>6)&(v<10))
    tone[np.roll(line,-1,0)] = 5
    tone[line] = 0
    tone[d<2] = 14
    return tone


def build(m):
    for y,h,r in [(0,.14,.56),(.14,.09,.49),(.23,.07,.41),(.30,.62,.35),
                  (.92,.07,.4),(.99,.09,.48)]:
        m.box(-r,r,y,y+h,.6-r,.6+r,'tomb|bronze' if y==.30 else 'tomb',
              seal if y==.30 else kit.smoothstone(3.4),'d')
    # 접시 테두리에서 안쪽으로 돌아 내려가 검게 그을린 바닥까지 잇는다.
    rings = [(1.08,.28),(1.17,.32),(1.34,.59),(1.43,.6),(1.43,.48),(1.29,.33)]
    for j,(y,r) in enumerate(rings):
        ring = [(r*math.sin(i*math.pi/6),y,.6-r*math.cos(i*math.pi/6)) for i in range(12)]
        if j:
            for i in range(-1,11):
                a = (i+.5)*math.pi/6
                dy,dr = y-rings[j-1][0],rings[j-1][1]-r
                m.quad([prev[i],ring[i],ring[i+1],prev[i+1]],
                       (dy*math.sin(a),dr,-dy*math.cos(a)),'tomb' if j<5 else 'onyx',
                       kit.smoothstone([0,2,2.8+i%2,3,4.3,2][j], j != 5))
        prev = ring
    crown(m,ring,'onyx',kit.flat(.7))
    finish(m,TALL,.88)
