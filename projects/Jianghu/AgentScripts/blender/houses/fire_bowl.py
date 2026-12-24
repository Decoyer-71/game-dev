"""신교의 금상감 화대와 타오르는 불"""
import numpy as np
import kit
from houses.parts_rock import finish
from houses.torch_post import flame

TALL = 1.7
THRIFTY = False


def box(m, x, y, z, w, h, d, color='wood', brush=kit.beam):
    m.box(x-w/2, x+w/2, y, y+h, z-d/2, z+d/2, color, brush, 'd')


def turn(m, profile, color, brush=kit.pole, x=0, z=0, count=20):
    m.lathe(x, z, profile, color, brush, count)


def curl(base, shine, repeats):
    def paint(rng, h, w):
        y, x = np.mgrid[:h, :w]
        u = ((x+.5)*repeats/w % 1*8).astype(int)
        v = ((y+.5)*5/h).astype(int)
        mask = np.array([[int(c) for c in row] for row in
                         ('11111110','10000010','10111010','10001010','11111010')])
        on = mask[v, u] > 0
        grain = kit.smooth(rng, h, w, 4)-.5
        return np.where(on, shine+grain+(v==0), base+grain-(v==4))
    return paint


def build(m):
    for y, w, h, color in [(0,.82,.09,'onyx'),(.09,.76,.035,'gold'),(.126,.65,.075,'soot')]:
        box(m, 0, y, 0, w, h, w*.74, color, kit.smoothstone(2.7))
    turn(m, [(.19,.31),(.24,.25)], 'gold')
    turn(m, [(.24,.23),(.32,.15),(.41,.19)], 'soot')
    turn(m, [(.39,.21),(.43,.28)], 'gold')
    turn(m, [(.42,.25),(.49,.41),(.57,.49)], 'onyx')
    turn(m, [(.57,.49),(.74,.54)], 'soot|gold', curl(.6,12.7,10))
    turn(m, [(.735,.54),(.78,.57),(.795,.57),(.815,.51)], 'gold', kit.flat(3))
    turn(m, [(.813,.515),(.817,.47),(.74,.42)], 'soot', kit.flat(1))
    m.coin((0,.755,0), (0,1,0), .45, 'fire', kit.flat(2), 20)
    for k in range(42):
        a, r = k*2.4, .39*np.sqrt(k/42)
        x, z = r*np.sin(a), r*np.cos(a)
        m.block((x,.79-.07*r,z), (.115,.066,.12), turn=k*71, tilt=k%5*6,
                ramp='fire', paint=kit.flat(k%4))
        m.block((x,.81-.07*r,z), (.082,.059,.093), turn=k*71, tilt=k%5*6,
                ramp='soot', paint=kit.flat(k%2))
    with m.burning():
        flame(m, 0, .78, 0, .86)
    finish(m, TALL, 70/105)
