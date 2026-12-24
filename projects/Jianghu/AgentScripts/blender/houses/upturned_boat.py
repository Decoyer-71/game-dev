"""엎어 말리는 낚싯배"""
import kit
from houses.parts_rock import finish

TALL = 0.75
THRIFTY = False


def box(m, x, y, z, w, h, d, color='wood', brush=kit.beam):
    m.box(x-w/2, x+w/2, y, y+h, z-d/2, z+d/2, color, brush, 'd')


def rod(m, a, b, r, color='wood', brush=kit.pole, tip=1):
    m.log(a, b, r, color, brush, 10, True, tip)


def boards(rng,h,w):
    tone = kit.beam(rng,h,w,2.95,False)
    tone[0] += .77
    if h>2:
        tone[-1] = .5
    return tone


def build(m):
    # 용골에서 현까지 좁아지는 널의 끝을 각 늑골에 맞춘다.
    stations = [(-1.32,.064,.049),(-1.139,.19,.234),(-.897,.301,.346),
                (-.538,.372,.403),(0,.393,.426),(.647,.346,.389),
                (1.027,.236,.307),(1.226,.149,.146),(1.314,.116,.039)]
    curve = [(1,0),(.98,.223),(.877,.478),(.709,.723),(.441,.921),(.046,1)]
    for s in (-1,1):
        def point(station,row):
            x,r,h = station
            v,u = row
            return (x,h*u,r*v*s)
        for a,b in zip(stations,stations[1:]):
            for j,(u,v) in enumerate(zip(curve,curve[1:])):
                m.quad([point(a,u),point(a,v),point(b,v),point(b,u)],
                       ((a[2]-b[2])/(b[0]-a[0]),j*.29,s*(1-j*.19)),
                       'wood' if j<4 else 'log',boards)
            for row,r in [(curve[0],.036),(curve[2],.017)]:
                m.log(point(a,row),point(b,row),r,'dark',kit.pole,10,False)
        for x,r in [(-.541,.372),(.642,.346)]:
            box(m,x,0,s*r,.105,.184,.076,'wood')
            rod(m,(x,.12,s*r),(x,.12,s*(r+.058)),.017,'bronze')
    for a,b in zip(stations,stations[1:]):
        rod(m,(a[0],a[2],0),(b[0],b[2],0),.051,'wood')
    for x,r,h in stations[::8]:
        box(m,x,0,0,.049,h,r*2,'dark')
    finish(m, TALL, 176/52)
