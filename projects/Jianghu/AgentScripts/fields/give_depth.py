"""마을에 세우는 그림에 깊이를 준다 → Resources/Stage/Shapes/<그림>.bytes

python AgentScripts/fields/give_depth.py [그림 이름...]   (projects/Jianghu 에서)

그림은 정면 한 장뿐이다. 판으로 세우면 옆에서 볼 때 종이처럼 보인다. 그래서 그림을 접고 부풀린다.
- 집   처마에서 접는다. 벽은 서고 지붕은 뒤로 눕고, 옆벽과 옆지붕이 붙는다 (HOUSES)
- 덩이 바위 · 덤불 · 나무처럼 둥근 것은 가운데를 앞으로 부풀리고 뒷장을 한 겹 더 둔다
- 켜   울타리 · 기둥 · 비석처럼 얇은 것은 같은 그림을 여러 겹 겹쳐 두께를 만든다 (SLABS)
- 탑   네모난 탑은 줄마다 너비만큼 깊다 (TOWERS)
어느 것이든 **정면에서 보면 원래 그림과 똑같다.** 깊이로 물러난 만큼 높이를 고쳐서 카메라가 내려다보는 각도를 상쇄한다.

파일: 점 수 · 삼각형 수(int32) 뒤에 점마다 x y z u v nx ny nz(float32), 삼각형마다 번호 셋(int32). 그림 높이가 1 이다.
"""
import glob
import math
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = 'Assets/Resources/Stage/'
PITCH = math.radians(31)                # FieldStage.Pitch 와 같아야 한다
SIN, COS = math.sin(PITCH), math.cos(PITCH)

