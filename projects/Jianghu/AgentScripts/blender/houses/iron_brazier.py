"""장작을 세워 넣은 쇠화로"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.1
THRIFTY = False


def turn(m, profile, color, brush=kit.pole, x=0, z=0, count=20):
    m.lathe(x, z, profile, color, brush, count)


def rod(m, a, b, r, color='wood', brush=kit.pole, tip=1):
    m.log(a, b, r, color, brush, 10, True, tip)


def build(m):
    for j in range(10):
        a = j*np.pi/5
        def at(y,r):
            return (r*np.sin(a),y,r*np.cos(a))
        rod(m,at(.213,.342),at(.696,.447),.03,'iron')
        if j in (0,3,7):
            rod(m,at(.24,.292),at(.03,.38),.048,'iron')
            m.ball(*at(.035,.38),.085,'iron',sides=10,flat_=.47)
    for y,r in [(.205,.382),(.648,.49)]:
        turn(m,[(y,r-.044),(y+.043,r),(y+.122,r),(y+.14,r-.038),(y+.136,r-.081),(y,r-.096)],'iron')
    m.coin((0,.27,0),(0,1,0),.36,'soot',kit.flat(1),20)
    for i,(x,z,h) in enumerate([(-.256,.018,.795),(-.16,.152,.992),(.183,.142,.82),
                                (.252,-.021,.941),(.028,-.106,1.063)]):
        rod(m,(x*.69-.103,.271,z*.67),(x,h,z),.105,'wood' if i%2 else 'log',kit.pole)
    finish(m, TALL, 62/69)
    m.blaze(0, TALL*.52, TALL*.40, TALL*.95)
