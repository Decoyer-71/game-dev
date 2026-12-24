"""뱃전 아래로 청록 띠를 두른 나룻배."""
import kit
from houses.parts_rock import finish

TALL = 1.6


def deck(rng, h, w):
    return kit.planks(rng, h, w, 10, 3.95, False)


def hull(m, half, depth, height):
    # 뱃머리는 좁고 높게, 고물은 널찍하게 남긴다.
    sections = [(-1,.055,.24), (-.84,.59,.11), (-.57,.92,.03),
                (-.32,1,0), (.55,1,0), (.86,.91,.04), (1,.66,.09)]
    def point(section, inset, down, shrink=1):
        x, width, rise = section
        return (half*x*shrink, height+rise-down, width*depth*inset)

    for a, b in zip(sections, sections[1:]):
        m.quad([point(a,-.94,.14), point(a,.94,.14), point(b,.94,.14), point(b,-.94,.14)],
               (0,1,0), 'wood', deck)
        for s in (-1,1):
            def strip(low, high, n, color, paint):
                m.quad([point(a,*low), point(a,*high), point(b,*high), point(b,*low)], n, color, paint)
            strip((s*.89,.14), (s*.89,0), (0,0,-s), 'dark', kit.beam)
            strip((s,0), (s*.89,0), (0,1,0), 'log', kit.beam)
            strip((s,.105), (s,0), (0,0,s), 'teal', kit.beam)
            strip((s*.78,height,.91), (s,.105), (0,-.32,s), 'dark',
                  lambda r,h,w: kit.planks(r,h,w,5,3.5,False))
    for s, end in [(-1,sections[0]), (1,sections[-1])]:
        m.quad([point(end,-.78,height,.91), point(end,-1,0),
                point(end,1,0), point(end,.78,height,.91)], (s,-.3,0),'wood',kit.beam)
        x, d = s*(half-.07), depth*end[1]
        m.box(x-.075,x+.075,height+end[2]-.155,height+end[2]+.012,-d,d,'log',kit.beam,'d')


def build(m):
    hull(m, 2.77, 1.07, .46)
    for x in (-1.28,-.14,.93):
        m.box(x-.16,x+.16,.32,.445,-.955,.955,'log',lambda r,h,w: kit.beam(r,h,w,3.6),'d')
    for x, d, y in [(-2.08,.60,.4), (2.37,.85,.36)]:
        m.box(x-.065,x+.065,y,y+.13,-d,d,'wood',kit.beam,'d')
    finish(m,TALL,266/77)
