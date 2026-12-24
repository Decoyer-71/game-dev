"""바윗돌에 꽂힌 다섯 자루와 붉은 검수."""
import numpy as np

import kit
from houses.parts_snow_rock import DARK
from houses.parts_rock import finish
from houses.stones import block

TALL = 2.4
THRIFTY = False
kit.RAMPS['swordmound_edge'] = [(28,26,43),(75,73,94),(121,123,147),
                                (173,176,195),(221,220,215),(255,247,219)]


def sword(m,x,y,z,length,slope):
    first = len(m.faces)
    for sign in (-1,1):
        for side in (-1,1):
            m.quad([(0,0,side*.024),(0,.65,side*.024),(sign*.061,.65,0),(sign*.044,0,0)],
                   (sign*.44,0,side),'swordmound_edge',kit.flat(5 if sign<0 else 3))
    m.box(-.15,.15,.65,.72,-.05,.05,'gold',kit.knurl,'d')
    m.box(-.042,.042,.72,.95,-.038,.038,'dark',kit.sheaf,'td')
    m.box(-.063,.063,.95,1,-.052,.052,'gold',kit.knurl,'d')
    for (u,v),(a,b) in zip([(0,.97),(.146,.89),(.159,.72)],[(.146,.89),(.159,.72),(.19,.52)]):
        m.quad([(a-.04,b,-.065),(u-.026,v,-.064),(u+.026,v,-.064),(a+.04,b,-.065)],
               (0,0,-1),'red',kit.folds(1))
    rot = np.array([[1,slope,0],[-slope,1,0],[0,0,1]])
    for corners,normals,_,_ in m.faces[first:]:
        for p,n in zip(corners,normals):
            p[:] = (x,y,z)+rot@p*length
            n[:] = rot@n
            n /= np.linalg.norm(n)


def build(m):
    for spec in [(-.39,.94,.97,.77,.86),(.39,.91,.94,.72,.81),
                 (0,.51,1.05,.88,.76),(-.71,.27,.84,.61,.38),
                 (.78,.29,.71,.61,.34),(-.94,.65,.48,.49,.39)]:
        block(m,*spec,DARK,lean=.11,light=.23)
    for spec in [(0,.69,.96,1.48,.015),(-.44,.68,.76,1.26,-.23),
                 (.43,.63,.72,1.27,.25),(-.68,.24,.24,1.1,-.36),(.78,.2,.22,1.16,.28)]:
        sword(m,*spec)
    finish(m,TALL,1)
