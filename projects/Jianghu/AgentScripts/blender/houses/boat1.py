"""收帆 — 돛을 걷고 등 두 개를 밝힌 객선."""
import kit
from houses.boat3 import hull
from houses.boat2 import weave
from houses.parts_rock import finish

TALL = 3.4


def build(m):
    hull(m,3.68,1.39,.39)
    for s in (-1,1):
        for x in (-2.33,-1.52,-.77,.25,.89,1.56,2.31,3.1) if s < 0 else (-2.33,-1.52,-.77,.25,.89):
            z = s*(1.34 if -2<x<3 else 1.16)
            m.box(x-.061,x+.061,.16,.73,z-.068,z+.068,'wood',kit.beam,'bd')
        m.box(-2.34,1.57,.525,.598,s*1.285-.038,s*1.285+.038,'wood',kit.beam,'bdlr')
        if s > 0:
            m.box(1.26,3.11,.36,1.51,.87,.95,'dark',kit.grille(6),'bdlrt')
            continue
        m.box(1.26,3.11,.36,1.51,s*.91-.04,s*.91+.04,'dark',
              kit.grille(6,'cross',.35,rim=3),'bdlrt')
        for x in (1.23,2.19,3.12):
            m.box(x-.069,x+.069,.25,1.58,s*.92-.065,s*.92+.065,'wood')
        for y in (.63,1.45):
            m.box(1.15,3.18,y,y+.09,s*.93-.065,s*.93+.065,'log')
        for x in (1.72,2.65):
            m.box(x-.32,x+.32,.41,.51,s*1.09-.12,s*1.09+.12,'log')
    # 등을 매단 차양의 둥근 지붕
    path = [(-1.22,1.53),(-.96,1.81),(-.54,1.99),(0,2.05),(.54,1.99),(.96,1.81),(1.22,1.53)]
    for (z,y),(v,t) in zip(path,path[1:]):
        normal = (0,v-z,y-t)
        for a,b in [(1.08,2.16),(2.16,3.26)]:
            m.quad([(a,y,z),(a,t,v),(b,t,v),(b,y,z)],normal,'log',weave)
        for x in (1.08,3.26):
            m.quad([(x-.062,y+.03,z),(x-.062,t+.03,v),(x+.062,t+.03,v),(x+.062,y+.03,z)],
                   normal,'wood',kit.beam)
        for x,s in [(1.018,-1),(3.322,1)]:
            m.quad([(x,1.49,z),(x,y+.03,z),(x,t+.03,v),(x,1.49,v)],(s,0,0),'wood',kit.beam)
    m.box(.99,3.35,1.41,1.55,-1.255,-1.16,'teal')
    for x in (1.15,3.17):
        m.lathe(x,-1.16,[(1.02,.065),(1.09,.126),(1.29,.126),(1.36,.07)],'paper',kit.lantern,6)
        for y in (.975,1.35):
            m.box(x-.081,x+.081,y,y+.068,-1.24,-1.08,'bronze')
    m.log((-.42,.25,0),(-.42,3.16,0),.109,'wood',kit.pole,8,False,.82)
    m.coin((-.42,3.16,0),(0,1,0),.09,'log',kit.rings,6)
    m.log((-1.95,2.07,0),(.97,2.07,0),.048,'dark',kit.pole,5,False)
    for x in (-1.83,-.9,.04,.86):
        m.log((x,2.08,0),(-.42,2.99,0),.018,'bronze',kit.pole,4,False)
        m.box(x-.035,x+.035,1.78,2.14,-.139,.139,'straw',kit.pole,'bdlr')
    for a,b in [(-1.81,-.93),(-.87,-.51),(-.33,.01),(.07,.84)]:
        m.log((a,1.92,0),(b,1.92,0),.129,'log',kit.folds(3,4,.65),5,False)
    for y in (.33,2.87):
        m.lathe(-.42,0,[(y,.128),(y+.085,.128)],'gold',kit.knurl,6)
    finish(m,TALL,353/163)
