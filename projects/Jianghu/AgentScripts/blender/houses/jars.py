"""세 술독의 붉은 봉인과 볏짚 매듭."""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.2
THRIFTY = False


def glaze(rng,h,w):
    x = np.arange(w)/w
    tone = 1.1 + 1.07*np.cos(6.28*(x+.08)) + kit.smooth(rng,h,w,5)*.74
    tone[:2,(x>.88)&(x<.96)] = 5
    return tone


def build(m):
    for x,z in [(-.34,.56),(.34,.56),(0,0)]:
        m.lathe(x,z,[(0,.19),(.41,.345),(.59,.31),(.72,.196)],'old',glaze,10)
        for i in range(8):
            def edge(j,r,y):
                a = j*np.pi/4
                return (x+r*np.sin(a),y,z-r*np.cos(a))
            m.quad([edge(i,.302,.651-.078*(i%2)),edge(i,.219,.83),
                    edge(i+1,.219,.83),edge(i+1,.302,.651-.078*((i+1)%2))],
                   (np.sin((i+.5)*np.pi/4),.45,-np.cos((i+.5)*np.pi/4)),
                   'red',kit.folds(1,2.9,.87))
        m.coin((x,.83,z),(0,1,0),.219,'door',kit.folds(2,3.55,.48))
        m.lathe(x,z,[(.739,.28),(.784,.265)],'straw',kit.knurl,8)
        for s in (-1,1):
            m.log((x,.76,z-.28),(x+s*.099,.60,z-.317),.027,'straw',kit.pole,4,False)
    finish(m,TALL,66/58)
