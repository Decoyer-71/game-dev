"""세 단 막돌담을 덮은 눈."""
import kit
from houses.rock import facet, finish
from houses.snow_rock import drift, DARK, ICE, powder

TALL = 1.6
THRIFTY = False


def build(m):
    m.box(-1.77,1.77,0,1.07,.24,.8,DARK,kit.rubble(18,1.6),'d')
    for j,count in enumerate((6,7,6)):
        for i in range(count):
            x = (i+.5-count/2)*3.7/count
            a = 1.85/count
            y = j*.365
            z = m.rng.uniform(-.045,.04)
            rim = [(x+u*a,y+v,z) for u,v in [(-.97,.04),(-.79,.34),(.84,.36),(.98,.03)]]
            facet(m,rim,DARK,kit.cracked(m.rng.uniform(2,3),1))
            for i in range(4):
                p,q = rim[i-1],rim[i]
                def edge(t):
                    return (x+(t[0]-x)*1.18,max(0,y+.18+(t[1]-y)*1.33),.26)
                facet(m,[p,edge(p),edge(q),q],DARK,kit.flat([1,2,4,1][i]))
    # 돌 사이에 눈이 끊기지 않도록 처진 앞턱부터 뒤까지 잇는다.
    last = None
    for i,lip in enumerate([1.04,.94,1.02,.83,.98,1.01,.97,.87,1.02,.93,1.04]):
        x = (i-5)*.382
        y = m.rng.uniform(1.34,1.43)
        row = [(x,lip,.11),(x,lip+.08,-.15),(x,y,-.095),(x,1.48,.87)]
        if last:
            for k in range(3):
                facet(m,[last[k],last[k+1],row[k+1],row[k]],ICE,
                      powder([2.3,4.4,4.85][k],k==1))
        if i in (0,10):
            m.quad(row,(i-5,0,0),ICE,powder(3.7))
        last = row
    for x,w in [(-1.08,1.12),(.99,1.47)]:
        drift(m,x,-.04,w,.45,.2,white=True)
    finish(m,TALL,159/67)
