"""햇살이 비치는 겹벚나무."""
import numpy as np
import kit
from houses.pine import Tree

TALL = 4.8
kit.RAMPS['tree_cherry_bloom'] = [(73,13,41),(143,29,66),(207,54,93),
                                 (246,103,135),(255,161,171),(255,221,192)]


def bloom(brush):
    def paint(rng, h, w):
        tone = brush(rng,h,w) + .23
        # 작은 다섯 잎 꽃과 노란 꽃술
        for _ in range(h*w//47 if min(h,w)>4 else 0):
            y,x = rng.integers(2,h-2),rng.integers(2,w-2)
            light = min(5, tone[y,x]+1.6)
            for a,b in [(-1,0),(0,-1),(0,1),(1,-1),(1,1)]:
                tone[y+a,x+b] = light
            tone[y,x] = 14 if light > 4 else 1
        return tone
    return paint


def build(m):
    t = Tree(m,211,TALL)
    t.limb([(91,211,0,21),(87,179,0,14),(105,148,4,16),(88,111,1,12),
            (103,74,4,7),(95,29,0,3)],6)
    t.roots(91,19)
    for path in [
        [(92,123,2,7),(64,120,1,5),(27,142,-3,2)],
        [(84,111,1,6),(50,90,-5,3),(18,93,-6,2)],
        [(103,154,4,7),(142,136,3,5),(155,101,1,2)],
        [(88,111,1,6),(131,82,6,4),(154,48,4,2)],
        [(102,76,4,6),(62,59,-2,4),(35,50,-6,1)]]:
        t.limb(path)
    first = len(m.sheets)
    for pad in [(100,26,7,40,24,.8),(61,28,0,19,17,.6),(150,48,5,32,22,.5),
                (121,60,-14,27,21,.4),(44,57,0,31,23,.8),(86,68,-21,34,22,.55),
                (37,94,-4,36,23,.25),(60,108,9,25,18,-.8),(48,140,-3,39,19,.25),
                (69,132,-18,22,16,.5),(155,137,9,30,21,-.6),(158,99,2,32,21,.6),
                (131,108,-19,26,18,.65),(173,120,-7,21,16,.05)]:
        x,y,z,w,h,light = pad
        t.crown(x,y,z,w*1.14,h*1.31,light-.28,pine=False)
    for i in range(first,len(m.sheets)):
        h,w,_,brush = m.sheets[i]
        m.sheets[i] = (h,w,'tree_cherry_bloom|gold',bloom(brush))
    t.finish(194)