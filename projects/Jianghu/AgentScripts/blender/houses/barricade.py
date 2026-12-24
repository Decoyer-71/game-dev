"""해골 깃발이 찢겨 나부끼는 길목."""
import numpy as np
import kit
from houses.palisade import stake,knot
from houses.parts_rock import finish

TALL = 1.8
THRIFTY = False


def flag(rng,h,w):
    y,x = np.mgrid[:h,:w]
    u,v = (x/w-.39)*3.6,(y/h-.47)*2.7
    skull = (u*u+v*v<.69) | ((abs(u)<.46)&(v>0)&(v<.96))
    holes = ((abs(u)-.35)**2+(v-.06)**2<.055) | ((abs(u)<.14)&(v>.24)&(v<.46))
    teeth = (v>.69)&(abs(u*3-np.rint(u*3))<.13)
    return np.where(skull & ~holes & ~teeth,13,kit.smooth(rng,h,w,5)*1.4)


def build(m):
    for x in (-.61,.29):
        m.log((x,0,.37),(x+.14,.7,0),.063,'old',kit.pole,5,False)
    for i in range(5):
        stake(m,-.63+i*.288,0,.94+.047*(i%3),.083,.134)
    for y in (.22,.63):
        m.box(-.694,.695,y-.064,y+.064,-.15,-.054,'old',kit.beam,'d')
    for x in (-.56,.45):
        knot(m,x,.63,-.16,.061)
    m.log((-.48,0,-.195),(.065,1.94,-.195),.041,'wood',kit.pole,5)
    for y in (.22,.63,1.45,1.82):
        knot(m,-.48+y*.281,y,-.24,.049)
    def cloth(u,v):
        t = u*(1-(u==1)*[.05,.28,.09,.23,0,.12,.16,.34,.03][round(v*8)])
        return (.02-.114*(1-v)+t*.70,1.37+v*.47-.126*t+.043*np.sin(t*7),
                -.2+.079*np.sin(t*8))
    m.drape(cloth,3,8,.70,.47,'soot|white',flag,False)
    finish(m,TALL,90/115)
