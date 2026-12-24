"""물방울이 쌓인 석순 세 촉."""
import math
import numpy as np
import kit
from houses.rock import facet, crown, finish, chip

TALL = 1.8
THRIFTY = False
kit.RAMPS['stalagmite_spar'] = [(19,24,36),(38,49,67),(61,81,98),
                                (97,125,136),(150,174,171),(222,218,191)]


def flow(base):
    def paint(rng,h,w):
        y,x = np.indices((h,w))
        vein = kit.smooth(rng,h,w,4)
        tone = base + vein + rng.random((1,w))*.9 - .9
        tone[(y + (vein*3).astype(int))%11 == 0] += .65
        tone[:,0] += .85
        tone[:,-1] -= 1.25
        return tone
    return paint


def build(m):
    ramp = 'stalagmite_spar'
    chip(m,0,.45,0,.25,1.68,.97,ramp,0)
    for x,z,r,h,tilt in [(-.17,.54,.44,1.78,-.07),(.4,.44,.34,1.15,.09),
                         (-.47,.22,.26,.83,-.065)]:
        prev = None
        for t,f in [(.05,1),(.27,.68),(.62,.47),(.94,.18),(1,.072)]:
            ring = []
            for i in range(6):
                a = math.tau*i/6-.27
                d = r*f*m.rng.uniform(.83,1.13)
                ring.append((x+t*tilt+d*math.sin(a),h*(t+f*m.rng.uniform(-.04,.04)),
                             z-d*math.cos(a)))
            if prev:
                for i in range(-1,5):
                    facet(m,[prev[i],ring[i],ring[i+1],prev[i+1]],ramp,
                          flow([2,1,1,2,3,3.5][i]+t-.45))
            prev = ring
        crown(m,ring,ramp,kit.flat(5))
    finish(m,TALL,.96)
