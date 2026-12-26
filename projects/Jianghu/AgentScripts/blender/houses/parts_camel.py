"""무릎을 접고 쉬는 쌍봉낙타. 왼쪽을 본다."""
import numpy as np

import kit
from houses.parts_west import RUG, bale, fur, oval, roll, rug, sack, tube


def couched(m, hide, load, low=False):
    z = .62
    coat, mane = fur(3.1), fur(2.3, True)
    # 몸통과 두 봉
    tube(m, [(-1.0, .54, z, .10), (-.90, .54, z, .24), (-.66, .52, z, .38), (-.2, .52, z, .46), (.4, .52, z, .46), (.80, .52, z, .38), (1.02, .52, z, .24), (1.10, .52, z, .06)], hide, coat, 14, .92)
    for x, lean in ((-.42, -.05), (.46, .06)):
        # 등에서 솟아 끝이 한쪽으로 기우는 봉 — 밑동이 넓어야 얹은 단지처럼 보이지 않는다
        tube(m, [(x, .62, z, .44), (x + lean * .1, .84, z, .37), (x + lean * .4, 1.04, z, .27), (x + lean, 1.20, z, .17), (x + lean * 1.8, 1.29, z, .06)], hide, fur(2.7), 14, .92)
        m.log((x + lean * 1.6, 1.31, z), (x + lean * 3, 1.20, z - .10), .05, hide, mane, 6, False, .2)
    # 접은 다리 — 앞다리는 무릎을 앞으로, 뒷다리는 넓적다리를 세워 접는다
    for dz, tone in ((-.36, 3.0), (.34, 1.6)):
        tube(m, [(-.50, .44, z + dz * .8, .17), (-.90, .16, z + dz, .115), (-1.02, .12, z + dz, .11)], hide, fur(tone), 10)
        tube(m, [(-1.02, .10, z + dz, .09), (-.60, .08, z + dz * 1.08, .075), (-.36, .07, z + dz * 1.08, .085)], hide, fur(tone - .5), 8)
        oval(m, -1.02, .12, z + dz, .11, .11, .10, hide, fur(tone), 10)
        oval(m, -.34, .07, z + dz * 1.08, .11, .07, .10, hide, fur(tone - .8), 10)
        oval(m, .22, .07, z + dz * 1.12, .12, .07, .11, hide, fur(tone - .8), 10)
        oval(m, .74, .36, z + dz * .92, .33, .36, .17, hide, fur(tone))
        tube(m, [(.98, .20, z + dz * 1.05, .11), (.60, .09, z + dz * 1.12, .085), (.26, .07, z + dz * 1.12, .095)], hide, fur(tone - .4), 8)
    # 목과 머리
    if low:
        neck = [(-.45, .60, z, .30), (-.86, .56, z, .27), (-1.16, .44, z - .02, .19), (-1.44, .46, z - .05, .15), (-1.60, .66, z - .07, .125)]
        head = np.array((-1.66, .74, z - .08))
    else:
        neck = [(-.45, .60, z, .31), (-.86, .58, z, .28), (-1.18, .56, z, .20), (-1.40, .80, z - .02, .155), (-1.46, 1.14, z - .04, .13), (-1.48, 1.34, z - .04, .125)]
        head = np.array((-1.54, 1.42, z - .05))
    tube(m, neck, hide, coat, 12)
    for t in np.linspace(.36, .92, 12):                          # 목 아래의 긴 털
        i = t * (len(neck) - 1)
        a, b = np.array(neck[int(i)]), np.array(neck[min(len(neck) - 1, int(i) + 1)])
        p = a + (b - a) * (i % 1)
        way = (b - a)[:3] / np.linalg.norm((b - a)[:3])
        under = np.array((-abs(way[1]) - .1, -abs(way[0]) - .35, 0))
        q = p[:3] + under / np.linalg.norm(under) * p[3] * .9
        m.log(q, q + (.01, -.12, 0), .05, hide, mane, 6, False, .2)
    x, y, zz = head
    tube(m, [(x + .18, y + .02, zz, .11), (x + .05, y + .04, zz, .145), (x - .14, y - .01, zz, .118), (x - .31, y - .06, zz, .108), (x - .41, y - .08, zz, .06)], hide, fur(3.3), 10, .85)
    oval(m, x + .10, y + .14, zz, .12, .08, .10, hide, mane, 8)                       # 정수리 털
    for s in (-1, 1):
        m.log((x + .14, y + .08, zz + s * .07), (x + .20, y + .17, zz + s * .13), .032, hide, kit.flat(1.6), 5, False, .4)
    m.block((x - .06, y + .055, zz - .128), (.055, .035, .02), ramp='night', paint=kit.flat(0))
    m.block((x - .03, y + .078, zz - .132), (.10, .018, .02), lean=-8, ramp=hide, paint=kit.flat(1))
    m.block((x - .34, y - .045, zz - .098), (.03, .02, .02), ramp='night', paint=kit.flat(1))
    m.block((x - .27, y - .105, zz - .104), (.17, .014, .02), lean=6, ramp='night', paint=kit.flat(1.6))
    # 굴레와 꼬리
    for at in (-.20, .02):
        m.log((x + at, y - .015 + .02 * (at > 0), zz), (x + at + .025, y - .015 + .02 * (at > 0), zz), .144 if at > 0 else .122, 'red', kit.flat(3), 10, False)
    m.log((x - .19, y + .015, zz - .122), (x + .03, y + .02, zz - .134), .014, 'red', kit.flat(3.4), 4, False)
    m.coin((x - .19, y - .01, zz - .130), (0, 0, -1), .028, 'gold', kit.flat(4), 8)
    tube(m, [(1.02, .72, z, .05), (1.16, .52, z - .08, .035), (1.18, .28, z - .12, .03)], hide, mane, 6)
    oval(m, 1.18, .24, z - .12, .05, .10, .05, hide, fur(1.2, True), 6)
    if not load:
        return
    # 길마 — 두 봉 사이에 덮은 양탄자, 양옆의 자루, 위에 얹은 말이
    def cloth(u, v):
        a = (v - .5) * 2.9
        return -.02 + (u - .5) * (.60 + .05 * abs(a)), .54 + .50 * np.cos(a), z - .52 * np.sin(-a) * 1.0
    m.drape(cloth, 4, 12, .62, 1.5, RUG, rug(14), False)
    for k in range(9):
        px = -.30 + k * .07
        m.log((px, .62, .10), (px, .52, .095), .018, 'gold', kit.flat(3 + k % 2), 4, False, .5)
    bale(m, -.26, .52, .12, .27, .25, .16, 'sand')
    bale(m, .30, .50, .12, .27, .26, .16, 'old')
    roll(m, -.36, .36, 1.12, z - .13, .12)
    roll(m, -.30, .40, 1.11, z + .14, .11, 'indigo|red|paper|gold')
    roll(m, -.26, .30, 1.31, z, .11, 'jade|door|paper|gold')
