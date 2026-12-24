"""산채 가죽 움막. 가죽을 잇는 굵은 시침이 처진다."""
import numpy as np
import kit
from houses.parts_rock import finish
from houses.palisade import cord

TALL = 2.9
THRIFTY = False


def hide(rng,h,w):
    tone = kit.folds(2,3.51,.48)(rng,h,w)+kit.smooth(rng,h,w,11)-.45
    tone[-1]=tone[:,0]=tone[:,-1]=0
    return tone


def seam(rng,h,w):
    y,x = np.mgrid[:h,:w]
    return np.where((y%7)<3, np.where(y%7==2,0,5),np.where(abs(x-w//2)<2,1,3))


def build(m):
    def panel(i,t):
        a = abs(i)
        x,y,z = [(0,1.41,-1.17),(.68,1.47,-1.09),(1.87,.57,-.83),
                 (1.83,.49,.58),(.83,2.29,.99)][a]
        return np.array([np.sign(i)*(x*(1-t)+(.79+.045*(a-1))*t*min(a,1)),
                         y*(1-t)+2.29*t-.22*np.sin(t*np.pi),z*(1-t)+.99*t])
    for i in range(-3,3):
        def cloth(u,v):
            a,b = panel(i,v),panel(i+1,v)
            return a+(b-a)*u-(0,.14*np.sin(u*np.pi)*(1-v),0)
        m.drape(cloth,2,3,1.28,2.41,'log',hide,False)
        for k in range(4):
            p,q = cloth(k/4,0),cloth((k+1)/4,0)
            d = (0,m.rng.uniform(.115,.31),.036)
            m.quad([p-d,p,q,q-(0,.118,.02)],(0,0,-1),'log',hide)
    for i in (-1,0,1):
        for k in range(3):
            a,b = [panel(i,t/3)+(0,.025,-.023) for t in (k,k+1)]
            d = (.084,0,0)
            m.quad([a-d,b-d,b+d,a+d],(0,1,-.53),'straw',seam)
    for s in (-1,1):
        m.quad([(s*.92,0,-1.22),panel(s,0),panel(s*2,0),(s*2.08,0,-.912)],
               (s*.22,0,-1),'log',hide)
        m.quad([(s*2.08,0,-.912),panel(s*2,0),panel(s*3,0),(s*1.74,0,.78)],
               (s,0,0),'wood',hide)
        for x,y,z,dx in [(.68,1.62,-1.09,.23),(1.87,.68,-.83,.19),(.81,2.54,.99,.07)]:
            m.log((s*(x+dx),0,z-.12),(s*x,y,z),.113,'wood',kit.pole,6,False)
            m.coin((s*x,y,z),(0,1,0),.111,'log',kit.rings,6)
            m.lathe(s*(x+.028),z-.018,[(y-.255,.142),(y-.152,.142)],'straw',cord,4)
        m.quad([(s*.92,0,-1.22),panel(s,0),(.62*s,1.155,-.31),(.85*s,0,-.31)],
               (-s,0,0),'night',kit.flat(3))
    m.quad([(-.86,0,-.312),(-.63,1.155,-.312),(.63,1.155,-.312),(.86,0,-.312)],
           (0,0,-1),'night',kit.flat(3))
    m.box(-.89,.89,0,.02,-1.18,-.31,'night',kit.flat(4),'bdlr')
    finish(m,TALL,209/139)
