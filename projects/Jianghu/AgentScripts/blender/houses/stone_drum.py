"""구름무늬 석고"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.2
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


def place(m, first, at, angle):
    c, s = np.cos(angle), np.sin(angle)
    rot = np.array([[1,0,0],[0,c,-s],[0,s,c]])
    for pts, ns, _, _ in m.faces[first:]:
        for p, n in zip(pts, ns):
            p[:] = rot @ p + at
            n[:] = rot @ n


def scroll(rng,h,w):
    y,x = np.mgrid[:h,:w]
    u,v = (x+.5)*2/w-1,(y+.5)*2/h-1
    r = np.hypot(u,v)
    a = np.arctan2(v,u)
    d = np.hypot(abs(u)-.33,abs(v)-.31)
    wave = np.sin(np.arctan2(abs(v)-.31,abs(u)-.33)+d*19)
    return np.where((r<.74)&(d<.32)&(wave<.06),2,
                    np.where((r>.74)&(r<.81),1,3.5+np.cos(4*a)*.45))


def build(m):
    box(m,0,0,0,1.18,.148,.69,'stone',kit.smoothstone(3.7))
    box(m,0,.145,0,1.046,.24,.55,'stone',curl(2,4,5))
    box(m,0,.382,0,1.118,.128,.62,'stone',kit.smoothstone(3.8))
    for x in (-.398,.398):
        box(m,x,.51,0,.176,.167,.364,'stone',kit.smoothstone(3.5))
    first = len(m.faces)
    skin, shell = 'stone', 'stone'
    turn(m, [(-.302,.478),(-.245,.532),(0,.579),(.245,.532),(.302,.478)], shell,
         kit.smoothstone(3,False), count=28)
    for sign in (-1,1):
        y = .31*sign
        turn(m, [(y-.045,.471),(y,.526),(y+.045,.471)],shell,kit.smoothstone(3.5,False),count=28)
        m.coin((0,y+sign*.046,0),(0,sign,0),.473,skin,scroll,28)
        if sign < 0:
            continue
        turn(m, [(y+.036,.46),(y+.055,.465),(y+.055,.412)],shell,kit.flat(3),count=28)
        for a in np.arange(8)*np.pi/4:
            m.ball(.444*np.sin(a),y+.056,.444*np.cos(a),.04,'stone',kit.flat(4),10,.7)
    place(m, first, (0,1.062,0), -np.pi/2)
    finish(m, TALL, 56/76)
