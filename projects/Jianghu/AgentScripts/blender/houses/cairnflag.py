"""고갯마루 세 돌에 맨 기원 띠."""
import kit
from houses.rock import chip, finish

TALL = 2
THRIFTY = False


def build(m):
    for x, y, w, h, lean in [(0,0,1.53,.68,-.05), (-.04,.58,1.22,.60,.09),
                             (0,1.09,.9,.49,-.07)]:
        chip(m, x, .5, y, h, w, .66*w, 'stone', 0, lean, .18, True)
    m.lathe(.02,.5,[(1.09,.39),(1.12,.47),(1.24,.45),(1.27,.37)],'red',kit.lacquer,10)
    chip(m,.44,.32,1.04,.26,.3,.27,'red',0,.04,.1)
    for path in [[(.43,1.23,.32),(.78,1.17,.23),(1.06,1.12,.34),(1.22,1.14,.26)],
                 [(.44,1.16,.31),(.67,.95,.38),(.96,.78,.24),(1.14,.60,.32)]]:
        for i, (a,b) in enumerate(zip(path,path[1:])):
            x,y,z = a
            u,v,t = b
            m.quad([(x,y-.19,z),a,b,(u-.05*(i==2),v-.19,t)],(0,0,-1),'red',kit.beam)
            m.quad([a,(x,y,z+.05),(u,v,t+.05),b],(0,1,0),'red',kit.flat(4))
    finish(m,TALL,62/67)
