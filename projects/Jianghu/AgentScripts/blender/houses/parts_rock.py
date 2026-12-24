"""개울가의 이끼 바위와 돌붙이들의 공통 깎기."""
import numpy as np

import kit

TALL = 1.2
THRIFTY = False

kit.RAMPS['rock_shale'] = [(26, 29, 32), (47, 59, 64), (72, 81, 86),
                           (116, 114, 110), (165, 151, 137), (194, 176, 155)]
kit.RAMPS['rock_moss'] = [(23, 39, 29), (46, 68, 33), (78, 104, 35),
                          (114, 135, 35), (151, 164, 42), (188, 194, 77)]


def grain(base, moss=0, crack=False, rim=False, cliff=False):
    def paint(rng, h, w):
        fine = kit.smooth(rng, h, w, 3)
        fleck = rng.random((h, w))
        cloud = kit.smooth(rng, h, w, 10)
        y, x = np.mgrid[:h, :w]
        tone = base + (cloud - .5) * 1.4 + (fine - .5) * .9 + (fleck - .5) * .5
        if cliff:
            # 직벽을 타고 길게 쪼개진 돌결
            col = (x + y * .05 + cloud * 4).astype(int)
            tone += (rng.random(w + h + 6)[col // 3] - .5) * 1.35
            tone += np.where(x < 2, .75, np.where(x >= w - 2, -.8, 0))
        if moss:
            patch = cloud * .64 + fine * .36 + (fleck - .5) * .21
            on = patch > 1 - moss
            light = on & ~np.roll(on, 1, 0)
            tone = np.where(on, 10 + np.clip(base - 1.1 + (patch - .5) * 3 + light, 1, 5),
                            tone - np.roll(on, 1, 0))
        if crack and min(w, h) >= 6:
            for start in range(0, h, 47):
                length = min(h - start, rng.integers(14, 52))
                t = np.arange(length)
                line = rng.uniform(.25, .75) * w + np.interp(t, [0, length*.35, length*.48, length],
                                                            [0, -length*.17, length*.04, -length*.24])
                col = (line + rng.uniform(-.55, .55, length)).astype(int)
                keep = (col > 0) & (col < w - 1)
                i, j = start + t[keep], col[keep]
                tone[i, j + 1] = min(base + 1, 5)
                tone[i, j] = 0 if not cliff else 1
        if rim:
            tone[-1] = 0
            if w >= 5:
                tone[:, -1] = 0
        return tone
    return paint


def facet(m, points, ramp, paint):
    a, b, c, d = np.array(points)
    m.quad(points, np.cross(c - a, d - b), ramp, paint)


def crown(m, ring, ramp, paint):
    # 앞뒤의 꼭짓점을 잇고 한 장의 결을 나눠 붙인다.
    p = np.array(ring)
    uv = p[:, [0, 2]]
    size = np.ptp(uv, axis=0)
    uv = (uv - uv.min(axis=0)) / size
    sheet = m.sheet(*size, ramp, paint)
    for i in range(len(ring) // 2 - 1):
        ids = [i, -1-i, -2-i, i+1]
        a, b, c, d = p[ids]
        m.quad(p[ids], np.cross(c - a, d - b), ramp, paint, sheet, uv[ids])


def chip(m, x, z, bottom, height, width, depth, ramp, moss=.35, lean=0, light=0, slab=False):
    outline = [(-1, -.16), (-.62, -.88), (.18, -1), (.86, -.66),
               (1, .20), (.51, .91), (-.35, 1), (-.92, .63)]
    rings = []
    for level, scale in [(0, .84), (.48, 1), (.96, .77 if slab else .72)]:
        ring = []
        for u, v in outline:
            f = scale * m.rng.uniform(.94, 1.05)
            if slab and lean < 0:
                u, v = -u, -v
            y = level + (m.rng.uniform(-.04, .04) if level else 0)
            ring.append((x + width * .5 * u * f + lean * y, bottom + height * y,
                         z + depth * .5 * v * f))
        rings.append(ring)
    for k, (low, high) in enumerate(zip(rings, rings[1:])):
        for i in range(-1, 7):
            base = (3.15 if k else 1.4) + light - .35 * (i if not slab else 0)
            facet(m, [low[i], high[i], high[i+1], low[i+1]], ramp,
                  grain(base, moss * .6 if k else 0, i == 1 and (k or slab), not k))
    crown(m, rings[-1], ramp, grain(4.35 + light, moss, True))


def finish(m, tall, ratio):
    # 지면과 앞끝을 원점에 놓고 31도에서 보이는 폭과 높이를 맞춘다.
    points = np.vstack([f[0] for f in m.faces])
    low, high = points.min(0), points.max(0)
    origin = np.array([(low[0] + high[0]) / 2, low[1], low[2]])
    seen = (points - origin) @ [0, kit.COS, kit.SIN]
    scale = np.array([tall * ratio / (high[0] - low[0]), tall / np.ptp(seen), tall / np.ptp(seen)])
    for index, (h, w, ramp, brush) in enumerate(m.sheets):
        m.sheets[index] = (max(1, round(h * scale[1])), max(1, round(w * scale[0])), ramp, brush)
    for corners, normals, _, _ in m.faces:
        for p, n in zip(corners, normals):
            p[:] = (p - origin) * scale
            n /= scale
            n /= np.linalg.norm(n)


def build(m):
    ramp = 'rock_shale|rock_moss'
    rings = [
        [(-.68, 0, .39), (-.48, 0, .09), (-.08, 0, 0), (.48, 0, .04),
         (.68, 0, .31), (.59, 0, .85), (.1, 0, 1.05), (-.55, 0, .88)],
        [(-.74, .27, .36), (-.53, .39, .1), (-.11, .25, .03), (.43, .4, .09),
         (.72, .27, .38), (.63, .46, .83), (.17, .52, 1.1), (-.53, .37, .97)],
        [(-.54, .56, .49), (-.48, .66, .28), (-.13, .57, .18), (.46, .76, .39),
         (.56, .65, .62), (.32, .78, .9), (.09, .76, 1.02), (-.45, .69, .83)]]
    for k, (low, high) in enumerate(zip(rings, rings[1:])):
        for i in range(-1, 7):
            facet(m, [low[i], high[i], high[i+1], low[i+1]], ramp,
                  grain((3.3 if k else 2) - i*.48, .57 if i == 0 else .18, i == 2, True))
    crown(m, rings[-1], ramp, grain(4.2, .39, True))
    chip(m, .4, .13, .006, .31, .56, .26, ramp, .19)
    chip(m, -.55, .19, .004, .4, .35, .34, ramp, .69)
    finish(m, TALL, 59 / 48)


def block(m, x, z, width, depth, height, ramp, moss=0, lean=0, bottom=0, light=0):
    # 넓은 윗면 아래로 한 번 꺾어 깎는다.
    rings = []
    for y, size in [(0,.96),(.48,1),(1,.72)]:
        ring = []
        for u,v in [(-1,-.19),(-.53,-.96),(.45,-.88),(1,-.24),(.65,.86),(-.57,.94)]:
            f = size*m.rng.uniform(.84,1.1)
            ring.append((x+width*u*f/2+lean*y, bottom+height*y*m.rng.uniform(.88,1.08),
                         z+depth*v*f/2))
        rings.append(ring)
    for k,(low,high) in enumerate(zip(rings,rings[1:])):
        for i in range(-1,5):
            base = [3.6,2.9,1.65,1.4,2,2.8][i] + light - (1-k)*1.25
            facet(m,[low[i],high[i],high[i+1],low[i+1]],ramp,
                  grain(base,moss*.36*k,k and i==1,not k))
    crown(m,rings[-1],ramp,grain(4.1+light,moss,True))
