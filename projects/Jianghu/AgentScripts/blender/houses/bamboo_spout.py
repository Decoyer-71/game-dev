from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.0
THRIFTY = False


def build(m):
    def rod(a,b,r,c='wood',t=kit.pole,end=1):
        m.log(a,b,r,c,t,12,True,end)

    def orb(x,y,z,r,c,h=1,t=kit.flat(3)):
        m.ball(x,y,z,r,c,t,12,h)

    def box(x,y,z,w,h,d,c='wood',t=kit.beam):
        m.box(x-w/2,x+w/2,y,y+h,z-d/2,z+d/2,c,t,'')

    def cane(a,b,r,count):
        a,b = np.array(a),np.array(b)
        v = (b-a)/np.linalg.norm(b-a)
        rod(a,b,r,'green',kit.pole)
        for j in range(1,count):
            p = a+(b-a)*j/count
            rod(p-v*r*.18,p+v*r*.18,r*1.13,'green',kit.flat(3))
            rod(p+v*r*.12,p+v*r*.22,r*1.12,'straw',kit.flat(4))
        for p,n in [(a,-v),(b,v)]:
            m.coin(p+n*.004,n,r,'paper',kit.flat(3),12)
            m.coin(p+n*.009,n,r*.61,'bronze',kit.flat(1),12)

    for x,h in [(-.486,.718),(.362,.481)]:
        for z in (-.131,.131):
            box(x,0,z,.071,h+.061,.074,'log')
        for y in (.125,h-.048):
            box(x,y,0,.084,.078,.341)
            orb(x,y+.04,-.18,.02,'bronze')
    cane((-.688,.86,.228),(.741,.458,-.273),.104,4)
    for x in (-.436,.399):
        y = .86-.281*(x+.688)
        rod((x-.023,y+.006,-.353*x),(x+.024,y-.007,-.353*x),.12,'straw',kit.knurl)
    finish(m,TALL,92/56)
