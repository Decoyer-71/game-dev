"""두 홍등 아래 찻잔을 파는 길가 다점."""
import numpy as np
import kit
from houses.parts_rock import finish

TALL = 3.4
THRIFTY = False


def tiles(rng,h,w):
    y,x = np.indices((h,w))
    row = y % 10
    tone = np.array([0,2,4,4,3,2,2,2,1])[x%9] + (row>6)*.7
    tone += kit.smooth(rng,h,w,4)-.6
    return np.where((row==0)| (y==h-1),0,tone)


def roof(m,x,y,z,r,run,rise):
    # 마루 양끝과 처마 귀를 들고, 내림마루를 따라 두 번 꺾는다.
    def point(i,j):
        t = j/2
        return np.array((x+i*(r-.31*t),y+rise*t*t+.21*abs(i)**4,z+t*run))
    for j in range(2):
        for a,b in zip([-1,-.72,0,.72],[-.72,0,.72,1]):
            p,q = point(a,j),point(b,j)
            m.quad([p,point(a,j+1),point(b,j+1),q],(0,1,-rise*(j+.5)/run),'soot',tiles)
            if not j:
                m.quad([p-[0,.12,0],p,q,q-[0,.12,0]],(0,0,-1),'dark',kit.beam)
            else:
                m.sweep([point(a,2),point(b,2)],.08,.095,'ash',kit.beam,(0,0,1))
    for s in (-1,1):
        for j in range(2):
            p,q = point(s,j),point(s,j+1)
            m.sweep([p,q],.063,.076,'ash',kit.beam,(1,0,0))
            m.quad([p,p+[0,-.32,.34],q+[0,-.32,.34],q],(s,1,0),'soot',tiles)
        p = point(s,2)
        m.log(p,p+[s*.09,.15,0],.082,'ash',kit.beam,4,False)


def window(m,x,y,z,w,h):
    m.box(x-w,x+w,y,y+h,z-.06,z,'dark',kit.beam)
    m.box(x-w+.05,x+w-.05,y+.06,y+h-.06,z-.08,z-.06,'wood|night',bars,'bdlrt')


def bars(rng,h,w):
    y,x = np.indices((h,w))
    return np.where((x%5<2)|(y%9<2),2+(x%5==0)*1.5,11)


def build(m):
    m.box(-2.11,1.12,0,.42,.95,1.95,'ash',kit.bricks(10,18))
    m.box(-2.08,-1.32,.42,2.31,1,1.92,'plaster',kit.plaster)
    window(m,-1.7,.91,.99,.24,.9)
    m.box(-1.31,1.12,.42,2.34,1.7,1.91,'dark',kit.planks)
    for x in [-2.09,-1.29,-.63,.98]:
        m.box(x-.065,x+.065,.02,2.35,.9,1.07,'wood',kit.beam,'bdt')
    for y in [.51,.93,1.38]:
        m.box(-1.24,1.04,y,y+.09,1.12,1.74,'wood')
    for y,xs in [(.60,[-.42,-.09,.32,.72]),(1.02,[-.45,-.12,.22])]:
        for x in xs:
            m.lathe(x,1.18,[(y,.08),(y+.13,.142),(y+.21,.085)],'paper',kit.lacquer,4)
    m.box(-2.19,1.21,2.06,2.37,.84,1.92,'wood',kit.beam)
    roof(m,-.5,2.39,.73,1.94,.83,.49)
    for y in [1.12,1.66]:
        m.lathe(-1.01,.59,[(y,.09),(y+.08, .184),(y+.37, .184),(y+.45,.09)],'red',kit.lacquer,6)
    m.box(-1.04,-.98,1.12,2.18,.76,.81,'gold')
    # 무명천에 남은 주름과 해진 끝
    for i in range(12):
        def edge(k,t):
            u = k/12
            return (-.81+u*3.18,2.31-.01*t-.15*np.sin(np.pi*u)-.07*np.sin(np.pi*t),
                    .91-.86*t+.055*(k%2))
        p,q = np.array(edge(i,1)),np.array(edge(i+1,1))
        for a,b in [(1,.5),(.5,0)]:
            m.quad([edge(i,a),edge(i,b),edge(i+1,b),edge(i+1,a)],(0,1,-.2),'paper',kit.flat(2.5+i%2*.4))
        m.quad([p-[0,.17,0],p,q,q-[0,.1+.10*(i%3),0]],(0,0,-1),'paper',kit.beam)
    m.log((2.34,0,.08),(2.4,2.36,.08),.055,'log',kit.pole,4)
    for x in [-.53,.83]:
        m.box(x-.6,x+.6,.34,.44,0,.37,'log')
        for u in [x-.44,x+.44]:
            m.box(u-.062,u+.062,0,.34,.06,.33,'wood')
    m.lathe(1.8,.51,[(0,.21),(.5,.39),(.75,.26)],'wood',kit.lacquer,7)
    m.lathe(1.8,.51,[(.66,.33),(.82,.24),(.84,.001)],'red',kit.beam,7)
    finish(m,TALL,274/192)
