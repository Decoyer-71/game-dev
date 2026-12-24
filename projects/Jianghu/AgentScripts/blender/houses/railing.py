"""石欄. 연꽃을 새긴 판과 둥근 기둥머리."""
import kit
from houses.parts_rock import finish

TALL = 1.1


def build(m):
    m.box(-1.29,1.29,0,.122,0,.32,'ash',kit.stone)
    m.box(-1.27,1.27,.122,.188,.025,.292,'white',kit.smoothstone(2.8))
    for x in (-1.14,0,1.14):
        m.box(x-.091,x+.091,.18,.871,.062,.26,'ash',kit.knurl)
        for y in (.182,.806):
            m.box(x-.115,x+.115,y,y+.084,.044,.28,'white',kit.smoothstone(2.5))
        m.lathe(x,.16,[(.876,.068),(.949,.114),(1.026,.08),(1.06,.005)],'white',kit.lacquer,8)
    for x in (-.57,.57):
        m.box(x-.48,x+.48,.195,.563,.092,.218,'ash',kit.carved(kit.lotus(12,36),3.7))
        m.box(x-.486,x+.486,.555,.606,.078,.23,'white',kit.smoothstone(2.6))
        m.box(x-.487,x+.487,.71,.799,.066,.247,'ash',kit.beam)
        for dx in (-.275,.275):
            m.box(x+dx-.038,x+dx+.038,.60,.721,.108,.21,'ash',kit.beam,'bdt')
        for dx in (-.345,.345):
            m.box(x+dx-.078,x+dx+.078,.30,.457,.07,.11,'white',kit.disc)
    finish(m,TALL,124/53)