# 아래에서 위로 (끝나는 높이, 종류[, 시작 깊이]). w 벽 · r 지붕 · f 평평한 윗면 · p 켜로 두께를 주는 뚫린 곳. 여러 묶음이면 (왼쪽, 오른쪽, 띠들)
HOUSES = {
    'armory': [(.56, 'w'), (.92, 'r'), (1, 'w')],
    'chiefhouse': [(.44, 'w'), (.95, 'r'), (1, 'w')],
    'citygate': [(.42, 'w'), (.53, 'w', .12), (.66, 'r'), (.77, 'w'), (.95, 'r'), (1, 'w')],
    'dorm': [(.44, 'w'), (.93, 'r'), (1, 'w')],
    'fisher': [(.50, 'w'), (.93, 'r'), (1, 'w')],
    'greenshop': [(.49, 'w'), (.95, 'r'), (1, 'w')],
    'redshop': [(.47, 'w'), (.95, 'r'), (1, 'w')],
    'house': [(.56, 'w'), (.94, 'r'), (1, 'w')],
    'hut': [(.40, 'w'), (.93, 'r'), (1, 'w')],
    'inn': [(.31, 'w'), (.41, 'r'), (.66, 'w'), (.95, 'r'), (1, 'w')],
    'mainhall': [(.20, 'w'), (.47, 'w', .07), (.61, 'r'), (.70, 'w'), (.92, 'r'), (1, 'w')],
    'nunnery': [(.50, 'w'), (.93, 'r'), (1, 'w')],
    'restaurant': [(.28, 'w'), (.38, 'r'), (.53, 'w'), (.62, 'r'), (.79, 'w'), (.95, 'r'), (1, 'w')],
    'shrine': [(.48, 'w'), (.94, 'r'), (1, 'w')],
    'silkshop': [(.43, 'w'), (.53, 'r'), (.65, 'w'), (.93, 'r'), (1, 'w')],
    'strawhut': [(.50, 'w'), (.91, 'r'), (1, 'w')],
    'thatch': [(.43, 'w'), (.89, 'r'), (1, 'w')],
    'tilehouse': [(.47, 'w'), (.93, 'r'), (1, 'w')],
    'tavern': [(.52, 'w'), (.93, 'r'), (1, 'w')],
    'taohall': [(.21, 'w'), (.47, 'w', .07), (.61, 'r'), (.69, 'w'), (.89, 'r'), (1, 'w')],
    'taohouse': [(.50, 'w'), (.93, 'r'), (1, 'w')],
    'templegate': [(.67, 'w'), (.93, 'r'), (1, 'w')],
    'templewall': [(.70, 'w'), (.97, 'r'), (1, 'w')],
    'wall': [(.60, 'w'), (.96, 'r'), (1, 'w')],
    'warehouse': [(.48, 'w'), (.93, 'r'), (1, 'w')],
    'smallshrine': [(.68, 'w'), (.90, 'r'), (1, 'w')],
    'board': [(.66, 'p'), (.95, 'r'), (1, 'w')],
    'pavilion': [(.48, 'p'), (.90, 'r'), (1, 'w')],
    'taopavilion': [(.55, 'p'), (.86, 'r'), (1, 'w')],
    'taogate': [(.79, 'p'), (.93, 'r'), (1, 'w')],
    'citywall': [(.79, 'w'), (1, 'w', .3)],
    'tombgate': [(.60, 'w'), (.70, 'r'), (.80, 'r'), (.97, 'r'), (1, 'w')],
    'arena': [(.165, 'w'), (1, 'f')],
    'altar': [(.60, 'w'), (1, 'f')],
    'goban': [(.60, 'w'), (.95, 'f'), (1, 'w')],
    'smithy': [(0, .62, [(.47, 'w'), (.76, 'r'), (1, 'w')]), (.62, .79, [(.47, 'w'), (.70, 'r'), (1, 'w')]), (.79, 1, [(.47, 'w'), (.76, 'r'), (1, 'w')])],
    'smalltile': [(0, .67, [(.52, 'w'), (.92, 'r'), (1, 'w')]), (.67, 1, [(.44, 'w'), (.62, 'r'), (1, 'w')])],
    'paifang': [(0, .30, [(.55, 'p'), (.72, 'r'), (1, 'w')]), (.30, .70, [(.72, 'p'), (.93, 'r'), (1, 'w')]), (.70, 1, [(.55, 'p'), (.72, 'r'), (1, 'w')])],
    'hqgate': [(0, .24, [(.49, 'w'), (.65, 'r'), (.90, 'r', -.06), (1, 'w')]), (.24, .76, [(.65, 'w'), (.90, 'r'), (1, 'w')]), (.76, 1, [(.49, 'w'), (.65, 'r'), (.90, 'r', -.06), (1, 'w')])],
}
SHOPS = {'greenshop', 'redshop'}                                   # 귀퉁이 기둥이 튀어나와 있어 옆면을 안으로 들인다
ROW = {'citywall', 'templewall', 'wall', 'citygate'}           # 옆으로 이어 세우는 것 — 옆면이 필요 없다
SLABS = {'lamp': .05, 'fence': .06, 'railing': .10, 'chainrail': .12, 'palisade': .10, 'fortgate': .12, 'laundry': .04, 'dummy': .16, 'stele': .14, 'echostele': .16, 'steles': .14,
         'stonewall': .30, 'totem': .12, 'turtle': .16, 'campfire': .10, 'fishing': .03, 'cargo': .30, 'chest': .5, 'chest_open': .5,
         'bamboo': .16, 'deadtree': .08, 'crowtree': .08}
TOWERS = {'pagoda': .9, 'stupa': .9, 'belltower': .75, 'watchtower': .7}
DOMES = {'tree_oak': .30, 'tree_cherry': .28, 'pine': .24, 'pine_big': .20, 'pine_small': .24, 'plum_pink': .24, 'plum_white': .24, 'mound_big': .5, 'mound_small': .5,
         'cave': .45, 'rock': .45, 'boulder': .45, 'bush': .40, 'flowerbush': .40, 'dugout': .4, 'well': .45, 'rockpeak': .25, 'cliff': .25, 'cliffwall': .18, 'boat1': .22, 'boat2': .3, 'boat3': .3}
FLAT = {'logbridge', 'veg', 'dugsoil', 'dog', 'cat', 'hen', 'rabbit', 'deer', 'horse', 'buffalo', 'crow'}


