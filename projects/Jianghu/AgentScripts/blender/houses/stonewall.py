"""청석 담. 어긋나게 놓인 장대석과 오른쪽의 깨진 모서리."""
import kit
from houses.stele import Carver

TALL = 1.6


def build(m):
    c = Carver(m, 'stonewall', TALL)
    for row,base,joints in [(59,77,[0,37,83,106,135]),(40,59,[2,23,65,100,135])]:
        for left,right in zip(joints,joints[1:]):
            z = 1 if base==77 else m.rng.uniform(.4,2)
            c.cut([(row-.22,left+.18,right-.18,z),(base,left-.18,right+.18,z)],28,.064,crown=base==59 and left>=65)
    c.cut([(20,3,45,1),(26,1,47,1),(41,2,46,1)], 37,.11)
    c.cut([(22,49,78,1.5),(29,46,88,1.5),(41,47,80,1.5)], 35,.12)
    c.cut([(16,76,94,16),(32,77,97,16)], 21,.12)
    for x,y,r,z in [(102,30,10,12),(115,25,9,17),(119,36,11,4),
                    (94,36,9,2),(107,44,10,0),(128,46,7,2)]:
        c.oval(x,y,r,8,z,14)
    # 줄눈 사이로 배경이 비치지 않게 안쪽에 속돌을 댄다.
    m.box(.14,2.69,.02,.82,.215,.5,'tomb',kit.smoothstone(1,False),'bdlr')
    c.done()
