"""산채의 네 궤에 두른 금장"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.2
THRIFTY = False


def build(m):
    from houses.chest import coffer
    for x,y,z,a in [(-.526,0,.027,.066),(.556,0,.038,-.29),( .389,0,.745,-.04),(.073,.671,.553,.085)]:
        first = len(m.faces)
        sheet = len(m.sheets)
        coffer(m,False)
        for k in range(sheet,len(m.sheets)):
            h,w,color,brush = m.sheets[k]
            m.sheets[k] = (h,w,'door' if color=='wood' else color,brush)
        c,s = np.cos(a),np.sin(a)
        rot = np.array([[c,0,-s],[0,1,0],[s,0,c]])
        for pts,ns,_,_ in m.faces[first:]:
            for p,n in zip(pts,ns):
                p[:] = rot @ (p-[0,0,.35])+(x,y,z)
                n[:] = rot @ n
    finish(m, TALL, 94/74)
