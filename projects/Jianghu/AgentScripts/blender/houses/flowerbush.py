"""분홍 꽃과 금빛 꽃술이 달린 관목."""
from houses.bush import shrub
from houses.plum_pink import flower

TALL = 1.1


def build(m):
    t = shrub(m)
    for x,y,z,r in [(18,17,-17,7),(39,20,-21,8),(21,35,-23,7),
                    (38,38,-24,6),(51,32,-19,6),(30,12,-18,4)]:
        flower(t,x,y,z,r,.15)
    t.finish(62)