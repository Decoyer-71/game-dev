"""마을의 대바구니와 소쿠리"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.0
THRIFTY = False


def turn(m, profile, color, brush=kit.pole, x=0, z=0, count=20):
    m.lathe(x, z, profile, color, brush, count)


def path(m, points, r, color, brush=kit.pole):
    for a, b in zip(points, points[1:]):
        m.log(a, b, r, color, brush, 10, False)
    for p in points[1:-1]:
        m.ball(*p, r*1.04, color, kit.flat(3), 10)


def weave(rng,h,w):
    y,x = np.mgrid[:h,:w]
    strand = (x//3+y//2)%2
    tone = 2.9+strand-(y%2)*1.2-(x%3==0)*.9
    return tone+kit.smooth(rng,h,w,4)


def rim(m,x,z,y,r):
    turn(m,[(y-.029,r),(y-.017,r+.023),(y+.02,r+.026),
            (y+.037,r),(y+.021,r-.025),(y-.018,r-.022)],'straw',kit.knurl,x,z)


def build(m):
    for x,z,r,h in [(-.368,.161,.237,.511),(-.105,-.245,.174,.31),(.334,-.253,.261,.113)]:
        turn(m,[(0,r*.789),(h,r)],'straw',weave,x,z)
        turn(m,[(h,r-.018),(.023,r*.756)],'wood',weave,x,z)
        m.coin((x,.028,z),(0,1,0),r*.782,'straw',weave,20)
        rim(m,x,z,h,r)
    turn(m,[(.536,.23),(.586,.173),(.615,.008)],'straw',weave,-.368,.161)
    path(m,[(-.368+.078*np.cos(a),.605+.077*np.sin(a),.161)
            for a in np.arange(9)*np.pi/8],.016,'straw')
    x,z = .22,.266
    # 대오리를 좌우로 엇갈려 엮고 안쪽은 비운다.
    for s in (-1,1):
        for j in range(13):
            def reed(k):
                a = j*np.pi*2/13+s*k*.238
                r = .237+.014*k+.006*s
                return (x+r*np.sin(a),.012+k*.113,z+r*np.cos(a))
            for k in range(6):
                m.log(reed(k),reed(k+1),.019,'straw',kit.flat(3.6 if s<0 else 2.7),10,False)
    m.coin((x,.014,z),(0,1,0),.241,'straw',weave,20)
    rim(m,x,z,.031,.234)
    rim(m,x,z,.69,.32)
    finish(m, TALL, 124/104)
