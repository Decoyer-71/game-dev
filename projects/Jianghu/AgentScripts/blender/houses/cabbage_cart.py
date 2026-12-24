"""배추와 무를 실은 두 바퀴 수레"""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.3
THRIFTY = False


def box(m, x, y, z, w, h, d, color='wood', brush=kit.beam):
    m.box(x-w/2, x+w/2, y, y+h, z-d/2, z+d/2, color, brush, 'd')


def turn(m, profile, color, brush=kit.pole, x=0, z=0, count=20):
    m.lathe(x, z, profile, color, brush, count)


def rod(m, a, b, r, color='wood', brush=kit.pole, tip=1):
    m.log(a, b, r, color, brush, 10, True, tip)


def place(m, first, at, angle):
    c, s = np.cos(angle), np.sin(angle)
    rot = np.array([[1,0,0],[0,c,-s],[0,s,c]])
    for pts, ns, _, _ in m.faces[first:]:
        for p, n in zip(pts, ns):
            p[:] = rot @ p + at
            n[:] = rot @ n


def leaf(rng,h,w):
    y,x = np.mgrid[:h,:w]
    rib = np.abs(x-w//2)
    return 2.6+kit.smooth(rng,h,w,3)+(rib==0)*1.7+((y+rib)%4==0)*.9


def cabbage(m,x,y,z,r):
    m.ball(x,y,z,r*.92,'green',kit.flat(4),12)
    for j in range(8):
        a = j*np.pi/4
        def point(k,u):
            rad,h,width = [(.36,-.76,.34),(.89,-.26,.56),(1,.246,.537),
                           (.768,.715,.423),(.437,.893,.132)][k]
            rad += .099*(j%2)-u*u*.129
            return (x+r*(rad*np.sin(a)+u*width*np.cos(a)),y+r*(h-.122*(j%2)),
                    z+r*(-rad*np.cos(a)+u*width*np.sin(a)))
        for k in range(4):
            for u in (-1,0):
                m.quad([point(k,u),point(k+1,u),point(k+1,u+1),point(k,u+1)],
                       (np.sin(a),(k-1)*.57,-np.cos(a)),'green',leaf)


def build(m):
    box(m,0,.407,0,1.261,.087,.736,'dark')
    for s in (-1,1):
        z = .358*s
        box(m,0,.475,z,1.262,.258,.054,'wood',kit.planks)
        for y in (.418,.713):
            box(m,0,y,z,1.371,.078,.098,'log')
        for x in (-.613,.613):
            box(m,x,.387,z,.082,.418,.127)
            for y in (.458,.758):
                rod(m,(x,y,z),(x,y,z+s*.077),.023,'bronze')
        box(m,s*.59,.473,0,.071,.261,.701,'wood',kit.planks)
        rod(m,(.499,.44,z), (1.192,.623,z),.046,'wood')
        box(m,.571,0,z,.078,.424,.077)
    rod(m,(-.135,.346,-.538),(-.135,.346,.538),.063,'dark')
    for z in (-.477,.477):
        first = len(m.faces)
        turn(m,[(-.045,.281),(-.047,.346),(.048,.346),(.048,.281),(-.045,.281)],'wood',count=24)
        turn(m,[(-.052,.277),(-.054,.335)],'log',kit.pole,count=24)
        for j in range(8):
            a = j*np.pi/4
            rod(m,(0,0,0),(.295*np.sin(a),0,.295*np.cos(a)),.022,'wood')
        rod(m,(0,-.065,0),(0,.072,0),.069,'log')
        place(m,first,(-.135,.346,z),-np.pi/2)
    for x,y,z,r in [(-.351,.791,.128,.234),(-.117,.928,.083,.226),(.145,.785,.067,.185),
                    (-.417,.764,-.168,.207),(-.042,.761,-.15,.243)]:
        cabbage(m,x,y,z,r)
    for j in range(3):
        x,z = .201+j*.087,.206-j*.189
        tip = (x+.141,1.017-j*.043,z)
        rod(m,tip,(x-.064,.613,z),.113,'paper',kit.flat(4),.284)
        for k in (-1,0,1):
            rod(m,tip,(tip[0]+.063+k*.079,tip[1]+.189-abs(k)*.071,z+.044*k),
                .029,'green',leaf,1.78)
    finish(m, TALL, 138/110)
