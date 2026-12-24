from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 0.9
THRIFTY = False


def build(m):
    def line(points,r,c='wood',t=kit.pole):
        for a,b in zip(points,points[1:]):
            m.log(a,b,r,c,t,10,False)

    def orb(x,y,z,r,c,h=1,t=kit.flat(3)):
        m.ball(x,y,z,r,c,t,12,h)

    def weave(rng,h,w):
        return 3+kit.smooth(rng,h,w,3)+rng.random((h,w))-.65
    for x,y,z in [(-.244,0,0),(.244,0,0),(0,.408,.017)]:
        def pt(a,b):
            def soft(t):
                return np.sign(t)*abs(t)**.56
            return x+.242*soft(cos(a))*soft(cos(b)),y+.222*(1+soft(sin(b))),z+.222*soft(sin(a))*soft(cos(b))
        for i in range(16):
            a = i*pi/8
            for j in range(-4,4):
                b = j*pi/8
                m.quad([pt(a,b),pt(a,b+pi/8),pt(a+pi/8,b+pi/8),pt(a+pi/8,b)],
                       (cos(a+.19)*cos(b+.19),sin(b+.19),sin(a+.19)*cos(b+.19)),'straw',weave)
        line([pt(a,0) for a in np.linspace(0,2*pi,25)],.021,'bronze')
        for s in (-1,1):
            line([pt(s*pi/2,b) for b in np.linspace(-pi/2,pi/2,15)],.022,'bronze')
        orb(x,y+.22,z-.236,.044,'gold')
    finish(m,TALL,58/54)
