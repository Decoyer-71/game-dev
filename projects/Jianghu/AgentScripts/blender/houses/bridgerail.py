"""장부를 끼우고 철정을 박은 다리 난간."""
import kit
from houses.parts_rock import finish

TALL = 1.1


def build(m):
    for x in (-1.27,0,1.27):
        m.box(x-.108,x+.108,0,1.01,.046,.267,'wood',kit.beam)
        for y in (.025,.836):
            m.box(x-.14,x+.14,y,y+.15,.012,.30,'old',kit.beam)
        m.box(x-.127,x+.127,.962,1.067,.019,.29,'wood',kit.beam)
        m.prism(x,.155,4,.177,.123,1.065,1.118,'wood',kit.beam)
        m.box(x-.087,x+.087,1.09,1.118,.068,.242,'wood',kit.rings,'bdflr')
        for y in (.27,.748):
            m.box(x-.032,x+.032,y-.03,y+.03,.03,.055,'bronze',kit.disc)
    for s in (-1,1):
        a,b = sorted((s*.10,s*1.18))
        for y in (.217,.69):
            m.box(a,b,y,y+.13,.083,.242,'wood',kit.beam)
        for k in (.49,.74,1):
            x = k*s
            m.box(x-.052,x+.052,.34,.70,.108,.216,'old',kit.beam,'bdt')
    finish(m,TALL,137/53)
