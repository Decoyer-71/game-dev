from math import cos, sin, pi

import numpy as np
import kit
from houses.parts_rock import finish

TALL = 1.0
THRIFTY = False


def build(m):
    def rod(a,b,r,c='wood',t=kit.pole,end=1):
        m.log(a,b,r,c,t,12,True,end)

    def pot(x,z,profile,c,t=kit.pole):
        m.lathe(x,z,profile,c,t,16)

    rod((-.027,0,0),(-.027,.394,0),.041)
    for s in (-1,1):
        rod((-.027,.368,0),(-.027+s*.093,.541,0),.044,end=.705)
    pot(-.027,0,[(.326,.058),(.383,.059)],'straw',kit.knurl)
    def pole(t):
        return (.389-.817*t,.033+1.271*t-.307*t*t,0)
    for j in range(8):
        rod(pole(j/8),pole((j+1)/8),.029-j*.0023,'green',end=.91)
    rod(pole(0),pole(.156),.041,'log')
    for t in (.028,.082,.136,.526,.836):
        rod(pole(t),pole(t+.017),.047-.035*t,'straw')
    rod(pole(1),(-.428,.221,0),.005,'soot')
    pot(-.428,0,[(.122,.007),(.174,.043),(.194,.052)],'gold')
    pot(-.428,0,[(.194,.052),(.228,.038),(.256,.012)],'red')
    finish(m,TALL,67/77)
