"""부두의 붉은 북"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.2
THRIFTY = False


def box(m, x, y, z, w, h, d, color='wood', brush=kit.beam):
    m.box(x-w/2, x+w/2, y, y+h, z-d/2, z+d/2, color, brush, 'd')


def turn(m, profile, color, brush=kit.pole, x=0, z=0, count=20):
    m.lathe(x, z, profile, color, brush, count)


def rod(m, a, b, r, color='wood', brush=kit.pole, tip=1):
    m.log(a, b, r, color, brush, 10, True, tip)


def place(m, first, at, angle):
    c, s = np.cos(angle), np.sin(angle)
    rot = np.array([[1,0,0],[0,c,-s],[0,s,c]])
    for pts, ns, _, _ in m.faces[first:]:
        for p, n in zip(pts, ns):
            p[:] = rot @ p + at
            n[:] = rot @ n


def build(m):
    for x in (-.419,.419):
        box(m,x,0,0,.183,.123,.627,'dark')
        box(m,x,.09,0,.124,.577,.449,'wood')
        box(m,x,.508,0,.169,.15,.515,'dark')
        for y in (.17,.564):
            rod(m,(x,y,-.22),(x,y,-.276),.036,'bronze')
        rod(m,(x,.188,0),(.18*np.sign(x),.477,0),.065,'dark')
    box(m,0,.12,0,.843,.104,.123)
    box(m,0,.409,0,.857,.122,.389,'dark')
    first = len(m.faces)
    skin, shell = 'paper', 'red'
    turn(m, [(-.302,.478),(-.245,.532),(0,.579),(.32,.532),(.382,.478)], shell,
         kit.smoothstone(3,False), count=28)
    for sign in (-1,1):
        y = .39 if sign==1 else -.31
        turn(m, [(y-.045,.471),(y,.526),(y+.045,.471)],shell,kit.smoothstone(3.5,False),count=28)
        m.coin((0,y+sign*.046,0),(0,sign,0),.473,skin,kit.flat(2),28)
        if sign < 0:
            continue
        turn(m, [(y+.036,.46),(y+.055,.465),(y+.055,.412)],shell,kit.flat(3),count=28)
        for a in np.arange(12)*np.pi/6:
            m.ball(.444*np.sin(a),y+.056,.444*np.cos(a),.025,'gold',kit.flat(4),10,.7)
    place(m, first, (0,1.062,0), -np.pi/2+.43)
    finish(m, TALL, 51/64)
