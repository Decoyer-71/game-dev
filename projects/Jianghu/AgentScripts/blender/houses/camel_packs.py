"""낙타에서 부린 짐 — 밧줄로 묶은 자루와 말아 둔 양탄자."""
import kit
from houses.parts_west import RUG, bale, roll, sack

TALL = 1.2
THRIFTY = False


def build(m):
    for x, y, z, w, h, d, ramp in ((-.62, .26, .42, .42, .27, .30, 'sand'), (.20, .28, .46, .44, .29, .32, 'old'), (.92, .24, .44, .34, .25, .28, 'sand'), (-.22, .70, .54, .42, .24, .28, 'old')):
        bale(m, x, y, z, w, h, d, ramp)
    roll(m, .10, 1.06, .66, .52, .13)
    roll(m, -.70, .24, 1.02, .56, .12, 'indigo|door|paper|gold')
    sack(m, -1.18, 0, .34, .22, .62)
    m.lathe(1.38, .24, [(0, .13), (.12, .17), (.26, .13), (.34, .06), (.42, .08)], 'log', kit.pole, 9)
