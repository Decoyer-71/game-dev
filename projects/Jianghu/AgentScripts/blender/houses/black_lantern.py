"""신교의 검은 석등"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.9
THRIFTY = False


def box(m, x, y, z, w, h, d, color='wood', brush=kit.beam):
    m.box(x-w/2, x+w/2, y, y+h, z-d/2, z+d/2, color, brush, 'd')


def turn(m, profile, color, brush=kit.pole, x=0, z=0, count=20):
    m.lathe(x, z, profile, color, brush, count)


def build(m):
    stone = 'soot'
    worn = 'soot'
    slab = kit.smoothstone(1.8)
    shaft = .86
    box(m,0,0,0,.79,.155,.69,worn,slab)
    box(m,0,.15,0,.64,.108,.56,worn,slab)
    box(m,0,.255,0,.51,.11,.47,stone,kit.smoothstone(2))
    box(m,0,.36,0,.374,shaft-.36,.37,stone,kit.carved(kit.plum(19),1))
    with m.moved(0,shaft,0):
        box(m,0,0,0,.52,.09,.49,stone,kit.smoothstone(2.6))
        box(m,0,.088,0,.68,.128,.62,worn,slab)
        for x in (-.219,.219):
            for z in (-.2,.2):
                box(m,x,.211,z,.1,.36,.1,stone,kit.smoothstone(2))
        for y in (.209,.51):
            box(m,0,y,0,.54,.062,.5,stone,kit.smoothstone(2.6))
        box(m,0,.256,0,.4,.27,.447,'fire',kit.flat(5))
        for x in (-.077,.077):
            box(m,x,.26,-.244,.029,.27,.034,stone,kit.flat(1))
        box(m,0,.383,-.243,.47,.031,.034,stone,kit.flat(1))
        # 네 귀를 올린 지붕의 두께와 경사를 함께 깎는다.
        for k in range(4):
            a = k*np.pi/2
            def point(u, r, y, lift):
                return (r*(u*np.cos(a)+np.sin(a)), y+lift*u**4, r*(u*np.sin(a)-np.cos(a)))
            for r,y,l,q,v,t in [(.29,.563,0,.443,.598,.114),(.443,.598,.114,.455,.66,.12),
                                (.455,.66,.12,.32,.684,.046),(.32,.684,.046,.115,.845,0)]:
                for j in range(-4,4):
                    u, f = j/4, (j+1)/4
                    m.quad([point(u,r,y,l),point(u,q,v,t),point(f,q,v,t),point(f,r,y,l)],
                           (np.sin(a), (r-q)/(v-y), -np.cos(a)), worn, slab)
        turn(m, [(.81,.163),(.86,.145),(.88,.096),(.925,.128),(.958,.068)],stone)
        m.ball(0,1.025,0,.109,stone,kit.flat(2),12)
    finish(m, TALL, 52/101)
