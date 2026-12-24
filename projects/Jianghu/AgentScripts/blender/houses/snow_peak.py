"""비탈을 가로지르는 눈띠와 날 선 설봉."""
import numpy as np

import kit
from houses.rock import facet, finish, grain
from houses.snow_rock import ICE, powder

TALL = 8
THRIFTY = False
kit.RAMPS['snow_peak_slate'] = [(12,18,35),(35,44,66),(55,67,91),
                                (82,97,126),(123,138,166),(161,175,196)]


def summit(shade):
    def paint(rng,h,w):
        y,x = np.indices((h,w))
        snow = kit.smooth(rng,h,w,8)*.34+kit.smooth(rng,h,w,3)*.09
        edge = .32+snow+.22*x/w
        stone = grain(shade,0,False,True,True)(rng,h,w)
        return np.where(y/h<edge,10+np.clip(4.9-(y/h>edge-.13)*1.6,0,5),stone)
    return paint


def peak(m,foot,tip,z,w,h,slope):
    # 왼쪽 골짜기부터 능선을 넘어 반대편 골짜기까지 다섯 면
    rings = []
    for k,(y,size) in enumerate([(0,1),(.55,.64),(.69,.53),(1,.009)]):
        ring = []
        for i,(u,v) in enumerate([(-.55,.12),(-.37,-.11),(-.29,-.36),(.03,-.52),(.36,-.21),(.52,.11)]):
            lift = y
            if k in (1,2):
                lift += slope*u + m.rng.uniform(-.044,.044)
            ring.append(((foot+(tip-foot)*lift+u*w*size)/54,
                         h*lift/54,(z+v*w*size*(.41 if h>110 else .21))/54))
        rings.append(ring)
    for k,(low,high) in enumerate(zip(rings,rings[1:])):
        for i,shade in enumerate((2.8,3.45,4.18,2.31,1.38)):
            facet(m,[low[i],high[i],high[i+1],low[i+1]],ICE if k==1 else 'snow_peak_slate|snow_rock_ice',
                  powder(4.96-.19*i,True) if k==1 else
                  summit(shade) if k==2 else grain(shade,0,i==2,True,True))


def build(m):
    for spec in [(311,372,126,328,425,.25),(181,223,119,164,254,.33),
                 (447,445,122,133,247,-.36),(325,411,75,354,320,.21),
                 (108,137,59,127,164,.25),(489,505,73,138,145,-.38),
                 (351,375,37,181,157,.33),(240,297,28,212,105,.18),
                 (100,119,20,187,81,.32),(486,465,23,232,99,-.35)]:
        peak(m,*spec)
    finish(m,TALL,635/432)
