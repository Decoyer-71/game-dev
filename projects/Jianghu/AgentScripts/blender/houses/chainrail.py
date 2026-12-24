"""양쪽 석주에 걸어 늘어뜨린 검은 사슬."""
import numpy as np

import kit
from houses.parts_rock import finish

TALL = 1.1


def build(m):
    for x in (-.87,.87):
        for y,high,ramp,r in [(0,.13,'stone',.26),(.13,.20,'plaster',.23),
                              (.20,.73,'stone',.194),(.73,.82,'plaster',.22),
                              (.82,.91,'stone',.19),(.91,1.01,'plaster',.208)]:
            m.box(x-r,x+r,y,high,.26-r*.76,.26+r*.76,ramp,
                  kit.carved(kit.lotus(19,16),3.9) if high==.73 else kit.smoothstone(3.4))
        m.prism(x,.26,4,.234,.18,1.00,1.08,'plaster',kit.knurl)
        m.box(x-.1273,x+.1273,1.05,1.08,.1327,.3873,'plaster',kit.smoothstone(4),'bdflr')
    # 고리마다 세로와 가로 방향을 번갈아 놓는다.
    for i in range(17):
        t = (i-8)/8
        a = np.array([.688*t,.414+.43*t*t,.26])
        along = np.array([1,1.25*t,0])
        along /= np.linalg.norm(along)
        side = np.array([-along[1],along[0],0])
        if i%2:
            side = .28*side + np.array([0,0,.96])
        def link(j,r):
            angle = j*np.pi/4
            return a + along*(.084 - r)*np.cos(angle) + side*(.056-r)*np.sin(angle)
        for j in range(8):
            m.quad([link(j,0),link(j,.035),link(j+1,.035),link(j+1,0)],
                   np.cross(side,along),'onyx',kit.flat([2,4,3,2,1,0,1,2][j]))
    finish(m,TALL,110/53)
