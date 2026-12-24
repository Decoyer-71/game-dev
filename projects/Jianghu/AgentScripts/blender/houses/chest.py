"""황동 띠를 두른 홍목 궤짝."""
import numpy as np

import kit
from houses.parts_rock import finish

TALL = .9
# 맞닿은 뚜껑 옆판을 한 평면에 유지한다.
THRIFTY = False


def brass(rng, h, w):
    tone = kit.beam(rng,h,w,3.15)
    if min(h,w) >= 4:
        for y in range(2,h-1,7):
            tone[y-1:y+1,w//2-1:w//2+1] = [[5,4],[2,1]]
    return tone


def lock(rng, h, w):
    y,x = np.mgrid[:h,:w]
    hole = ((x-w//2)**2+(y-h//3)**2 < (w*.21)**2) | ((abs(x-w//2)<1) & (y<h*.8) & (y>=h//3))
    return np.where(hole,0,kit.smoothstone(3.7)(rng,h,w))


def coffer(m, opened):
    def boards(rng,h,w):
        return kit.planks(rng,h,w,7,2.85,False)

    m.box(-.49,.49,0,.375,.05,.12,'wood',boards,'d')
    m.box(-.49,.49,0,.375,.58,.65,'wood',boards)
    m.box(-.42,.42,.045,.08,.11,.59,'night',boards,'bdflr')
    for s in (-1,1):
        x = .453*s
        m.box(x-.036,x+.036,0,.375,.12,.58,'dark',boards,'d')
        x = .399*s
        m.box(x-.059,x+.059,.01,.388,.028,.126,'gold',brass)
        m.log((x-.067,.38,.635),(x+.067,.38,.635),.04,'bronze',kit.pole,6)
    m.box(-.502,.502,.324,.382,.024,.128,'bronze',kit.beam)
    for s in (-1,1):
        m.box(.49*s-.018,.49*s+.018,.26,.376,.114,.583,'bronze',brass)
    m.box(-.098,.098,.239,.416,0,.069,'gold',lock)
    # 뚜껑을 경첩 축 둘레로 돌린다.
    first = len(m.faces)
    profile = [(.028,.39),(.034,.515),(.10,.615),(.21,.67),(.47,.67),(.59,.62),(.66,.51),(.66,.39)]
    for (z,y),(q,v) in zip(profile,profile[1:]):
        for x,r,off,ramp,paint in [(0,.515,0,'wood',boards),(-.335,.066,.014,'gold',brass),(.335,.066,.014,'gold',brass)]:
            def point(a,b,c):
                return (a,b+off*(b-.385)*4,c+off*(c-.34)*3)
            m.quad([point(x-r,y,z),point(x-r,v,q),point(x+r,v,q),point(x+r,y,z)],
                   (0,q-z,y-v),ramp,paint)
        for s in (-1,1):
            a = s*.515
            if q-z > .001:
                m.quad([(a,.379,z),(a,y,z),(a,v,q),(a,.379,q)],(s,0,0),'wood',boards)
    if not opened:
        m.box(-.506,.506,.379,.398,.032,.657,'dark',boards,'btlrf')
    if opened:
        m.box(-.51,.51,.364,.405,.031,.659,'dark',boards,'bt')
        m.box(-.096,.096,.321,.39,.026,.085,'gold',brass,'t')
        for x in (-.461,.461):
            m.box(x-.043,x+.043,.346,.389,.035,.65,'wood',kit.beam,'t')
        for z in (.045,.602):
            m.box(-.503,.503,.34,.395,z,z+.048,'wood',kit.beam,'t')
        a = np.radians(96)
        rot = np.array([[1,0,0],[0,np.cos(a),-np.sin(a)],[0,np.sin(a),np.cos(a)]])
        hinge = np.array([0,.385,.643])
        for pts,ns,_,_ in m.faces[first:]:
            for p,n in zip(pts,ns):
                p[:] = rot @ (p-hinge)+hinge
                n[:] = rot @ n


def build(m):
    coffer(m, False)
    finish(m,TALL,52/43)
