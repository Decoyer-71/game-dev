"""깎고 쌓은 것이 아니라 자란 것 — 바위 · 눈 · 나무 · 풀. 블렌더 안에서 돈다. 부르는 쪽은 build.py.

houses/<이름>.py 에 grow(g) 가 있으면 이 길로 짓는다(상자로 짓는 것은 build(m), 둘 다 있으면 합친다).
  g.rock(...)   평면으로 여러 번 쳐 낸 덩어리에 재질 그림을 입힌다. snow 를 주면 위를 보는 곳에 눈이 쌓인다
  g.limb(...)   휘어진 줄기와 가지
  g.leaf(...)   잎뭉치 그림 한 장을 세운 판. crown · tier 가 수십 장을 겹쳐 수관을 만든다
자리는 미터, x 오른쪽 · y 위 · z 화면 안쪽. 도트는 1m 에 48칸이다. 재질과 잎은 cook_grown.py 가 묶은 grown.npz 에서 온다.
"""
import math
import os

import bpy
import numpy as np

import kit

ART = dict(np.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'grown.npz')))
DENSITY = kit.DENSITY
UP = np.array((0.0, 1.0, 0.0))
EYE = np.array((0.0, kit.SIN, -kit.COS))                         # 물건에서 눈을 보는 쪽


def unit(v):
    v = np.asarray(v, float)
    return v / max(np.linalg.norm(v), 1e-9)


class Noise:
    """3차원 값 결. 같은 자리는 언제나 같은 값이라 판이 갈라져도 무늬가 이어진다."""
    def __init__(self, rng):
        self.table = rng.random((32, 32, 32))

    def __call__(self, p, cell):
        q = np.asarray(p, float) / cell
        i = np.floor(q).astype(int)
        f = q - i
        f = f * f * (3 - 2 * f)
        out = 0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1):
                    k = (i + (a, b, c)) % 32
                    out = out + self.table[k[..., 0], k[..., 1], k[..., 2]] * np.abs(1 - a - f[..., 0]) * np.abs(1 - b - f[..., 1]) * np.abs(1 - c - f[..., 2])
        return out


def ball(cuts=4):
    """점과 세모. 구를 고르게 나눈 것."""
    mesh = bpy.data.meshes.new('ball')
    import bmesh
    b = bmesh.new()
    bmesh.ops.create_icosphere(b, subdivisions=cuts, radius=1)
    b.to_mesh(mesh)
    b.free()
    p = np.array([v.co[:] for v in mesh.vertices])
    t = np.array([f.vertices[:] for f in mesh.polygons])
    bpy.data.meshes.remove(mesh)
    return p, t


def thin(p, t, budget):
    """세모의 수를 줄인다. 모난 곳은 남고 평평한 곳이 먼저 준다."""
    if len(t) <= budget:
        return p, t
    mesh = bpy.data.meshes.new('thin')
    mesh.from_pydata([tuple(v) for v in p], [], [tuple(int(k) for k in f) for f in t])
    body = bpy.data.objects.new('thin', mesh)
    bpy.context.collection.objects.link(body)
    mod = body.modifiers.new('less', 'DECIMATE')
    mod.ratio = budget / len(t)
    done = body.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    done.calc_loop_triangles()
    q = np.array([v.co[:] for v in done.vertices])
    s = np.array([f.vertices[:] for f in done.loop_triangles])
    bpy.data.objects.remove(body)
    return q, s


def normals_of(p, t):
    n = np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]])
    out = np.zeros_like(p)
    for k in range(3):
        np.add.at(out, t[:, k], n)
    return out / np.maximum(np.linalg.norm(out, axis=1), 1e-9)[:, None]


def swell_of(p, t, n):
    """볼록한 곳은 +, 우묵한 곳은 -. 바위의 모서리가 닳아 밝고 틈이 어두운 까닭이다."""
    total, count = np.zeros(len(p)), np.zeros(len(p))
    for a, b in ((0, 1), (1, 2), (2, 0), (1, 0), (2, 1), (0, 2)):
        d = p[t[:, a]] - p[t[:, b]]
        np.add.at(total, t[:, a], (d * n[t[:, a]]).sum(1) / np.maximum(np.linalg.norm(d, axis=1), 1e-9))
        np.add.at(count, t[:, a], 1)
    return total / np.maximum(count, 1)


