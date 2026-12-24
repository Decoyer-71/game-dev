"""구름머리 비석과 석조물 공통 도구."""
from pathlib import Path

import numpy as np

import kit
from houses.parts_rock import finish

TALL = 2.2
kit.RAMPS['stele_sand'] = [(42, 26, 32), (89, 69, 61), (133, 112, 94),
                           (171, 150, 126), (209, 187, 157), (242, 222, 194)]
kit.RAMPS['stele_blue'] = [(16, 16, 37), (43, 49, 71), (75, 86, 111),
                           (112, 124, 148), (148, 161, 183), (195, 205, 219)]


def pattern(name, ramps):
    # 원화의 새김을 돌 표면에 옮긴다. 빈 곳은 바탕 돌색으로 메운다.
    path = Path(__file__).resolve().parents[3] / 'Assets/Resources/Stage/Fields' / (name + '.png')
    try:
        import bpy
    except ImportError:
        from PIL import Image
        pixels = np.asarray(Image.open(path).convert('RGBA'), float)
    else:
        image = bpy.data.images.load(str(path), check_existing=False)
        image.colorspace_settings.name = 'Non-Color'
        pixels = np.array(image.pixels[:]).reshape(image.size[1], image.size[0], 4)[::-1] * 255
        bpy.data.images.remove(image)
    palette = np.vstack([kit.RAMPS[r] for r in ramps.split('|')])
    near = ((pixels[:, :, None, :3] - palette)**2).sum(-1).argmin(-1)
    return np.where(pixels[:, :, 3] < 128, 2, near // 6 * 10 + near % 6)


class Carver:
    """원화의 왼쪽, 윗줄, 앞면에서 잰 깊이 순으로 단면을 잡는다."""
    def __init__(self, m, name, tall, ramp='stele_blue'):
        self.m, self.tall, self.ramp = m, tall, ramp
        self.tones = pattern(name, ramp)
        self.h, self.w = self.tones.shape
        self.unit = tall / self.h

    def point(self, x, row, depth):
        return np.array([x, kit.up(self.h-row, depth), depth]) * self.unit

    def face(self, points, normal, carved=True):
        def paint(rng, h, w):
            # 각 면의 실제 길이에 맞춘 도트 격자에서 원화의 위치를 찾는다.
            u = (np.arange(w)+.5)/w
            v = (np.arange(h)[:, None]+.5)/h
            def coord(i):
                a, b, c, d = (p[i] for p in points)
                return ((a*(1-u)+d*u)*v + (b*(1-u)+c*u)*(1-v)).astype(int)
            return self.tones[coord(1).clip(0, self.h-1), coord(0).clip(0, self.w-1)]
        self.m.quad([self.point(*p) for p in points], normal,
                    self.ramp if carved else self.ramp.split('|')[0],
                    paint if carved else kit.cracked(2.5, 1))

    def cut(self, rows, depth, bevel=.24, crown=True):
        # 각 줄은 (위에서 잰 줄, 왼쪽, 오른쪽, 앞깊이). 양 귀를 모따기한다.
        last = None
        for row, left, right, z in rows:
            b = (right-left)*bevel
            d = depth * (.43 if bevel > .15 else .21)
            ring = [(left,row-depth*.515,z+depth), (left,row-d*.515,z+d),
                    (left+b,row,z), (right-b,row,z), (right,row-d*.515,z+d),
                    (right,row-depth*.515,z+depth)]
            if last is None and crown:
                a, l, p, q, r, f = ring
                self.face([l,a,f,r], (0,1,0))
                self.face([p,l,r,q], (0,1,-.12))
            if last:
                for i, n in enumerate([(-1,0,0),(-.72,0,-.7),(0,0,-1),(.72,0,-.7),(1,0,0)]):
                    pts = [ring[i],last[i],last[i+1],ring[i+1]]
                    xyz = [self.point(*p) for p in pts]
                    out = np.cross(xyz[1]-xyz[0], xyz[3]-xyz[0])
                    if out @ n < 0:
                        out *= -1
                    self.face(pts, out if np.linalg.norm(out) > 1e-8 else n, 0 < i < 4)
            last = ring

    def oval(self, x, row, rx, ry, z, depth):
        self.cut([(row-ry*.65,x-rx*.42,x+rx*.42,z+depth*.27),
                  (row,x-rx,x+rx,z), (row+ry,x-rx*.55,x+rx*.55,z+depth*.23)], depth, .31)

    def done(self):
        finish(self.m, self.tall, self.w/self.h)


def monument(m, name, tall, ramp):
    c = Carver(m, name, tall, ramp)
    c.cut([(84,2,53,0),(92,0,55,0)], 20, .08)
    c.cut([(74,6,49,2),(85,6,49,2)], 16, .06)
    c.cut([(70,4,51,1),(76,3,52,1)], 18, .08)
    c.cut([(20,7,48,5),(72,7,48,5)], 11, .12)
    c.cut([(7,24,31,4),(14,10,45,4),(21,8,47,4)], 11)
    for x in (14,41):
        c.oval(x,16,9,8,2,10)
    c.oval(27.5,10,8,8,1,9)
    c.done()


def build(m):
    monument(m, 'stele', TALL, 'stele_sand|old')
