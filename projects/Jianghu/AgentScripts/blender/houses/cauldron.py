"""砖灶 — 벽돌 아궁이 위로 두 줄기 김이 오른다."""
import math
import kit
from houses.campfire import embers
from houses.parts_rock import finish

TALL = 1.6
THRIFTY = False


def build(m):
    m.box(-.39,.39,0,.388,-.194,.325,'stone',kit.bricks(5,11,2.6))
    m.arch_wall(-.394,.394,0,.394,-.361,0,.192,.111,.18,'wood',kit.bricks(6,11,3.3),6)
    m.arch(0,.192,0,.111,.18,-.361,.163,'stone',.077,.032,6)
    for s in (-1,1):
        m.box(s*.389-.012,s*.389+.012,0,.39,-.36,-.19,'old',kit.bricks(6,12),'bdf')
        m.box(s*.375-.061,s*.375+.061,.386,.506,-.358,.318,'ash',kit.stone)
    with m.moved(z=-.267):
        with m.burning():
            embers(m,.016,.174)
    m.lathe(0,0,[(.397,.226),(.526,.383),(.742,.465),(.793,.501),(.793,.405)],
            'onyx',kit.lacquer,12)
    m.coin((0,.775,0),(0,1,0),.421,'night',kit.flat(2),12)
    for s in (-1,1):
        for k in range(5):
            def edge(i,r):
                a = math.pi*i/5
                return (s*(.455+r*math.cos(a)),.762+r*math.sin(a),0)
            m.quad([edge(k,.049),edge(k,.089),edge(k+1,.089),edge(k+1,.049)],
                   (0,.25,-1),'iron',kit.flat(2.7))
    with m.burning(smoke=True):
        for x,z,h in [(-.096,.019,.534),(.152,-.042,.386)]:
            def puff(i,k):
                a = k*math.pi/2
                r = [.052,.075,.065,.093,.093,.005][i]
                return (x+.056*math.sin(i*1.66)+r*math.sin(a),.78+h*i/5,z-r*math.cos(a))
            for k in range(4):
                a = (k+.5)*math.pi/2
                for i in range(5):
                    m.quad([puff(i,k),puff(i+1,k),puff(i+1,k+1),puff(i,k+1)],
                           (math.sin(a),.27,-math.cos(a)),'white',kit.flat(4.3))
    finish(m,TALL,50/73)
