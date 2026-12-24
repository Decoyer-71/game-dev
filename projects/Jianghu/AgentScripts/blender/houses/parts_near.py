"""이야기 무대의 맨 앞(z -5)에 어둡게 걸리는 것들 — 가지 · 기둥 · 발 · 휘장.

옛 2D 그림(Stage/Sets/<무대>/front.png)의 자리에 그대로 들어가야 해서, 그 그림의 칸으로 자리를 적는다.
  · 키(tall)와 띄움(lift)은 set.txt 의 「높이」와 「y」 다. ⚠ PaintedSet.KeepNear 가 앞쪽 층의 y 를 매 프레임 0 으로 되돌리므로
    띄움을 모양에 구워 넣는다. 코드가 y 를 지키게 되면 lift 를 0 으로 바꾸고 다시 짓는다 — 둘 다 하면 두 배로 뜬다.
  · 카메라에 바짝 붙어 도트가 크게 보인다. 그래서 FINE 배로 크게 짓고 그만큼 줄여 세운다.
"""
import math

import numpy as np

import flora
import kit

FINE = 1.6
DUSK = (0.36, 0.36, 0.46)         # 앞가림은 눈길을 뺏지 않아야 한다. 무대의 등불과 해를 그대로 받으므로 물감에서 미리 가라앉힌다


class Near:
    def __init__(self, g, wide, tall, lift):
        self.g, self.m, self.unit = g, g.model, tall * FINE / 200
        self.wide, self.lift = wide, lift * FINE

    def at(self, u, v, z=0.0):
        """그림의 칸(왼쪽 위가 0, 0)이 서는 자리. z 도 칸으로 센다."""
        return np.array(((u - self.wide / 2) * self.unit, self.lift + (200 - v) * self.unit, z * self.unit))

    def limb(self, path, mat='mat_barkdark', budget=300, **look):
        """path 는 (칸 u, 칸 v, z, 반지름 칸)."""
        self.g.limb([(*self.at(u, v, z), r * self.unit) for u, v, z, r in path], mat, budget=budget, **{'knots': 0.16, 'flare': 0.0, **look})

    def twigs(self, u, v, way, length, thick, depth, mat='mat_barkdark', z=0, **look):
        flora.twigs(self.g, self.at(u, v, z), way, length * self.unit, thick * self.unit, depth, mat, **look)

    def leaf(self, u, v, name, tall, z=0, roll=0.0, shade=0, look=(0, 0.6, -0.8), face=(0, 0.15, -1), **more):
        self.g.leaf(self.at(u, v, z), name, tall * self.unit, look, shade=shade, face=face, roll=roll, **more)

    def clump(self, u, v, wide, high, name, tall, count):
        """잎 덩이 하나."""
        self.g.crown(self.at(u, v), (wide * self.unit, high * self.unit, wide * 0.6 * self.unit), name, count, tall * self.unit, spread=0.4, low=-0.6)

    def rod(self, path, r, ramp, paint=None, sides=8):
        """굽은 줄이나 대. path 는 (u, v, z)."""
        spots = [self.at(*p) for p in path]
        for a, b in zip(spots, spots[1:]):
            self.m.log(a, b, r * self.unit, ramp, paint or kit.flat(3), sides, True)

    def ball(self, u, v, r, ramp, z=0, flat=1.0, paint=None):
        x, y, z = self.at(u, v, z)
        self.m.ball(x, y, z, r * self.unit, ramp, paint or kit.lacquer, 8, flat)

    def box(self, u0, u1, v0, v1, z0, z1, ramp, paint=kit.beam, skip=''):
        a, b = self.at(u0, v1, z0), self.at(u1, v0, z1)
        self.m.box(a[0], b[0], a[1], b[1], a[2], b[2], ramp, paint, skip)

    def turn(self, u, rings, ramp, paint, z=0, sides=16):
        """세워 돌린 것. rings 는 (칸 v, 반지름 칸) — 아래에서 위로."""
        x, _, deep = self.at(u, 0, z)
        self.m.lathe(x, deep, [(self.at(0, v)[1], r * self.unit) for v, r in rings], ramp, paint, sides)

    def coil(self, u, v, r, thick, ramp, z=0, slope=0.0, steps=20):
        """기둥을 감은 밧줄 한 바퀴."""
        ring = [(u + r * math.sin(a), v + slope * math.sin(a), z - r * math.cos(a)) for a in np.linspace(0, 2 * math.pi, steps + 1)]
        for k, (p, q) in enumerate(zip(ring, ring[1:])):
            self.m.log(self.at(*p), self.at(*q), thick * self.unit, ramp, kit.flat(2.4 + k % 2 * 1.2), 6, False)

    def tassel(self, u, v, long, ramp='gold', z=0):
        self.ball(u, v, 4, ramp, z)
        self.turn(u, [(v + long, 5.5), (v + 8, 4), (v + 3, 2)], ramp, kit.folds(6), z, 10)

    def blossom(self, u, v, r, z, ramp='red', heart='gold'):
        """다섯 잎 매화. 잎은 살짝 오목한 얇은 조각이고 가장자리가 어둡다."""
        spin = self.g.rng.uniform(0, 1.2)

        def petal(rng, h, w):
            y, x = np.mgrid[0:h, 0:w]
            far = np.hypot((x + 0.5) / w - 0.5, (y + 0.5) / h - 0.5) * 2
            return 4.6 - 2.6 * far ** 3 - 1.6 * np.clip(0.45 - (y + 0.5) / h, 0, 1)

        for k in range(5):
            a, size = spin + k * 2 * math.pi / 5, r * 0.56
            way, side = np.array((math.sin(a), -math.cos(a))), np.array((math.cos(a), math.sin(a)))
            sheet = self.m.sheet(size * 2 * self.unit, size * 2 * self.unit, ramp, petal)
            rim = []
            for t in np.arange(8) * math.pi / 4:
                x, y = math.sin(t), math.cos(t)
                spot = np.array((u, v)) + way * (r * 0.60 + y * size) + side * x * size * 1.04
                rim.append((self.at(*spot, z - size * 0.22 * (y + 1)), (0.5 + x * 0.5, 0.5 + y * 0.5)))
            middle = (self.at(*(np.array((u, v)) + way * r * 0.60), z), (0.5, 0.5))
            for i in range(0, 8, 2):
                four = [middle, rim[i], rim[i + 1], rim[(i + 2) % 8]]
                self.m.quad([p for p, _ in four], (way[0] * 0.3, 0.2, -1), ramp, petal, sheet, [t for _, t in four])
        self.ball(u, v, r * 0.22, heart, z - r * 0.12)
