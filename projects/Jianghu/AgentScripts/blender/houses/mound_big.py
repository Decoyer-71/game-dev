"""봉분 앞에 낮은 석상을 차린 무덤."""
import kit
from houses.mound_small import hill
from houses.rock import finish

TALL = 2.6
THRIFTY = False


def build(m):
    hill(m,1.6,1.94,16)
    for x in (-.51,.51):
        m.box(x-.18,x+.18,0,.28,-1.91,-1.55,'brick',kit.carved(kit.plum()),'dt')
        m.box(x-.21,x+.21,.014,.078,-1.95,-1.52,'tomb',kit.smoothstone(2.3),'d')
    m.box(-.78,.78,.27,.38,-1.98,-1.45,'brick',kit.smoothstone(2.2),'td')
    m.box(-.82,.82,.38,.53,-2.01,-1.42,'brick',kit.smoothstone(3.6),'d')
    finish(m,TALL,161/134)