class Shape:
    def __init__(self, picture):
        self.art = np.array(Image.open(picture).convert('RGBA')).astype(np.float32) / 255
        self.alpha = self.art[..., 3] > 0.5
        self.high, self.wide = self.alpha.shape
        self.half = self.wide / self.high / 2
        self.points, self.tris = [], []

    # x 는 왼쪽 0 ~ 오른쪽 1, s 는 그림의 높이 0 ~ 1
    def at(self, x, s, z):
        return ((x * 2 - 1) * self.half, (s - z * SIN) / COS, z)

    def quad(self, corners, uvs, normal):
        """corners 는 둘레를 따라 넷."""
        first = len(self.points)
        n = np.array(normal, float)
        n /= np.linalg.norm(n)
        for (x, y, z), (u, v) in zip(corners, uvs):
            self.points.append((x, y, z, u, v, n[0], n[1], n[2]))
        a, b, c = (np.array(corners[i], float) for i in (0, 1, 2))
        facing = np.dot(np.cross(b - a, c - a), n)
        if abs(facing) < 1e-12:
            a, b, c = (np.array(corners[i], float) for i in (0, 2, 3))
            facing = np.dot(np.cross(b - a, c - a), n)
        self.tris += [(first, first + 1, first + 2), (first, first + 2, first + 3)] if facing >= 0 else [(first, first + 2, first + 1), (first, first + 3, first + 2)]

    def edges(self, low, high, left=0.0, right=1.0):
        """그 높이 띠에서 그림이 차지하는 왼쪽 끝과 오른쪽 끝. 튀어나온 장식에 끌려가지 않게 가운데값을 쓴다."""
        rows = self.alpha[int(self.high * (1 - high)):max(int(self.high * (1 - high)) + 1, int(self.high * (1 - low)))]
        ends = [(np.argmax(r), self.wide - np.argmax(r[::-1])) for r in rows if r.any()]
        if not ends:
            return left, right
        return max(left, float(np.median([e[0] for e in ends])) / self.wide), min(right, float(np.median([e[1] for e in ends])) / self.wide)

    # ─────────────── 집 ───────────────

    def house(self, name, plan):
        groups = plan if isinstance(plan[0][-1], list) else [(0.0, 1.0, plan)]
        tilt = math.tan(math.radians(30))
        laid, ridge = [], 0.0
        for left, right, bands in groups:
            low, z, over, rows = 0.0, 0.0, 0.0, []
            for band in bands:
                high, kind = band[0], band[1]
                if len(band) > 2:
                    z = band[2]
                if kind == 'f':
                    rows.append((low, high, 'f', z, z + (high - low) / SIN))
                    ridge, z = max(ridge, z + (high - low) / SIN / 2), z + (high - low) / SIN
                elif kind == 'r':
                    run = (high - low) / (SIN + tilt * COS)
                    over = min(0.07, run * 0.3)
                    start = z - over if len(band) < 3 else z
                    rows.append((low, high, 'r', start, start + run))
                    z = start + run
                else:
                    rows.append((low, high, kind, z, z))
                low = high
            if not any(r[2] == 'f' for r in rows):
                ridge = max(ridge, z)
            laid.append((left, right, rows))
        for left, right, rows in laid:
            for i, (low, high, kind, near, far) in enumerate(rows):
                top = i == len(rows) - 1
                if kind == 'p':
                    thick = 0.05 if self.half > 0.5 else 0.08
                    for k in range(5):
                        z = max(0.0, ridge - thick) + (k - 2) / 4 * thick if name == 'board' else k / 4 * thick
                        self.band(left, right, low, high + (0.01 if k else 0), z, z)
                    continue
                self.band(left, right, low, high, near, far)
                if kind == 'w' and not top and rows[i + 1][2] == 'r':      # 처마 밑 — 벽을 지붕 속까지 올려 틈을 막는다
                    a, b = self.at(left, high, near), self.at(right, high, near)
                    v = high - 0.012
                    self.quad([a, (a[0], a[1] + 0.09, a[2]), (b[0], b[1] + 0.09, b[2]), b], [(left, v), (left, v), (right, v), (right, v)], (0, 0.1, -1))
                if name in ROW or kind == 'f' or (top and name != 'arena') or kind == 'p' or (kind == 'w' and low >= rows[-1][0]):
                    continue
                self.flanks(left, right, low, high, kind, near, far, ridge, 0.035 if name in SHOPS else 0.012)

    def band(self, left, right, low, high, near, far):
        a, b, c, d = self.at(left, low, near), self.at(left, high, far), self.at(right, high, far), self.at(right, low, near)
        rise, run = b[1] - a[1], far - near
        self.quad([a, b, c, d], [(left, low), (left, high), (right, high), (right, low)], (0, 0.12 + max(run, 0), -max(rise, 0.0)) if run > 0 else (0, 0.15, -1))

    def flanks(self, left, right, low, high, kind, near, far, ridge, tuck):
        """옆면. 그림의 가장자리 띠를 거울처럼 두 번 붙인다 — 앞 모서리 기둥이 뒤 모서리에도 선다."""
        steps = 5 if kind == 'r' else 1
        for side in (0, 1):
            if (side == 0 and left > 0) or (side == 1 and right < 1):
                continue
            for k in range(steps):
                s0, s1 = low + (high - low) * k / steps, low + (high - low) * (k + 1) / steps
                z0, z1 = near + (far - near) * k / steps, near + (far - near) * (k + 1) / steps
                span = 0.03 if kind == 'r' else 0
                e0, e1 = (self.edges(max(low, s0 - span), s0 + span + 0.01), self.edges(s1 - span - 0.01, min(high, s1 + span))) if kind == 'r' else (self.edges(low, high),) * 2
                inset = tuck if side == 0 else -tuck
                x0, x1 = e0[side] + inset, e1[side] + inset
                strip = min(0.26, max(0.06, (ridge - z0) / (2 * self.half))) if kind == 'w' else 0.10
                inner = strip if side == 0 else -strip
                for a, b, flip in ((0.0, 0.5, False), (0.5, 1.0, True)):
                    def deep(z, t):
                        return z + (2 * ridge - 2 * z) * t
                    p = [self.at(x0, s0, z0), self.at(x1, s1, z1)]
                    q0 = [(p[0][0], p[0][1], deep(z0, a)), (p[1][0], p[1][1], deep(z1, a)), (p[1][0], p[1][1], deep(z1, b)), (p[0][0], p[0][1], deep(z0, b))]
                    ua, ub = (0.0, 1.0) if not flip else (1.0, 0.0)
                    uv = [(x0 + inner * ua, s0), (x1 + inner * ua, s1), (x1 + inner * ub, s1), (x0 + inner * ub, s0)]
                    lean = abs(x1 - x0) * 2 * self.half
                    out = -1 if side == 0 else 1
                    self.quad(q0, uv, (out, 0.1 + (lean / max(0.02, p[1][1] - p[0][1]) if kind == 'r' else 0), -0.05))

    # ─────────────── 켜 · 탑 · 덩이 ───────────────

    def slab(self, thick):
        layers = max(3, min(9, int(thick * self.high / 5)))
        for k in range(layers):
            z = thick * k / (layers - 1)
            y = 0.0
            half = self.half
            # 뒤로 갈수록 뒷장이 바닥에서 뜨지 않게 그대로 물러난다
            self.quad([(-half, y, z), (-half, 1 / COS, z), (half, 1 / COS, z), (half, y, z)], [(0, 0), (0, 1), (1, 1), (1, 0)], (0, 0.3, -1))

    def tower(self, square):
        rows = 48
        widths = np.array([(lambda e: (e[1] - e[0]) * self.half)(self.edges(i / rows, (i + 1) / rows)) for i in range(rows)])
        base = widths[:4].max()
        front = (base - widths) * square
        # 위로 가며 한꺼번에 물러나면 면이 뒤집힌다 — 한 줄에 물러날 수 있는 만큼만
        most = 0.8 / rows / SIN
        for i in range(1, rows):
            front[i] = min(front[i], front[i - 1] + most)
        middle = base * square
        for i in range(rows):
            s0, s1 = i / rows, (i + 1) / rows
            z0, z1 = front[max(0, i - 1)] if i else front[0], front[i]
            z0 = min(z0, z1) if z1 < z0 else z0
            a, b = self.at(0, s0, z0), self.at(0, s1, z1)
            self.band(0, 1, s0, s1, z0, z1)
            left, right = self.edges(s0, s1)
            for side, x in ((0, left + 0.02), (1, right - 0.02)):
                out, px = (-1, 1)[side], (x * 2 - 1) * self.half
                inner = 0.45 if side == 0 else -0.45
                self.quad([(px, a[1], z0), (px, b[1], z1), (px, b[1], 2 * middle - z1), (px, a[1], 2 * middle - z0)],
                          [(x, s0), (x, s1), (x + inner, s1), (x + inner, s0)], (out, 0.2, -0.1))

    def dome(self, swell):
        cells = 14
        across = max(4, int(round(cells * min(2.5, self.half * 2))))
        solid = ndimage.binary_closing(np.pad(self.alpha, 12), iterations=6)[12:-12, 12:-12] | self.alpha
        padded = np.pad(solid, 1)
        padded[-1] = padded[-2]                              # 바닥은 가장자리가 아니다
        far = ndimage.distance_transform_edt(padded)[1:-1, 1:-1] / self.high
        reach = min(0.28, max(0.06, float(far.max())))
        t = np.clip(far / reach, 0, 1)
        bulge = np.sqrt(1 - (1 - t) ** 2)
        light = ndimage.gaussian_filter(np.where(self.alpha, self.art[..., :3].mean(-1), 0), self.high * 0.03) / np.maximum(0.2, ndimage.gaussian_filter(self.alpha.astype(np.float32), self.high * 0.03))
        clump = (light - light[self.alpha].mean()) * bulge * 0.5
        rows = np.linspace(0, 1, self.high)[:, None]          # 위가 0
        settle = np.clip((1 - rows) / 0.10, 0, 1)               # 바닥에 닿는 곳은 나오지 않는다
        depth = -ndimage.gaussian_filter((bulge + clump) * settle * swell * reach / 0.28, self.high * 0.02)

        def look(x, s):
            return float(depth[min(self.high - 1, int((1 - s) * (self.high - 1))), min(self.wide - 1, int(x * (self.wide - 1)))])
        grid = [[self.at(i / across, j / cells, look(i / across, j / cells)) for i in range(across + 1)] for j in range(cells + 1)]
        first = len(self.points)
        for j in range(cells + 1):
            for i in range(across + 1):
                l, r, d, u = grid[j][max(0, i - 1)], grid[j][min(across, i + 1)], grid[max(0, j - 1)][i], grid[min(cells, j + 1)][i]
                n = np.cross(np.subtract(u, d), np.subtract(r, l))
                n = n / (np.linalg.norm(n) + 1e-9) + np.array((0, 0.45, 0))
                n /= np.linalg.norm(n)
                p = grid[j][i]
                self.points.append((p[0], p[1], p[2], i / across, j / cells, n[0], n[1], n[2]))
        for j in range(cells):
            for i in range(across):
                a = first + j * (across + 1) + i
                box = self.alpha[int(self.high * (1 - (j + 1) / cells)):int(self.high * (1 - j / cells)) + 1, int(self.wide * i / across):int(self.wide * (i + 1) / across) + 1]
                if box.any():
                    b, c, d = a + across + 1, a + across + 2, a + 1
                    self.tris += [(a, b, c), (a, c, d)]
        for back in (0.35, 0.7):                             # 뒷장 — 잎 사이로 안쪽이 보이고 옆에서 봐도 얇지 않다
            z = swell * 0.5 * back
            self.quad([(-self.half * 0.97, 0, z), (-self.half * 0.97, 0.98 / COS, z), (self.half * 0.97, 0.98 / COS, z), (self.half * 0.97, 0, z)],
                      [(0, 0), (0, 1), (1, 1), (1, 0)], (0, 0.2, -1))

    def save(self, target):
        points, tris = np.array(self.points, '<f4'), np.array(self.tris, '<i4')
        with open(target, 'wb') as f:
            f.write(np.array([len(points), len(tris)], '<i4').tobytes() + points.tobytes() + tris.tobytes())
        return len(points), len(tris)


def main(only):
    os.makedirs(ROOT + 'Shapes', exist_ok=True)
    total = 0
    for picture in sorted(glob.glob(ROOT + 'Fields/*.png')):
        name = os.path.basename(picture)[:-4]
        if name in FLAT or (only and name not in only) or os.path.exists(ROOT + 'Models/' + name + '.png'):      # 블렌더로 지은 것은 건드리지 않는다
            continue
        shape = Shape(picture)
        if name in HOUSES:
            shape.house(name, HOUSES[name])
        elif name in SLABS:
            shape.slab(SLABS[name])
        elif name in TOWERS:
            shape.tower(TOWERS[name])
        else:
            shape.dome(DOMES.get(name, 0.22))
        count = shape.save(ROOT + 'Shapes/' + name + '.bytes')
        total += 1
        print(name, *count)
    print('모양', total)


if __name__ == '__main__':
    main(sys.argv[1:])
