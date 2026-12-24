"""층층이 새순이 난 둥근 관목."""
import math
import kit
from houses.pine import Tree

TALL = 1.1
kit.RAMPS['bush_leaf'] = [(4,30,26),(12,64,40),(35,100,37),
                          (91,138,23),(157,185,19),(212,220,56)]


def shrub(m):
    t = Tree(m,53,TALL)
    for pad in [(30,36,0,28,17,-1.52),(16,27,4,15,15,-.65),
                (44,27,3,15,15,-.6),(31,27,-10,18,12,-.3),(28,14,0,22,13,.38)]:
        t.crown(*pad,pine=False)
    for i,(h,w,_,brush) in enumerate(m.sheets):
        m.sheets[i] = (h,w,'bush_leaf',brush)
    # 3단의 밝은 끝잎은 서로 엇갈린다.
    for row,span,z in [(15,18,-12),(29,25,-14),(41,22,-10)]:
        for i in range(10):
            a = (i-4.5)*.29
            x = 30+span*math.sin(a)
            y = row+m.rng.uniform(-3,3)
            d = z*math.cos(a)-5
            m.quad([t.point(x+5*math.sin(a),y+4,d-3), t.point(x-4,y,d),
                    t.point(x,y-6,d+3), t.point(x+4,y,d)],
                   (math.sin(a),.6,-math.cos(a)),'bush_leaf',
                   kit.strand(5.05-row*.093))
    floor = min(p[1] for face,*_ in m.faces for p in face)
    for face,*_ in m.faces:
        for p in face:
            p[1] -= floor
    return t


def build(m):
    shrub(m).finish(60)