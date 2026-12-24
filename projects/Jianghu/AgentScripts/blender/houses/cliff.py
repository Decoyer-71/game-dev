"""이끼가 바위틈을 타고 번진 낮은 벼랑."""
import kit
from houses.cliffwall import pillar
from houses.rock import finish
from houses.stones import block

TALL = 6.4
THRIFTY = False
kit.RAMPS['cliff_rock'] = [(15,16,32),(31,30,51),(50,51,75),
                           (76,77,102),(104,104,127),(148,144,159)]
RAMP = 'cliff_rock|stones_olive'


def build(m):
    for i in range(11):
        pillar(m,(i-5)*1.73,m.rng.uniform(1.32,1.78),m.rng.uniform(2.45,2.84),2.36,m.rng.uniform(5.05,5.49),
               m.rng.uniform(-.6,.63),RAMP,True)
    for x,h in [(-7.7,1.41),(-2.35,1.12),(.92,2.3),(6.82,.86)]:
        block(m,x,.44,2.87,1.83,h,RAMP,.88,.61,light=-.55)
    finish(m,TALL,721/240)
