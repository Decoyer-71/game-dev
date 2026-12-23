"""건물을 짓는 부품 — 블렌더 안에서 돈다(bpy). 부르는 쪽은 build.py.

자리는 미터, x 오른쪽 · y 위 · z 화면 안쪽. 면마다 도트를 제 크기(1m = 48칸)로 직접 칠하고, 그늘(AO)만 블렌더가 굽는다.
그래서 벽이든 기와든 도트 한 칸의 크기가 사람 · 땅과 같다.
"""
import math

import numpy as np

DENSITY = 48          # 1m 에 도트 몇 칸 — Fields 의 그림(높이 355칸 = 7.4m)과 같다

RAMPS = {
    'wood': [(34, 15, 14), (72, 32, 24), (110, 54, 34), (143, 74, 44), (174, 97, 60), (204, 130, 86)],
    'dark': [(22, 11, 12), (44, 21, 18), (66, 32, 24), (88, 43, 30), (108, 56, 38), (130, 72, 48)],
    'plaster': [(150, 112, 88), (196, 158, 126), (226, 193, 160), (242, 215, 184), (249, 227, 200), (255, 240, 220)],
    'teal': [(12, 28, 40), (24, 58, 74), (40, 88, 105), (64, 122, 135), (98, 157, 163), (146, 194, 189)],
    'stone': [(52, 44, 46), (84, 72, 72), (116, 100, 95), (146, 127, 117), (174, 153, 139), (202, 184, 168)],
    'red': [(58, 12, 16), (102, 22, 22), (146, 34, 26), (178, 50, 34), (210, 84, 54), (240, 150, 96)],
    'gold': [(70, 40, 16), (120, 74, 24), (170, 112, 36), (206, 150, 56), (232, 188, 92), (250, 222, 146)],
    'paper': [(120, 78, 48), (190, 140, 88), (232, 192, 134), (247, 220, 168), (253, 234, 194), (255, 245, 218)],
    'night': [(14, 8, 10), (22, 12, 13), (32, 17, 16), (46, 24, 20), (64, 34, 25), (84, 46, 32)],
}


# ─────────────── 칠 ───────────────
# 모두 (h, w) 크기의 단(0 어두움 ~ 5 밝음)을 낸다. 맨 위 줄이 0 이다.

