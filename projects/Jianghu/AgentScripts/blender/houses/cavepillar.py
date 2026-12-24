"""석실의 깨진 주춧돌과 이끼가 번진 팔각주."""
import math
import numpy as np
import kit
from houses.rock import grain, facet, crown, finish, chip

TALL = 4
THRIFTY = False
RAMP = 'tomb|rock_moss'


def weather(base, upper):
    def paint(rng,h,w):
        y,x = np.indices((h,w))
        tone = grain(base,0,True,False,True)(rng,h,w)
        patch = kit.smooth(rng,h,w,5) + .35*kit.smooth(rng,h,w,2)
        edge = y/h if upper else 1-y/h
        moss = patch > .24 + edge*1.6 + .17*np.cos(x*.67)
        tone = np.where(moss,12+patch*1.6-edge*4,tone)
        tone[-1] = 0
        return tone
    return paint


def build(m):
    for y,r,s,h in [(0,1.04,1.04,.22),(.22,1,.83,.15),(.37,.86,.86,.1),
                    (3.46,.83,.83,.11),(3.57,.81,.98,.17),(3.74,1,1,.21)]:
        m.prism(0,1,8,r,s,y,y+h,RAMP,grain(3.2,.41,True,True),y in (0,.37,3.46,3.74),True)
    # 두 돌 사이를 가로지르는 불규칙한 파단면
    split = [1.52,2.14,2.33,2.09,1.99,1.71,1.81,1.68]
    for j,(y,r) in enumerate([(.455,.78),(None,.73),(None,.67),(None,.735),(3.47,.76)]):
        ring = []
        for i in range(8):
            a = math.pi*(i-.5)/4
            d = r*m.rng.uniform(.97,1.03)
            ring.append((d*math.sin(a),y or split[i]+(j-2)*.05,1-d*math.cos(a)))
        if j:
            for i in range(-1,7):
                brush = weather(2.85-1.1*math.sin(i*math.pi/4),j==4) if j in (1,4) else kit.flat(1 if j==2 else 0)
                facet(m,[prev[i],ring[i],ring[i+1],prev[i+1]],RAMP,brush)
        prev = ring
    for x,z,w in [(-.79,.36,.69),(.76,.38,.62)]:
        chip(m,x,z,0,w*.8,w,w*.76,RAMP,.65)
    finish(m,TALL,.56)
