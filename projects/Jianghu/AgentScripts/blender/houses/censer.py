"""재를 채운 세 발 향로와 귀 두 짝."""
import math

import kit
from houses.parts_rock import finish

TALL = 1.2
THRIFTY = False


def build(m):
    def metal(rng, h, w):
        tone = kit.lacquer(rng,h,w)*.68 + .15
        tone[-1] = .4
        tone[0] += .8
        return tone

    def urn(rows, paint, ramp='tomb'):
        m.lathe(0,.48,rows,ramp,paint,12)

    urn([(.26,.23),(.32,.48),(.42,.51)],metal)
    urn([(.42,.51),(.60,.50)],kit.knurl)
    urn([(.60,.5),(.68,.39),(.74,.43),(.8,.43)],metal)
    urn([(.8,.43),(.8,.35)],kit.smoothstone(3))
    for i in range(12):
        def at(j, y):
            a = j*math.pi/6
            return (.35*math.sin(a), y, .48-.35*math.cos(a))
        a = (i+.5)*math.pi/6
        m.quad([at(i,.72),at(i,.8),at(i+1,.8),at(i+1,.72)],
               (-math.sin(a),0,math.cos(a)), 'tomb',kit.flat(1.6))
    m.coin((0,.725,.48),(0,1,0),.36,'stone',kit.smoothstone(3.6,False),12)
    for x,z in [(-.34,.23),(.34,.23),(0,.87)]:
        m.lathe(x,z,[(0,.075),(.10,.085),(.17,.13),(.23,.13),(.35,.082)],'tomb',metal,7)
    for s in (-1,1):
        path = [(s*x,y,.48) for x,y in [(.35,.61),(.49,.66),(.51,.974),(.61,.98)]]
        for a,b in zip(path,path[1:]):
            m.log(a,b,.053,'tomb',metal,6,False)
        m.box(s*.54-.077,s*.54+.077,.925,1.06,.402,.558,'tomb',kit.disc)
    for x in (-.135,0,.135):
        m.log((x,.72,.46),(x,1.14-abs(x)*.3,.46),.023,'door',metal,5,False)
    finish(m,TALL,68/66)