def smooth(rng, h, w, cell):
    small = rng.random((h // cell + 2, w // cell + 2))
    y, x = np.arange(h) / cell, np.arange(w) / cell
    yi, xi = y.astype(int), x.astype(int)
    fy, fx = (y - yi)[:, None], (x - xi)[None]
    a, b, c, d = small[yi][:, xi], small[yi][:, xi + 1], small[yi + 1][:, xi], small[yi + 1][:, xi + 1]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def beam(rng, h, w, base=2.7, rim=True):
    """나무토막 — 긴 쪽으로 결이 흐르고, 윗모서리는 닳아 밝고 아랫모서리는 어둡다."""
    along = w >= h
    a, b = (h, w) if along else (w, h)
    grain = np.repeat(rng.random((a, 1)), b, 1) * 1.1 + smooth(rng, a, b, 9) * 0.9 - 1.0
    crack = (rng.random((a, 1)) < 0.12) & (smooth(rng, a, b, 7) > 0.55)
    tone = base + grain - crack * 1.2
    tone = tone if along else tone.T
    if rim and h > 3 and w > 3:
        tone[0] += 1.1
        tone[:, 0] += 0.5
        if min(h, w) > 5:                       # 굵은 것은 먹선으로 둘러 둘레의 그림들과 어울리게 한다
            tone[-1] = 0.0
            tone[:, -1] = 0.2
            tone[1:-1, 1] += 0.4
        else:
            tone[-1] -= 1.6
            tone[:, -1] -= 1.0
    return tone


def planks(rng, h, w, size=9, base=2.5, upright=True):
    tone = np.zeros((h, w))
    span = w if upright else h
    for at in range(0, span, size):
        end = min(span, at + size)
        part = beam(rng, h if upright else end - at, end - at if upright else w, base + rng.random() * 0.7 - 0.35)
        if upright:
            tone[:, at:end] = part
        else:
            tone[at:end] = part
    return tone


def plaster(rng, h, w):
    tone = 4.0 + (smooth(rng, h, w, 18) - 0.5) * 0.8
    low = np.linspace(0, 1, h)[:, None]
    tone = tone - np.clip((low - 0.80) / 0.20, 0, 1) * smooth(rng, h, w, 7) * 1.8                 # 아래쪽은 흙물이 튀었다
    if min(h, w) > 8:
        tone[:2] = 1.2                          # 위와 옆의 나무에 닿는 자리
        tone[:, 0] = tone[:, -1] = 0.6
    return tone


def tile_rib(rng, h, w):
    """수키와 한 장. 아래 끝이 밝고 위쪽 이음새가 어둡다."""
    u = (np.arange(w) + 0.5) / w
    round_ = 4.3 - np.abs(u - 0.40) * 5.2
    down = np.linspace(0, 1, h)[:, None]
    tone = round_[None] + down * 1.0 - 0.6 + rng.random() * 0.5 - 0.25 + (rng.random((h, w)) - 0.5) * 0.3
    tone[0] = 0.2
    if h > 5:
        tone[-1] += 0.5
    return tone


def tile_bed(rng, h, w):
    row = np.arange(h) % 14
    return np.where(row[:, None] < 2, 0.0, 0.9) + (row[:, None] / 14.0) * 0.9 + (smooth(rng, h, w, 4) - 0.5) * 0.7


def disc(rng, h, w):
    y, x = np.mgrid[0:h, 0:w]
    r = np.hypot((x + 0.5) / w - 0.5, (y + 0.5) / h - 0.5) * 2
    return np.where(r < 0.35, 4.3, np.where(r < 0.62, 2.0, np.where(r < 0.95, 3.7, 0.8)))


def stone(rng, h, w, size=22):
    tone = 3.0 + smooth(rng, h, w, 6) * 1.6 - 0.8 + (rng.random((h, w)) - 0.5) * 0.4
    if h > 3:
        tone[0] += 1.0
        tone[-1] -= 1.3
    if w > size * 1.5:
        for x in range(size, w - 4, size):
            tone[:, x + rng.integers(-3, 4)] = 0.7
    return tone


def lattice(rng, h, w):
    """종이 바른 창살. 음수는 살(나무), 양수는 종이."""
    glow = 3.7 + smooth(rng, h, w, 10) * 0.9 - 0.2 - np.linspace(0, 1, h)[:, None] * 0.5
    tone = glow.copy()
    step = 7
    ox, oy = (w % step) // 2, (h % step) // 2
    bars = np.zeros((h, w), bool)
    bars[:, ox::step] = True
    bars[oy::step] = True
    cx, cy = ox + step * round((w / 2 - ox) / step), oy + step * round((h / 2 - oy) / step)     # 한가운데 네모 하나를 넓힌다
    if min(h, w) > 24:
        bars[cy - step + 1:cy + step, cx - step + 1:cx + step] = False
    bars[0] = bars[-1] = True
    bars[:, 0] = bars[:, -1] = True
    tone[np.roll(bars, 1, 0) & ~bars] -= 1.1           # 살이 종이에 드리운 그늘
    return np.where(bars, -(1.6 + rng.random((h, w)) * 0.5), tone)


def flat(value):
    return lambda rng, h, w: np.full((h, w), float(value)) + (rng.random((h, w)) - 0.5) * 0.3


def lantern(rng, h, w):
    y = np.linspace(-1, 1, h)[:, None]
    tone = 3.4 - y * y * 1.7 + (rng.random((h, w)) - 0.5) * 0.3
    tone = np.repeat(tone, w, 1) if tone.shape[1] == 1 else tone
    tone[:, 0] -= 1.2
    return tone


def picture(tones):
    """미리 그린 단(글씨 따위). 크기를 그 면에 맞춘다."""
    def paint(rng, h, w):
        ys, xs = (np.arange(h) * tones.shape[0] / h).astype(int), (np.arange(w) * tones.shape[1] / w).astype(int)
        return tones[ys][:, xs]
    return paint


# ─────────────── 덩어리 ───────────────

class Model:
    def __init__(self, seed=7):
        self.rng = np.random.default_rng(seed)
        self.faces = []          # (네 귀 xyz, 네 법선, 물감판 번호, 네 귀의 uv 0~1)
        self.sheets = []         # (h, w, 색 이름, 칠하는 법)

    def sheet(self, w, h, ramp, paint):
        self.sheets.append((max(1, round(h * DENSITY)), max(1, round(w * DENSITY)), ramp, paint))
        return len(self.sheets) - 1

    def quad(self, corners, normals, ramp, paint, sheet=None, uv=((0, 0), (0, 1), (1, 1), (1, 0))):
        """귀는 왼아래 · 왼위 · 오른위 · 오른아래."""
        c = [np.array(p, float) for p in corners]
        if np.ndim(normals[0]) == 0:
            normals = [normals] * 4
        if sheet is None:
            wide = (np.linalg.norm(c[3] - c[0]) + np.linalg.norm(c[2] - c[1])) / 2
            tall = (np.linalg.norm(c[1] - c[0]) + np.linalg.norm(c[2] - c[3])) / 2
            sheet = self.sheet(wide, tall, ramp, paint)
        self.faces.append((c, [np.array(n, float) / np.linalg.norm(n) for n in normals], sheet, uv))

    def box(self, x0, x1, y0, y1, z0, z1, ramp='wood', paint=beam, skip='bd'):
        """skip 에 적은 면은 만들지 않는다. f 앞 · b 뒤 · l 왼 · r 오른 · t 위 · d 아래."""
        if 'f' not in skip:
            self.quad([(x0, y0, z0), (x0, y1, z0), (x1, y1, z0), (x1, y0, z0)], (0, 0, -1), ramp, paint)
        if 'b' not in skip:
            self.quad([(x1, y0, z1), (x1, y1, z1), (x0, y1, z1), (x0, y0, z1)], (0, 0, 1), ramp, paint)
        if 'l' not in skip:
            self.quad([(x0, y0, z1), (x0, y1, z1), (x0, y1, z0), (x0, y0, z0)], (-1, 0, 0), ramp, paint)
        if 'r' not in skip:
            self.quad([(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)], (1, 0, 0), ramp, paint)
        if 't' not in skip:
            self.quad([(x0, y1, z0), (x0, y1, z1), (x1, y1, z1), (x1, y1, z0)], (0, 1, 0), ramp, paint)
        if 'd' not in skip:
            self.quad([(x0, y0, z1), (x0, y0, z0), (x1, y0, z0), (x1, y0, z1)], (0, -1, 0), ramp, paint)

    def lathe(self, x, z, rings, ramp, paint, sides=8):
        """돌려 깎은 것. rings 는 (높이, 반지름) 을 아래에서 위로."""
        for (y0, r0), (y1, r1) in zip(rings, rings[1:]):
            wide = 2 * math.pi * max(r0, r1)
            sheet = self.sheet(wide, math.hypot(y1 - y0, r1 - r0), ramp, paint)
            lean = (r0 - r1) / max(1e-6, math.hypot(y1 - y0, r1 - r0))
            for k in range(sides):
                a, b = 2 * math.pi * k / sides, 2 * math.pi * (k + 1) / sides
                pa, pb = (math.sin(a), -math.cos(a)), (math.sin(b), -math.cos(b))
                na, nb = (pa[0], lean, pa[1]), (pb[0], lean, pb[1])
                self.quad([(x + pa[0] * r0, y0, z + pa[1] * r0), (x + pa[0] * r1, y1, z + pa[1] * r1), (x + pb[0] * r1, y1, z + pb[1] * r1), (x + pb[0] * r0, y0, z + pb[1] * r0)],
                          [na, na, nb, nb], ramp, paint, sheet, ((k / sides, 0), (k / sides, 1), ((k + 1) / sides, 1), ((k + 1) / sides, 0)))

    def sweep(self, path, half, tall, ramp, paint, side):
        """길을 따라 뻗는 각재(용마루 · 내림마루). side 는 길의 옆 방향."""
        path = [np.array(p, float) for p in path]
        side = np.array(side, float) / np.linalg.norm(side)
        up = np.array((0, tall, 0.0))
        for a, b in zip(path, path[1:]):
            for sign in (-1, 1):
                off = side * half * sign
                self.quad([a + off, a + off + up, b + off + up, b + off], side * sign, ramp, paint)
            rise = np.cross(b - a, side)
            rise = rise if rise[1] > 0 else -rise
            self.quad([a - side * half + up, b - side * half + up, b + side * half + up, a + side * half + up], rise, ramp, paint)
        a = path[0]
        self.quad([a - side * half, a - side * half + up, a + side * half + up, a + side * half], path[0] - path[1], ramp, paint)

    # ─────────────── 기와지붕 ───────────────

    def roof(self, eave, top, front, ridge, middle, low, rise, lift=0.35, ramp='teal', gap=0.30, row=0.30, ribs_behind=False):
        """우진각 지붕(또는 층 사이의 눈썹지붕).

        eave · top 처마와 꼭대기의 반너비, front 앞 처마의 z, ridge 앞 비탈이 끝나는 z, middle 집 한가운데의 z, low 처마 높이, rise 비탈이 오르는 높이.
        """
        run, side_run, deep = ridge - front, eave - top, middle - front

        def bend(t, s):
            return low + rise * (0.68 * t + 0.32 * t * t) + lift * abs(s) ** 5 * (1 - t) ** 2

        def on_front(x, d):
            t = d / run
            return np.array((x, bend(t, x / (eave - side_run * t)), front + d))

        def on_side(z, d, sign):
            t = d / side_run
            return np.array((sign * (eave - d), bend(t, (z - middle) / max(1e-6, deep - run * t)), z))

        def rib(line, reach, wide):
            """line(d) 는 비탈을 거슬러 오르는 점, wide 는 가로 방향."""
            rows = max(1, math.ceil(reach / row - 0.15))
            radius = 0.092
            for k in range(rows):
                d0, d1 = k * row, min(reach, (k + 1) * row)
                if d1 - d0 < 0.04:
                    continue
                a, b = line(d0), line(d1)
                up = np.cross(b - a, wide)
                up = up if up[1] > 0 else -up
                up /= np.linalg.norm(up)
                sheet = self.sheet(radius * 2.7, np.linalg.norm(b - a), ramp, tile_rib)
                for s in range(4):
                    t0, t1 = math.pi * s / 4, math.pi * (s + 1) / 4
                    n0, n1 = -wide * math.cos(t0) + up * math.sin(t0), -wide * math.cos(t1) + up * math.sin(t1)
                    lip = up * 0.035
                    self.quad([a + n0 * radius + lip, b + n0 * radius * 0.86, b + n1 * radius * 0.86, a + n1 * radius + lip], [n0 + up * 0.15, n0 + up * 0.15, n1 + up * 0.15, n1 + up * 0.15],
                              ramp, tile_rib, sheet, ((s / 4, 0), (s / 4, 1), ((s + 1) / 4, 1), ((s + 1) / 4, 0)))
            # 막새 — 처마 끝의 둥근 마구리
            a, b = line(0.0), line(min(reach, row))
            out = a - b
            out[1] = 0
            out /= np.linalg.norm(out)
            up = np.array((0, 1.0, 0))
            r = radius + 0.012
            hexa = [a + out * 0.012 + up * 0.02 + (wide * math.cos(q) + up * math.sin(q)) * r for q in np.linspace(0, 2 * math.pi, 7)[:-1]]
            spots = [(0.5 + 0.5 * math.cos(q), 0.5 + 0.5 * math.sin(q)) for q in np.linspace(0, 2 * math.pi, 7)[:-1]]
            sheet = self.sheet(r * 2, r * 2, ramp, disc)
            for i in ((0, 1, 2, 3), (3, 4, 5, 0)):
                self.quad([hexa[j] for j in i], out, ramp, disc, sheet, [spots[j] for j in i])

        across = max(3, round(eave * 2 / gap))
        cell = eave * 2 / across
        right, inward = np.array((1.0, 0, 0)), np.array((0, 0, 1.0))
        for i in range(across):
            x = -eave + cell * (i + 0.5)
            reach = min(run, (eave - abs(x)) / side_run * run) if side_run > 0 else run
            rib(lambda d: on_front(x, d), reach, right)
        along = max(3, round(deep * 2 / gap))
        cell_z = deep * 2 / along
        for i in range(along):
            z = front + cell_z * (i + 0.5)
            reach = min(side_run, (deep - abs(z - middle)) / run * side_run)
            for sign in (-1, 1):
                rib(lambda d: on_side(z, d, sign), reach, inward)

        # 암키와 바닥 — 골. 뒤 비탈은 그늘을 드리우는 몫만 한다.
        steps, cuts = 6, 12
        for back in (False, True):
            for j in range(steps):
                for i in range(cuts):
                    pts = []
                    for (di, dj) in ((0, 0), (0, 1), (1, 1), (1, 0)):
                        t = (j + dj) / steps
                        x = (-1 + 2 * (i + di) / cuts) * (eave - side_run * t)
                        p = on_front(x, run * t)
                        if back:
                            p[2] = 2 * middle - p[2]
                        pts.append(p - np.array((0, 0.01, 0)))
                    self.quad(pts if not back else pts[::-1], (0, 1, 0.6 if back else -0.6), ramp, tile_bed if not back else flat(1.5))
        for sign in (-1, 1):
            for j in range(steps):
                for i in range(cuts // 2):
                    pts = []
                    for (di, dj) in ((0, 0), (0, 1), (1, 1), (1, 0)):
                        t = (j + dj) / steps
                        z = middle + (-1 + 2 * (i + di) / (cuts // 2)) * (deep - run * t)
                        pts.append(on_side(z, side_run * t, sign) - np.array((0, 0.01, 0)))
                    self.quad(pts, (sign, 1, 0), ramp, tile_bed)

        # 처마 밑 — 평고대와 서까래
        for i in range(cuts * 2):
            x0, x1 = -eave + eave * i / cuts, -eave + eave * (i + 1) / cuts
            a, b = on_front(x0, 0), on_front(x1, 0)
            drop = np.array((0, -0.13, 0.02))
            self.quad([a + drop, a, b, b + drop], (0, 0, -1), 'wood', beam)
            inner = np.array((0, 0.06, 0.75))
            self.quad([a + drop + inner, a + drop, b + drop, b + drop + inner], (0, -1, 0), 'dark', flat(1.4))
        count = round(eave * 2 / 0.44)
        for i in range(count):
            x = -eave * 0.95 + eave * 1.9 * i / (count - 1)
            p = on_front(x, 0.02)
            self.box(x - 0.045, x + 0.045, p[1] - 0.24, p[1] - 0.13, p[2] + 0.06, p[2] + 0.6, 'wood', beam, 'b')
        for sign in (-1, 1):
            for i in range(cuts):
                z0, z1 = front + deep * 2 * i / cuts, front + deep * 2 * (i + 1) / cuts
                a, b = on_side(z0, 0, sign), on_side(z1, 0, sign)
                drop = np.array((0, -0.13, 0))
                self.quad([a + drop, a, b, b + drop], (sign, 0, 0), 'wood', beam)

        # 내림마루 — 귀에서 들린다
        for sign in (-1, 1):
            for back in (1, -1):
                path = [np.array((sign * (eave - side_run * t), bend(t, 1.0) + 0.04, middle - back * (deep - run * t))) for t in np.linspace(0, 1, 9)]
                away = path[0] - path[2]
                away[1] = 0
                away /= np.linalg.norm(away)
                path = [path[0] + away * 0.30 + np.array((0, 0.24, 0)), path[0] + away * 0.16 + np.array((0, 0.09, 0))] + path
                self.sweep(path, 0.085, 0.17, ramp, lambda rng, h, w: beam(rng, h, w, 3.3), (away[2], 0, -away[0]))
        return bend(1.0, 0.0)

    def ridge(self, half, y, z, ramp='teal'):
        """용마루와 양 끝의 치미."""
        shade = lambda rng, h, w: beam(rng, h, w, 3.4)
        self.box(-half, half, y - 0.06, y + 0.14, z - 0.11, z + 0.11, ramp, shade, 'b')
        self.box(-half - 0.03, half + 0.03, y + 0.14, y + 0.23, z - 0.14, z + 0.14, ramp, shade, 'b')
        for sign in (-1, 1):
            curl = [(-0.10, 0.0, .15), (0.12, 0.02, .16), (0.27, 0.13, .15), (0.35, 0.29, .13), (0.33, 0.45, .10), (0.24, 0.55, .06), (0.14, 0.57, .02)]
            spine = [np.array((sign * (half + dx), y + 0.08 + dy, z)) for dx, dy, _ in curl]
            sides = []
            for k, at in enumerate(spine):
                way = spine[min(k + 1, len(spine) - 1)] - spine[max(k - 1, 0)]
                out = np.array((way[1], -way[0], 0.0)) / np.linalg.norm(way) * curl[k][2] * sign
                sides.append((at + out, at - out))
            deep = np.array((0, 0, 0.11))
            for (o0, i0), (o1, i1) in zip(sides, sides[1:]):
                self.quad([i0 - deep, o0 - deep, o1 - deep, i1 - deep], (0, 0, -1), ramp, shade)
                self.quad([o0 - deep, o0 + deep, o1 + deep, o1 - deep], (o0 + o1) / 2 - (i0 + i1) / 2, ramp, shade)
                self.quad([i0 - deep, i0 + deep, i1 + deep, i1 - deep], (i0 + i1) / 2 - (o0 + o1) / 2, ramp, shade)

    # ─────────────── 벽 ───────────────

    def post(self, x, z, y0, y1, half=0.13, foot=True):
        if foot:
            self.box(x - half - 0.07, x + half + 0.07, y0, y0 + 0.20, z - half - 0.07, z + half + 0.07, 'stone', stone)
            y0 += 0.20
        self.box(x - half, x + half, y0, y1, z - half, z + half, 'wood', beam, 'bdt')

    def window(self, x0, x1, y0, y1, z, leaves=2):
        """벽에서 물러난 종이창. 둘레와 문살 사이에 실제로 깊이가 있다."""
        edge, sink = 0.09, 0.09
        self.box(x0, x1, y1 - edge, y1, z - 0.05, z + sink, 'dark', beam, 'b')
        self.box(x0 - 0.05, x1 + 0.05, y0 - 0.05, y0 + edge, z - 0.11, z + sink, 'wood', beam, 'b')
        for k in range(leaves + 1):
            x = x0 + (x1 - x0 - edge) * k / leaves
            self.box(x, x + edge, y0 + edge, y1 - edge, z - 0.03, z + sink, 'dark', beam, 'btd')
        for k in range(leaves):
            a = x0 + (x1 - x0 - edge) * k / leaves + edge
            b = x0 + (x1 - x0 - edge) * (k + 1) / leaves
            self.quad([(a, y0 + edge, z + sink), (a, y1 - edge, z + sink), (b, y1 - edge, z + sink), (b, y0 + edge, z + sink)], (0, 0, -1), 'lattice', lattice)

    def wall(self, x0, x1, y0, y1, z, hole=None):
        """회벽. hole 은 (x0, x1, y0, y1) 의 뚫린 곳."""
        if hole is None:
            self.quad([(x0, y0, z), (x0, y1, z), (x1, y1, z), (x1, y0, z)], (0, 0, -1), 'plaster', plaster)
            return
        a, b, c, d = hole
        for p in ((x0, a, y0, y1), (b, x1, y0, y1), (a, b, y0, c), (a, b, d, y1)):
            if p[1] - p[0] > 0.01 and p[3] - p[2] > 0.01:
                self.wall(p[0], p[1], p[2], p[3], z)

    def lamp(self, x, y, z, size=0.21):
        self.box(x - 0.012, x + 0.012, y, y + 0.35, z - 0.012, z + 0.012, 'dark', flat(1), 'btd')
        s = size
        self.lathe(x, z, [(y - 0.08, s * 0.5), (y, s * 0.5)], 'gold', flat(3))
        self.lathe(x, z, [(y - 0.08 - s * 1.75, s * 0.5), (y - 0.08 - s * 1.4, s * 0.92), (y - 0.08 - s * 0.88, s * 1.08), (y - 0.08 - s * 0.35, s * 0.92), (y - 0.08, s * 0.5)], 'red', lantern, 10)
        self.lathe(x, z, [(y - 0.08 - s * 2.05, s * 0.46), (y - 0.08 - s * 1.75, s * 0.5)], 'gold', flat(3))
        self.box(x - 0.045, x + 0.045, y - 0.5 - s * 2.05, y - 0.08 - s * 2.05, z - 0.02, z + 0.02, 'red', beam, 'btd')

    def rail(self, x0, x1, y, z, tall=0.62, posts=7, across=True):
        """난간. across 가 아니면 z 를 따라 간다(x0 · x1 이 z 의 범위, z 가 x)."""
        def put(a, b, y0, y1, half, ramp='wood', skip='bd'):
            if across:
                self.box(a, b, y0, y1, z - half, z + half, ramp, beam, skip)
            else:
                self.box(z - half, z + half, y0, y1, a, b, ramp, beam, 'd')
        for k in range(0 if across else 1, posts):
            x = x0 + (x1 - x0) * k / (posts - 1)
            end = k in (0, posts - 1)
            r = 0.085 if end else 0.06
            put(x - r, x + r, y, y + tall + (0.16 if end else 0.05), r)
            put(x - r - 0.02, x + r + 0.02, y + tall + (0.16 if end else 0.05), y + tall + (0.23 if end else 0.10), r + 0.02)
        put(x0, x1, y + tall - 0.09, y + tall, 0.045)
        put(x0, x1, y + tall * 0.58, y + tall * 0.58 + 0.05, 0.03)
        put(x0, x1, y + 0.05, y + 0.12, 0.04)
        count = max(2, round((x1 - x0) / 0.2))
        for k in range(count):
            x = x0 + (x1 - x0) * (k + 0.5) / count
            put(x - 0.022, x + 0.022, y + 0.12, y + tall * 0.58, 0.02, 'dark', 'btd')
