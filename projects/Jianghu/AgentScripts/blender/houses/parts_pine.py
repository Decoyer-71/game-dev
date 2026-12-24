"""굽은 노송. 세 나무의 좌표는 원화의 열, 행, 줄기에서 뒤로 간 칸 수."""
import math

import numpy as np

import kit

TALL = 4.6
kit.RAMPS['pine_bark'] = [(27, 15, 15), (60, 34, 24), (102, 58, 34),
                          (150, 89, 49), (192, 128, 73), (225, 169, 104)]
kit.RAMPS['pine_leaf'] = [(3, 23, 20), (9, 53, 41), (22, 81, 49),
                          (66, 114, 46), (112, 151, 53), (163, 188, 73)]


def unit(v):
    return v / np.linalg.norm(v)


def bark(base):
    def paint(rng, h, w):
        # 긴 갈라짐 옆에 볕을 받은 가는 능선을 낸다.
        y, x = np.indices((h, w))
        vein = (x + np.rint(kit.smooth(rng, h, w, 8) * 3)) % 6
        grain = kit.smooth(rng, h, w, 3)
        tone = base + (grain - .5) * 2 + (vein == 1) * .8
        tone[(vein == 0) & (grain < .68)] -= 1.8
        return tone
    return paint


def leaves(base, pine, rim=False):
    def paint(rng, h, w):
        y, x = np.indices((h, w))
        # 솔잎은 비스듬한 빗살, 참잎은 밝은 끝이 달린 작은 무리로 칠한다.
        patch = kit.smooth(rng, h, w, 5)
        grain = kit.smooth(rng, h, w, 2)
        if pine:
            grain = grain[y, (x + y // 2) % w] * .55 + rng.random((h, w)) * .45
        tone = base + (patch - .5) * 2.6 + (grain - .5) * 2
        tone += (grain > .57) & (np.roll(grain, 1, 0) < .57)
        if rim:
            tone[-1] = 0
        return tone
    return paint


class Tree:
    def __init__(self, m, height, tall, wood='pine_bark'):
        self.m, self.height, self.scale, self.wood = m, height, tall / height, wood
        self.first = len(m.faces)

    def point(self, x, row, z):
        return np.array((x, kit.up(self.height - row, z), z)) * self.scale

    def finish(self, width):
        faces = self.m.faces[self.first:]
        points = np.array([p for corners, *_ in faces for p in corners])
        offset = ((points[:, 0].min() + points[:, 0].max()) / 2, 0, points[:, 2].min())
        # 도면의 폭과 높이에 맞춘다. 높이는 게임의 눈(위에서 비스듬히)에 보이는 값으로 잰다.
        seen = points[:, 1] * kit.COS + points[:, 2] * kit.SIN
        vertical = self.height * self.scale / np.ptp(seen)
        scale = (width * self.scale / np.ptp(points[:, 0]), vertical, vertical)
        for corners, normals, sheet, _ in faces:
            for p, n in zip(corners, normals):
                p -= offset
                p *= scale
                n[:] = unit(n / scale)
            a, b, c, d = corners
            h, w = [(np.linalg.norm(u) + np.linalg.norm(v)) * kit.DENSITY / 2
                    for u, v in ((b - a, c - d), (d - a, c - b))]
            self.m.sheets[sheet] = (max(1, round(h)), max(1, round(w)), *self.m.sheets[sheet][2:])

    def limb(self, path, sides=4, root=False):
        centers = [self.point(x, y, z) for x, y, z, r in path]
        directions = [unit(b - a) for a, b in zip(centers, centers[1:])]
        for j, (center, (_, row, _, radius)) in enumerate(zip(centers, path)):
            axis = unit(directions[max(0, j - 1)] + directions[min(j, len(directions) - 1)])
            if root:
                axis = np.array((0, 1, 0))
            u = unit(np.cross(axis, (0, 0, 1)))
            v = np.cross(axis, u)
            ring = []
            for k in range(sides):
                a = math.tau * (k + .5) / sides
                p = center + radius * self.scale * (math.cos(a) * u + math.sin(a) * v)
                p[1] = 0 if row == self.height else max(0, p[1])
                ring.append(p)
            if j:
                for k in range(sides):
                    quad = [prev[k-1], ring[k-1], ring[k], prev[k]]
                    n = unit(np.mean(quad, axis=0) - (center + centers[j-1]) / 2)
                    light = np.dot(n, (-.75, .65, -.38))
                    self.m.quad(quad, n, self.wood, bark(1.7 + 2.1 * light))
            prev = ring

    def roots(self, x, radius):
        for dx, dz in [(-1.65, -.45), (-.5, -1.28), (.72, -.95), (1.6, -.28)]:
            self.limb([(x + dx * radius * .16, self.height - radius * .96, 0, radius * .42),
                       (x + dx * radius * .52, self.height - radius * (.31 + dz * .27), dz * radius * .55, radius * .38),
                       (x + dx * radius, self.height - dz * radius * kit.SIN, dz * radius, .7)], 3, True)

    def crown(self, x, row, z, width, height, light=0, pine=True):
        m, rng = self.m, self.m.rng
        ramp = 'pine_leaf' if pine else 'tree_oak_leaf'
        center = self.point(x, row, z)
        count = 6
        depth = min(width * .86, height * (1.45 if pine else 1.1))
        rise = np.array((0, self.scale * height, 0))
        peak = center + rise * 1.02 - (width * self.scale * .14, 0, 0)
        bottom = center - rise * .84
        edge, shoulder = [], []
        phase = rng.uniform(0, .65)
        for i in range(count):
            a = phase + math.tau * i / count
            ray = np.array((width * (1.07 if pine else 1) * math.cos(a), 0, depth * math.sin(a))) * self.scale
            edge.append(center + ray * rng.uniform(.87, 1.07) + rise * rng.uniform(-.34, .04))
            shoulder.append(center + ray * rng.uniform(.61, .88) + rise * rng.uniform(.32, .81))
        for i in range(count):
            a, b = edge[i-1], edge[i]
            c, d = shoulder[i-1], shoulder[i]
            outward = unit((a + b) / 2 - center)
            sun = light - .65 * outward[0] - (.92 if pine else .54)
            m.quad([a, c, d, b], outward + (0, .38, 0), ramp, leaves(2.55 + sun, pine, True))
            if i % 2:
                m.quad([c, peak, shoulder[(i+1) % count], d], outward * .45 + (0, 1, 0),
                       ramp, leaves(3.68 + sun, pine))
            m.quad([bottom, a, b, bottom], outward - (0, 1, 0), ramp, leaves(1.12 + light, pine, True))
            # 가장자리에서 두 갈래로 벌어지는 잎 다발
            for t in (.27, .72) if pine or i % 2 else (.45,):
                foot = a + (b - a) * t
                top = c + (d - c) * t
                spread = (b - a) * (.14 if pine else .19)
                tip = foot + outward * self.scale * rng.uniform(3, 8) + rise * rng.uniform(-.45, .33)
                m.quad([tip, foot - spread, top, foot + spread + rise * .13], outward + (0, .4, 0),
                       ramp, leaves(2.2 + sun, pine, True))


def build(m):
    tree = Tree(m, 250, TALL)
    tree.limb([(130,250,0,27), (132,222,2,17), (157,191,5,18), (153,176,4,16),
               (122,148,-3,16), (132,128,-2,13), (164,103,5,10), (161,85,7,8),
               (119,58,3,5), (130,26,0,3)], 6)
    tree.roots(130, 25)
    for path in [
        [(148,172,3,7),(183,182,2,5),(209,168,-7,3),(239,174,-4,1)],
        [(137,161,0,7),(94,184,-3,5),(55,170,-6,2)],
        [(124,143,-2,6),(90,122,1,5),(58,135,2,3),(30,121,0,2)],
        [(87,123,1,4),(99,99,5,2)],
        [(162,108,5,6),(193,120,6,4),(222,104,0,2)],
        [(151,79,6,4),(167,59,2,3),(195,53,0,1)],
        [(128,60,4,4),(97,70,2,3),(71,51,-2,2)],
        [(121,59,3,4),(148,40,5,2),(157,29,9,1)]]:
        tree.limb(path)
    for pad in [(140,20,10,50,18), (107,34,-8,50,16), (80,54,0,47,13),
                (190,54,3,42,15), (97,99,9,43,17), (46,118,-8,46,15),
                (226,102,1,45,18), (199,153,10,43,15), (234,165,-8,35,12),
                (72,161,5,31,12), (46,175,-9,30,10)]:
        tree.crown(*pad)
    tree.finish(275)