class Grown:
    def __init__(self, seed=7):
        self.rng = np.random.default_rng(seed)
        self.noise = Noise(self.rng)
        self.bodies = []           # (점, 세모, 칠하는 말)
        self.cards = []            # (네 귀, 법선, 잎 이름, 밝기 단, 뒤집기)
        self.model = kit.Model(seed)

    # ─────────────── 덩어리 ───────────────

    def rock(self, at, size, mat='mat_rock', cuts=16, rough=0.05, budget=420, snow=0.0, moss=0.0, layers=0.0, lean=(0, 0), turn=None, seed=None, tint=1.0, flat=0.0, square=0.0, sink=0.42):
        """at 밑면 가운데, size (가로, 높이, 깊이). layers 는 켜켜이 쌓인 결의 깊이(m), flat 은 윗면을 자르는 높이(0~1, 0 이면 안 자른다).
        square 는 네모진 정도(벼랑), sink 는 땅에 묻힌 깊이 — 안 묻으면 밑이 둥글어 떠 보인다."""
        rng = self.rng if seed is None else np.random.default_rng(seed)
        p, t = ball(4)
        if square:
            p = np.sign(p) * np.abs(p) ** (1 - square)
            p /= np.abs(p).max(0)
        for _ in range(cuts):                                    # 평면으로 쳐 낸다
            way = unit(rng.normal(size=3) * (1, 0.75, 1))
            deep = rng.uniform(0.62, 0.86)
            over = np.maximum(p @ way - deep, 0)
            p = p - over[:, None] * way * 0.93
        if flat:
            p[:, 1] = np.minimum(p[:, 1], flat * 2 - 1)
        p = p / np.abs(p).max(0)
        p[:, 1] = np.maximum(p[:, 1], -1 + sink * 2 * 0.72) if sink else p[:, 1]
        p[:, 1] = (p[:, 1] - p[:, 1].min()) / np.ptp(p[:, 1]) * 2 - 1
        half = np.array(size, float) / 2
        a = rng.uniform(-0.6, 0.6) if turn is None else turn
        p[:, [0, 2]] = p[:, [0, 2]] @ np.array(((math.cos(a), -math.sin(a)), (math.sin(a), math.cos(a))))
        p[:, [0, 2]] /= np.abs(p[:, [0, 2]]).max(0)
        p = p * half + (0, half[1], 0)
        low = p[:, 1] / max(size[1], 1e-6)
        p[:, 0] += lean[0] * low
        p[:, 2] += lean[1] * low
        n = normals_of(p, t)
        where = p + np.array(at)
        p = p + n * ((self.noise(where + 7, 0.42) - 0.5) * rough * 2.4 + (self.noise(where + 3, 0.16) - 0.5) * rough)[:, None]
        if layers:
            step = np.floor(where[:, 1] / 0.24 + self.noise(where, 0.9) * 1.6)
            jut = np.modf(np.sin(step * 12.9898) * 43758.5453)[0]
            p[:, [0, 2]] += n[:, [0, 2]] * (np.abs(jut)[:, None] - 0.5) * layers * 2
        p[:, 1] = np.maximum(p[:, 1], 0)
        self.solid(p + np.array(at, float), t, budget, mat=mat, snow=snow, moss=moss, tint=tint)

    def drift(self, at, size, budget=300, mat='mat_snow', rough=0.03, seed=None, tint=1.0):
        """바람에 쌓인 눈더미나 봉분. 모나지 않고 둥글다."""
        rng = self.rng if seed is None else np.random.default_rng(seed)
        p, t = ball(4)
        keep = p[:, 1] > -0.18
        t = t[keep[t].all(1)]
        p[:, 1] = np.maximum(p[:, 1], 0) ** 1.25
        half = np.array((size[0] / 2, size[1], size[2] / 2))
        p = p * half
        p[:, 0] += rng.uniform(-0.12, 0.12) * size[0] * p[:, 1] / size[1]
        where = p + np.array(at)
        p[:, 1] += ((self.noise(where, 0.5) - 0.5) * rough * 5 + (self.noise(where, 0.2) - 0.5) * rough) * np.minimum(p[:, 1] / size[1] * 4, 1)
        used, t = np.unique(t, return_inverse=True)
        self.solid(p[used] + np.array(at, float), t.reshape(-1, 3), budget, mat=mat, tint=tint)

    def limb(self, path, mat='mat_bark', sides=8, budget=500, knots=0.10, snow=0.0, flare=0.0, tint=1.0, blunt=False):
        """path 는 (x, y, z, 반지름) 의 줄. flare 는 뿌리목이 퍼지는 정도."""
        path = np.array(path, float)
        steps = max(4, int(np.linalg.norm(np.diff(path[:, :3], axis=0), axis=1).sum() / 0.12))
        at = np.linspace(0, len(path) - 1, steps)
        spine = np.stack([np.interp(at, range(len(path)), path[:, k]) for k in range(4)], 1)
        for _ in range(3):
            spine[1:-1, :3] = spine[1:-1, :3] * 0.5 + (spine[:-2, :3] + spine[2:, :3]) * 0.25
        rings, side = [], sides * 2
        for i, (x, y, z, r) in enumerate(spine):
            way = unit(spine[min(i + 1, steps - 1), :3] - spine[max(i - 1, 0), :3])
            a = unit(np.cross(way, (0, 0, 1) if abs(way[2]) < 0.9 else (1, 0, 0)))
            b = np.cross(way, a)
            turn = np.arange(side) / side * 2 * math.pi
            ring = np.array((x, y, z)) + (np.cos(turn)[:, None] * a + np.sin(turn)[:, None] * b) * r
            ribs = 1 + knots * (self.noise(np.stack([np.cos(turn) * 2, np.full(side, y * 0.6), np.sin(turn) * 2], 1) + 5, 0.55) - 0.5) * 3
            low = i / steps
            if flare and low < 0.35:
                ribs = ribs + flare * (1 - low / 0.35) ** 2 * (0.45 + 0.55 * np.cos(turn * 5 + x * 9))
            rings.append(np.array((x, y, z)) + (ring - (x, y, z)) * ribs[:, None])
        p = np.concatenate(rings + [spine[-1:, :3] + unit(spine[-1, :3] - spine[-2, :3]) * spine[-1, 3] * (0.02 if blunt else 0.6)])
        t = []
        for i in range(steps - 1):
            for k in range(side):
                a, b = i * side + k, i * side + (k + 1) % side
                t += [(a, a + side, b), (b, a + side, b + side)]
        t += [((steps - 1) * side + k, len(p) - 1, (steps - 1) * side + (k + 1) % side) for k in range(side)]
        t = np.array(t)
        n = np.cross(p[t[0, 1]] - p[t[0, 0]], p[t[0, 2]] - p[t[0, 0]])
        if n @ (p[t[0]].mean(0) - spine[0, :3]) < 0:
            t = t[:, ::-1]
        p[:, 1] = np.maximum(p[:, 1], 0)
        self.solid(p, t, budget, mat=mat, snow=snow, tint=tint, upright=True)

    def solid(self, p, t, budget=400, **look):
        """제 손으로 만든 점과 세모. look 은 mat · snow · moss · tint."""
        p, t = thin(np.asarray(p, float), np.asarray(t), budget)
        self.bodies.append([p, t, look])

    # ─────────────── 잎 ───────────────

    def leaf(self, at, name, tall, look=None, which=None, shade=0, flip=None, face=None, roll=0.0, foot=False):
        """잎뭉치 한 장. at 은 가운데(foot 이면 발밑), tall 은 높이(m), face 는 판이 보는 쪽, look 은 빛을 받는 법선. shade 0 밝음 ~ 2 어두움."""
        kinds = [k for k in ART if k.startswith(name + '/')]
        if not kinds:
            raise KeyError('잎 그림이 없다 — ' + name)
        kind = kinds[(self.rng.integers(len(kinds)) if which is None else which) % len(kinds)]
        h, w = ART[kind].shape[:2]
        face = unit(EYE if face is None else face)
        right = unit(np.cross(face, UP) * -1) if abs(face[1]) < 0.98 else np.array((1.0, 0, 0))
        up = np.cross(right, face) * -1
        up = up if up[1] >= 0 or abs(face[1]) > 0.98 else -up
        c, s = math.cos(roll), math.sin(roll)
        right, up = right * c + up * s, up * c - right * s
        half = tall * w / h / 2
        at = np.array(at, float)
        base = at if foot else at - up * tall / 2
        corners = [base - right * half, base - right * half + up * tall, base + right * half + up * tall, base + right * half]
        self.cards.append((np.array(corners), unit(face * 0.4 + UP * 0.6 if look is None else look), kind, shade, self.rng.random() < 0.5 if flip is None else flip))

    def crown(self, at, size, name, count, tall, spread=0.45, low=-0.35):
        """둥근 수관. 앞과 위와 옆에 뭉치를 겹쳐 놓고, 아래와 안쪽은 어둡게 둔다."""
        at, half = np.array(at, float), np.array(size, float) / 2
        spots = []
        for i in range(count * 3):                               # 고르게 도는 소용돌이
            y = 1 - 2 * (i + 0.5) / (count * 3)
            r, a = math.sqrt(max(0, 1 - y * y)), i * 2.399963
            d = np.array((math.cos(a) * r, y, math.sin(a) * r))
            if y >= low and d[2] < 0.35:
                spots.append(d)
        self.rng.shuffle(spots)
        for d in spots[:count]:
            d = d * self.rng.uniform(0.82, 1.0)
            shade = 0 if d[1] > 0.30 else 1 if d[1] > -0.05 else 2
            self.leaf(at + d * half, name, tall * self.rng.uniform(0.8, 1.2), unit(d + (0, 0.35, -0.25)), shade=shade, face=unit(EYE + d * spread), roll=self.rng.uniform(-0.25, 0.25))
        for _ in range(max(3, count // 4)):                      # 속을 메우는 어두운 뭉치
            d = self.rng.uniform(-0.55, 0.55, 3)
            self.leaf(at + d * half + (0, -0.12 * size[1], 0.1), name, tall * 1.25, (0, 0.6, -0.8), shade=2)

    def tier(self, at, reach, name, tall, count=9, droop=0.25, clump=None):
        """바늘잎나무의 한 층. 줄기에서 사방으로 처지는 가지들. clump 를 주면 앞쪽은 그 뭉치로 덮는다."""
        x, y, z = at
        for i in range(count):
            a = (i + self.rng.uniform(-0.25, 0.25)) / count * 2 * math.pi
            d = np.array((math.cos(a), 0, math.sin(a)))
            if d[2] > 0.75:
                continue
            side = abs(d[0]) > 0.62
            if side:                                              # 옆으로 뻗는 가지 — 그림의 뿌리가 줄기 쪽에 온다
                kinds = [k for k in ART if k.startswith(name + '/')]
                h, w = ART[kinds[0]].shape[:2]
                wide = reach * self.rng.uniform(0.92, 1.12)
                self.leaf((x + d[0] * wide * 0.52, y - droop * 0.5, z + d[2] * reach * 0.4), name, wide * h / w, unit(d + (0, 0.7, -0.5)), flip=d[0] < 0, shade=1 if d[2] > 0.1 else 0,
                          roll=-np.sign(d[0]) * self.rng.uniform(0, droop))
            else:
                self.leaf((x + d[0] * reach * 0.6, y - droop * 0.6, z + d[2] * reach * 0.62), clump or name, tall * self.rng.uniform(0.85, 1.1), unit(d + (0, 0.8, 0)), shade=0 if d[2] < 0 else 2)

    def tuft(self, spots, name, tall, vary=0.2):
        """발밑에서 솟는 풀. spots 는 (x, z) 의 줄."""
        for x, z in spots:
            self.leaf((x, 0, z), name, tall * self.rng.uniform(1 - vary, 1 + vary), (0, 0.8, -0.6), face=(self.rng.uniform(-0.25, 0.25), 0.12, -1), foot=True)


# ─────────────── 펴고 칠하기 ───────────────

def sample(mat, u, v):
    """재질 그림을 거울처럼 이어 붙여 읽는다. u · v 는 도트."""
    art = ART[mat]
    h, w = art.shape[:2]
    x, y = np.floor(u).astype(int) % (2 * w), np.floor(v).astype(int) % (2 * h)
    return art[np.where(y < h, y, 2 * h - 1 - y), np.where(x < w, x, 2 * w - 1 - x)].astype(np.float32)


SHADE = np.array((0.52, 0.52, 0.70), np.float32)                  # 어두운 단은 푸르게 가라앉는다


def dim(color, tone, steps=5):
    """tone 0(어두움) ~ 1(본디 색) ~ 1.25(밝음). 단으로 끊는다."""
    t = np.round(np.clip(tone, 0, 1.25) * steps) / steps
    return color * (SHADE * (1 - np.minimum(t, 1)[..., None]) + np.minimum(t, 1)[..., None]) * np.maximum(t, 1)[..., None]


def charts_of(p, t):
    """세모를 눈에 보이는 세 방향(앞 · 옆 · 위)으로 나눠 이어진 조각끼리 묶는다. 뒤와 밑은 버린다."""
    n = np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]])
    big = np.linalg.norm(n, axis=1) > 1e-10
    t, n = t[big], n[big] / np.linalg.norm(n[big], axis=1)[:, None]
    keep = (n[:, 2] < 0.72) & (n[:, 1] > -0.6)
    t, n = t[keep], n[keep]
    score = np.stack([np.abs(n[:, 2]), np.abs(n[:, 0]) * 0.92, np.abs(n[:, 1]) * 0.96], 1)
    kind = score.argmax(1) * 2 + (np.stack([n[:, 2], n[:, 0], n[:, 1]], 1)[np.arange(len(n)), score.argmax(1)] > 0)
    edges = {}
    for i, f in enumerate(t):
        for a, b in ((0, 1), (1, 2), (2, 0)):
            edges.setdefault((min(f[a], f[b]), max(f[a], f[b])), []).append(i)
    near = [[] for _ in t]
    for pair in edges.values():
        if len(pair) == 2:
            near[pair[0]].append(pair[1])
            near[pair[1]].append(pair[0])
    for _ in range(3):                                            # 외톨이 세모는 이웃을 따른다
        for i, around in enumerate(near):
            same = [kind[k] for k in around]
            if len(same) >= 2 and same.count(kind[i]) == 0 and len(set(same)) < len(same):
                kind[i] = max(set(same), key=same.count)
    groups, seen = [], np.zeros(len(t), bool)
    for i in range(len(t)):
        if seen[i]:
            continue
        seen[i], stack, mine = True, [i], []
        while stack:
            k = stack.pop()
            mine.append(k)
            for j in near[k]:
                if not seen[j] and kind[j] == kind[i]:
                    seen[j] = True
                    stack.append(j)
        groups.append((kind[i] // 2, t[mine]))
    return groups


class Chart:
    """물감판 한 조각 — 어느 면의 어느 칸인지와 그 칸의 자리 · 법선."""
    def __init__(self, axis, p, t, n, swell, look):
        u = p[:, 2] if axis == 1 else p[:, 0]
        v = p[:, 2] if axis == 2 else p[:, 1]
        used = np.unique(t)
        self.low = np.array((np.floor(u[used].min() * DENSITY) - 1, np.floor(v[used].min() * DENSITY) - 1))
        high = np.array((np.ceil(u[used].max() * DENSITY) + 1, np.ceil(v[used].max() * DENSITY) + 1))
        self.w, self.h = (high - self.low).astype(int)
        self.spot = np.stack([u * DENSITY - self.low[0], v * DENSITY - self.low[1]], 1)      # 아래에서 위로 세는 칸
        self.p, self.t, self.n, self.axis, self.look = p, t, n, axis, look
        self.where = np.full((self.h, self.w, 3), np.nan)
        self.way = np.zeros((self.h, self.w, 3))
        self.swell = np.zeros((self.h, self.w))
        gap = np.full((self.h, self.w), np.inf)
        for f in t:
            a, b, c = self.spot[f]
            area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
            if abs(area) < 1e-9:
                continue
            x0, y0 = np.maximum(np.floor(np.minimum(np.minimum(a, b), c)).astype(int) - 1, 0)
            x1, y1 = np.minimum(np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 1, (self.w, self.h))
            y, x = np.mgrid[y0:y1, x0:x1] + 0.5
            k1 = ((x - a[0]) * (c[1] - a[1]) - (y - a[1]) * (c[0] - a[0])) / area
            k2 = ((b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0])) / area
            k = np.stack([1 - k1 - k2, k1, k2], -1)
            miss = np.maximum(-k.min(-1), 0) * math.sqrt(abs(area))
            better = (miss < 2.2) & (miss < gap[y0:y1, x0:x1])
            k = np.clip(k, 0, 1)
            k /= k.sum(-1, keepdims=True)
            gap[y0:y1, x0:x1][better] = miss[better]
            self.where[y0:y1, x0:x1][better] = (k @ p[f])[better]
            self.way[y0:y1, x0:x1][better] = (k @ n[f])[better]
            self.swell[y0:y1, x0:x1][better] = (k @ swell[f])[better]

    def paint(self, noise, lean):
        """위가 첫 줄인 그림."""
        out = np.zeros((self.h, self.w, 4), np.float32)
        full = ~np.isnan(self.where[..., 0])
        p, n, swell, look = self.where[full], self.way[full], self.swell[full], self.look
        n = n / np.maximum(np.linalg.norm(n, axis=1), 1e-9)[:, None]
        u = (p[:, 2] if self.axis == 1 else p[:, 0]) * DENSITY + lean
        v = (p[:, 2] if self.axis == 2 else -p[:, 1]) * DENSITY + lean * 0.37
        grain = noise(p, 0.11)
        color = sample(look['mat'], u, v)
        if look.get('moss'):
            on = noise(p + 9, 0.34) * 0.62 + grain * 0.24 + np.clip(n[:, 1], 0, 1) * 0.36 > 1.02 - look['moss'] * 0.6
            color = np.where(on[:, None], sample('mat_moss', u, v), color)
        tone = 0.60 + 0.34 * np.clip(n[:, 1], -0.4, 1) - 0.16 * n[:, 0] - 0.12 * n[:, 2] + np.clip(swell * 1.5, -0.45, 0.34) + (grain - 0.5) * 0.22
        if self.look['mat'] == 'mat_snow':
            tone = 0.74 + 0.30 * np.clip(n[:, 1], -0.2, 1) - 0.12 * n[:, 0] + np.clip(swell, -0.3, 0.1) + (grain - 0.5) * 0.12
        color = dim(color, tone * look.get('tint', 1.0))
        if look.get('snow'):
            high = n[:, 1] + (noise(p + 4, 0.22) - 0.5) * 0.55 + (grain - 0.5) * 0.30
            line = 1.0 - look['snow']
            on, edge = high > line, (high > line - 0.10) & (high <= line)
            white = dim(sample('mat_snow', u, v), 0.70 + 0.34 * np.clip(n[:, 1], 0, 1) - 0.14 * n[:, 0] + np.clip((high - line) * 0.9, 0, 0.2))
            color = np.where(on[:, None], white, np.where(edge[:, None], color * 0.55, color))
        out[full, :3], out[full, 3] = np.clip(color, 0, 255), 255
        return out[::-1]


def finish(g, fit):
    """덩어리와 잎과 상자를 물감판 조각과 면으로 바꾼다. fit (높이, 가로세로비) 이면 게임의 눈에 그 크기로 보이게 맞춘다."""
    everything = [b[0] for b in g.bodies] + [c[0] for c in g.cards] + [np.array(f[0]) for f in g.model.faces]
    whole = np.concatenate(everything)
    low, high = whole.min(0), whole.max(0)
    origin = np.array(((low[0] + high[0]) / 2, low[1], low[2]))
    scale = np.ones(3)
    if fit:
        seen = (whole - origin) @ (0, kit.COS, kit.SIN)
        scale = np.array((fit[0] * fit[1] / (high[0] - low[0]), fit[0] / np.ptp(seen), fit[0] / np.ptp(seen)))
        print('  맞춤', np.round(scale, 2))
    place = lambda p: (np.asarray(p, float) - origin) * scale
    solids, sheets, faces = [], [], []            # faces: (판 번호, 자리들, 법선들, uv(칸, 아래에서 위로), 그늘을 구울까)
    for p, t, look in g.bodies:
        p = place(p)
        n = normals_of(p, t)
        swell = swell_of(p, t, n)
        solids.append((p, t))
        lean = g.rng.uniform(0, 200)
        for axis, part in charts_of(p, t):
            chart = Chart(axis, p, part, n, swell, look)
            sheets.append(chart.paint(g.noise, lean))
            for f in part:
                faces.append((len(sheets) - 1, p[f], n[f], chart.spot[f], True))
    made = {}
    for corners, normal, kind, shade, flip in g.cards:
        key = (kind, shade)
        if key not in made:
            art = ART[kind].astype(np.float32).copy()
            art[..., :3] = art[..., :3] * ((1, 1, 1), (0.80, 0.80, 0.88), (0.56, 0.58, 0.74))[shade]
            made[key] = len(sheets)
            sheets.append(art)
        h, w = sheets[made[key]].shape[:2]
        c = place(corners)
        uv = np.array(((0, 0), (0, h), (w, h), (w, 0)), float)
        if flip:
            uv[:, 0] = w - uv[:, 0]
        for k in ((0, 1, 2), (0, 2, 3)):
            faces.append((made[key], c[list(k)], np.array([normal] * 3), uv[list(k)], False))
    return sheets, faces, scale, origin
