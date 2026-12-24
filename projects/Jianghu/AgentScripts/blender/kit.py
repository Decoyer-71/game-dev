"""건물을 짓는 부품 — 블렌더 안에서 돈다(bpy). 부르는 쪽은 build.py.

자리는 미터, x 오른쪽 · y 위 · z 화면 안쪽. 면마다 도트를 제 크기(1m = 48칸)로 직접 칠하고, 그늘(AO)만 블렌더가 굽는다.
그래서 벽이든 기와든 도트 한 칸의 크기가 사람 · 땅과 같다.
"""
import contextlib
import math
import os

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
    # 지붕
    'azure': [(6, 30, 42), (10, 52, 68), (14, 78, 92), (24, 110, 122), (54, 150, 156), (116, 204, 202)],        # 낙양
    'blue': [(10, 36, 62), (18, 68, 104), (34, 102, 142), (66, 142, 176), (116, 184, 204), (190, 226, 224)],       # 청하진
    'jade': [(10, 34, 34), (18, 58, 54), (28, 86, 76), (46, 118, 100), (80, 160, 132), (140, 208, 178)],            # 소림
    'slate': [(24, 28, 46), (42, 48, 72), (62, 70, 98), (84, 92, 124), (112, 122, 152), (162, 170, 190)],        # 화산
    'soot': [(18, 17, 22), (38, 37, 44), (60, 58, 64), (84, 80, 82), (112, 106, 102), (144, 134, 122)],             # 절집 · 주막
    'straw': [(70, 36, 18), (122, 70, 28), (174, 110, 40), (212, 146, 56), (238, 180, 84), (252, 212, 132)],
    # 칠과 돌
    'door': [(34, 8, 12), (66, 14, 18), (100, 22, 24), (130, 32, 28), (158, 46, 36), (190, 72, 52)],
    'white': [(96, 88, 98), (142, 134, 138), (186, 176, 172), (216, 206, 196), (238, 230, 216), (252, 246, 232)],
    'brick': [(36, 40, 54), (58, 64, 82), (82, 88, 106), (106, 112, 128), (134, 140, 152), (174, 178, 180)],
    'tomb': [(26, 30, 48), (46, 54, 80), (70, 80, 108), (98, 108, 134), (134, 142, 160), (184, 186, 186)],
    'onyx': [(14, 13, 20), (28, 27, 38), (44, 42, 56), (64, 61, 78), (92, 88, 106), (140, 134, 152)],        # 천마신교의 검은 돌
    'ash': [(40, 40, 44), (72, 71, 74), (104, 103, 104), (136, 134, 132), (168, 165, 160), (204, 200, 190)],
    'old': [(28, 22, 20), (54, 42, 36), (82, 66, 54), (108, 88, 72), (136, 114, 92), (170, 148, 120)],
    'log': [(58, 24, 14), (104, 48, 22), (152, 78, 34), (190, 108, 48), (216, 142, 72), (238, 182, 110)],
    # 쇠와 물건
    'iron': [(22, 24, 32), (42, 46, 56), (68, 74, 86), (98, 106, 116), (142, 150, 154), (198, 204, 200)],
    'bronze': [(28, 20, 16), (54, 42, 28), (84, 68, 42), (116, 94, 58), (152, 126, 78), (198, 170, 114)],
    'fire': [(120, 30, 14), (190, 60, 20), (232, 104, 30), (250, 160, 52), (255, 210, 100), (255, 244, 190)],
    'green': [(16, 40, 18), (32, 72, 28), (52, 108, 38), (84, 144, 54), (130, 182, 82), (188, 216, 132)],
    'rose': [(96, 24, 52), (148, 44, 80), (196, 72, 110), (224, 110, 142), (240, 156, 174), (250, 204, 206)],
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


# 여러 빛깔을 한 판에 칠할 때는 색 이름을 '|' 로 잇고, 단에 10 을 더할 때마다 다음 색으로 넘어간다 ('red|gold' 의 13.0 은 gold 의 3단)

def strand(base):
    """짚 한 단 — 끝이 밝고 위로 갈수록 그늘진다."""
    def paint(rng, h, w):
        return base - np.linspace(0, 1, h)[::-1][:, None] * 0.6 + rng.random((1, w)) * 1.5 - 0.9 + (rng.random((h, w)) < 0.06) * -1.0
    return paint


def sheaf(rng, h, w):
    """겹쳐 놓은 짚의 결. 겹의 위쪽은 다음 겹의 그늘에 든다."""
    long_ = np.repeat(rng.random((h // 9 + 2, w)), 9, 0)
    streak = np.repeat(rng.random((1, w)), h, 0) * 1.2 + long_[rng.integers(9):][:h] * 1.7
    down = np.linspace(0, 1, h)[:, None]
    return 0.9 + streak + np.clip(down * 2.0, 0, 1) * 1.3 - np.clip(1 - down * 4, 0, 1) * 1.2


def shake(base):
    """너와 한 장."""
    def paint(rng, h, w):
        tone = beam(rng, h, w, base, False)
        tone[-2:] += 1.0
        tone[:, 0] = tone[:, -1] = 0.4
        tone[0] = 0.3
        return tone
    return paint


def coat(base=3.0, worn=0.0):
    """칠한 벽. worn 은 벗겨진 몫 — 그 자리는 다음 색으로 나온다."""
    def paint(rng, h, w):
        tone = np.clip(plaster(rng, h, w) - (4.0 - base), 0, 5)
        if worn:
            spots = smooth(rng, h, w, 13) + (np.abs(np.linspace(-1, 1, h))[:, None] - 0.6) * 0.25 + smooth(rng, h, w, 4) * 0.18
            bare = spots > np.quantile(spots, 1 - worn)
            edge = bare & ~np.roll(bare, 1, 0)
            tone = np.where(bare, 13.0 + smooth(rng, h, w, 6) - 0.5 - edge * 1.6, tone)
        return tone
    return paint


def lacquer(rng, h, w):
    """옻칠한 둥근 기둥 — 왼쪽에 세로로 빛이 흐른다. u 0 이 정면이다."""
    u = (np.arange(w) + 0.5) / w
    tone = 2.6 + 1.5 * np.cos(2 * np.pi * (u - 0.92))[None] + (smooth(rng, h, w, 9) - 0.5) * 0.7
    tone = np.repeat(tone, h, 0) if tone.shape[0] == 1 else tone
    if h > 12:
        tone[:2] = 0.6
        tone[-1] = 0.4
    return np.clip(tone, 0, 4.4)


def pole(rng, h, w):
    return beam(rng, h, w, 2.8, False)


def bricks(course=13, size=30, base=2.7, joint=0.6):
    """어긋나게 쌓은 벽돌. 옆으로 되풀이해도 이음새가 맞는다."""
    def paint(rng, h, w):
        count, rows = max(1, round(w / size)), max(1, round(h / course))
        cell, tall = w / count, h / rows
        y, x = np.arange(h), np.arange(w)
        row = np.minimum((y / tall).astype(int), rows - 1)
        shade = rng.random((rows, count)) * 1.3 - 0.65
        slide = (x[None] + (row[:, None] % 2) * cell / 2) % w
        k = (slide / cell).astype(int) % count
        tone = base + shade[row[:, None], k] + (rng.random((h, w)) - 0.5) * 0.5
        up, left = y - np.ceil(row * tall), slide - np.floor(slide / cell) * cell
        tone[up == 1] += 0.7
        tone = np.where(up[:, None] < 1, joint, tone)
        return np.where(left < 1, joint, tone)
    return paint


def cracked(base=2.8, lines=3):
    """금이 간 큰 돌."""
    def paint(rng, h, w):
        tone = smoothstone(base)(rng, h, w)
        for _ in range(lines if min(h, w) > 12 else 0):
            y, x, way = rng.integers(h), rng.integers(w), rng.random() * 6.28
            for _ in range(int(max(h, w) * 0.7)):
                way += (rng.random() - 0.5) * 1.1
                y, x = y + math.sin(way), x + math.cos(way)
                if not (1 <= y < h - 2 and 1 <= x < w - 1):
                    break
                tone[int(y), int(x)] = 0.7
                tone[int(y) + 1, int(x)] = min(5, tone[int(y) + 1, int(x)] + 0.8)
        return tone
    return paint


def rubble(size=16, base=2.8):
    """막돌 — 제멋대로 난 돌을 맞춰 쌓은 면."""
    def paint(rng, h, w):
        seeds = rng.random((max(2, round(h * w / size / size)), 2)) * (h, w)
        y, x = np.mgrid[0:h, 0:w]
        far = np.hypot(y[..., None] - seeds[:, 0], (x[..., None] - seeds[:, 1]) * 0.75)
        near = np.sort(far, -1)
        which = far.argmin(-1)
        tone = base + (rng.random(len(seeds)) * 1.4 - 0.7)[which] + (seeds[which, 0] - y) / size * 0.9 + (rng.random((h, w)) - 0.5) * 0.4
        return np.where(near[..., 1] - near[..., 0] < 1.3, 0.5, np.clip(tone, 1, 5))
    return paint


def smoothstone(base=3.0, rim=True):
    """다듬은 돌 한 장."""
    def paint(rng, h, w):
        tone = base + smooth(rng, h, w, 11) * 1.0 - 0.5 + (rng.random((h, w)) - 0.5) * 0.35
        if rim and min(h, w) > 4:
            tone[0], tone[:, 0], tone[-1], tone[:, -1] = 4.8, 4.0, 0.4, 0.7
        return tone
    return paint


def grille(step=7, pattern='cross', panel=0.0, motif=None, rim=2, thick=1):
    """문살. 0 번 색은 뒤(종이나 어둠), 1 번 색은 살과 울거미, 2 번 색은 아래 청판의 무늬. panel 은 청판이 차지하는 몫."""
    def paint(rng, h, w):
        low = round(h * (1 - panel))
        tone = 3.4 + smooth(rng, h, w, 10) * 1.2 - 0.6
        bars = np.zeros((h, w), bool)
        a, b = np.zeros((low, w), bool), None
        oy, ox = (low % step) // 2, (w % step) // 2
        for t in range(thick):
            a[oy + t::step] = True
            a[:, ox + t::step] = True
        if pattern == 'maze':                                     # 만자 비슷하게 살을 군데군데 끊는다
            ys, xs = np.mgrid[0:low, 0:w]
            cy, cx = (ys - oy) // step, (xs - ox) // step
            a &= ~(((ys - oy) % step < thick) & ((cx + cy * 2) % 5 == 1)) & ~(((xs - ox) % step < thick) & ((cy + cx * 2) % 5 == 3))
            m, n = oy + (low // 2 - oy) // step * step, ox + (w // 2 - ox) // step * step
            r = step
            if min(low, w) > 5 * step:
                a[m - r:m + r, n - r:n + r] = False
                for t in range(thick):
                    a[m - r + t, n - r:n + r + 1] = a[m + r + t, n - r:n + r + 1] = True
                    a[m - r:m + r, n - r + t] = a[m - r:m + r, n + r + t] = True
        bars[:low] = a
        shadow = np.roll(bars, 1, 0) & ~bars
        tone = np.clip(tone - shadow * 1.1, 0, 5)
        frame = 12.8 + rng.random((h, w)) * 0.6
        tone = np.where(bars, frame, tone)
        edge = np.zeros((h, w), bool)
        edge[:rim] = edge[-rim:] = edge[:, :rim] = edge[:, -rim:] = True
        if panel:
            edge[low - rim:] = True
        tone = np.where(edge, frame + 0.3, tone)
        tone[0], tone[-1] = 13.9, 10.6
        tone[:, 0], tone[:, -1] = 13.6, 10.6
        if panel and h - low > 8:
            y0, y1, x0, x1 = low + 2, h - 3, 3, w - 3
            tone[y0:y1, x0:x1] = 12.2 + smooth(rng, y1 - y0, x1 - x0, 6) * 0.6
            tone[y0, x0:x1] = tone[y0:y1, x0] = 10.8
            tone[y1 - 1, x0:x1] = tone[y0:y1, x1 - 1] = 13.8
            if motif is not None:
                put(tone, motif, y0 + 1, y1 - 1, x0 + 1, x1 - 1, 20)
        return tone
    return paint


def studs(rng, h, w):
    """쇠못 박은 붉은 문짝. 0 번 문, 1 번 못."""
    tone = np.clip(planks(rng, h, w, max(8, w // 3), 2.6), 0.4, 4.2)
    step = 9
    for y in range(step // 2 + 2, h - 4, step):
        for x in range((w % step) // 2 + step // 2, w - 2, step):
            tone[y:y + 3, x - 1:x + 2] = [[13, 15, 13], [14, 13, 12], [11, 11, 10.4]]
    tone[0] = tone[:, 0] = tone[:, -1] = 0.3
    return tone


def folds(count=5, base=3.2, sway=1.3, hem=None):
    """늘어진 천의 주름. hem 은 (몫, 색 번호) 로 아랫단을 다른 색으로 댄다."""
    def paint(rng, h, w):
        x = np.arange(w)[None] / w
        y = np.linspace(0, 1, h)[:, None]
        tone = np.clip(base + sway * np.sin(2 * np.pi * count * x + np.sin(y * 3) * 0.8) + (smooth(rng, h, w, 6) - 0.5) * 0.8, 0.3, 5)
        if hem:
            tone = np.where(y > 1 - hem[0], hem[1] * 10 + tone, tone)
        return tone
    return paint


def stripes(count, colors=2, base=3.2):
    """세로 줄무늬 차양."""
    def paint(rng, h, w):
        k = (np.arange(w) * count // w) % colors
        tone = np.clip(base + (smooth(rng, h, w, 9) - 0.5) * 0.7 - np.linspace(0, 1, h)[:, None] ** 6 * 1.2, 0, 5)
        return tone + k[None] * 10
    return paint


def carved(mask, base=3.0):
    """돌이나 나무에 새긴 무늬. 두른 테 안에 돋을새김이 든다."""
    def paint(rng, h, w):
        tone = smoothstone(base)(rng, h, w)
        if min(h, w) > 12:
            tone[3, 3:-3] = tone[3:-3, 3] = 1.2
            tone[-4, 3:-3] = tone[3:-3, -4] = 4.6
        up = np.zeros((h, w))
        put(up, mask, 5, h - 5, 5, w - 5, 1, keep=True)
        on = up > 0
        rim = on & ~np.roll(on, 1, 0) | on & ~np.roll(on, 1, 1)
        drop = ~on & (np.roll(on, 1, 0) | np.roll(on, 1, 1))
        return np.where(on, base + 0.5 + up * 0.35, tone) + rim * 1.0 - drop * 1.8
    return paint


def put(tone, mask, y0, y1, x0, x1, shift, keep=False):
    """무늬(0 은 빈 곳, 1~5 는 단)를 칸 안에 비율을 지켜 앉힌다."""
    h, w = y1 - y0, x1 - x0
    if h < 4 or w < 4:
        return
    k = min(h / mask.shape[0], w / mask.shape[1])
    a, b = max(1, int(mask.shape[0] * k)), max(1, int(mask.shape[1] * k))
    ys, xs = (np.arange(a) / k).astype(int).clip(0, mask.shape[0] - 1), (np.arange(b) / k).astype(int).clip(0, mask.shape[1] - 1)
    part = mask[ys][:, xs]
    oy, ox = y0 + (h - a) // 2, x0 + (w - b) // 2
    spot = tone[oy:oy + a, ox:ox + b]
    spot[part > 0] = part[part > 0] + (0 if keep else shift)


def plum(size=25):
    """다섯 잎 매화."""
    y, x = np.mgrid[0:size, 0:size] / (size - 1) * 2 - 1
    out = np.zeros((size, size))
    for k in range(5):
        a = -math.pi / 2 + k * 2 * math.pi / 5
        r = np.hypot(x - math.cos(a) * 0.55, y - math.sin(a) * 0.55)
        out = np.where(r < 0.40, 4.6 - r * 2.0, out)
    r = np.hypot(x, y)
    return np.where(r < 0.16, 2.2, np.where((r < 0.42) & (np.abs(np.cos(np.arctan2(y, x) * 2.5 + 0.9)) > 0.96), 2.6, out))


def lotus(high=20, wide=36):
    """연꽃 — 겹친 꽃잎."""
    y, x = np.mgrid[0:high, 0:wide]
    x, y = (x - (wide - 1) / 2) / (wide / 2), (high - 1 - y) / (high - 1)
    out = np.zeros((high, wide))
    for turn, long_ in ((1.30, .95), (-1.30, .95), (0.95, .95), (-0.95, .95), (0.55, .92), (-0.55, .92), (0, 1.0)):
        along, side = x * math.sin(turn) + y * math.cos(turn) * 1.0, x * math.cos(turn) - y * math.sin(turn)
        leaf = np.abs(side) < 0.21 * np.sin(np.pi * np.clip(along / long_, 0, 1) ** 0.8) + 0.0
        rim = leaf & (np.abs(side) > 0.21 * np.sin(np.pi * np.clip(along / long_, 0, 1) ** 0.8) - 0.055)
        out = np.where(leaf, np.where(rim, 1.6, 2.9 + along * 2.0), out)
    return out


def fret(repeat=1):
    """뇌문 — 네모난 소용돌이."""
    one = np.array([[c == '#' for c in row] for row in ('########.', '#......#.', '#.####.#.', '#.#..#.#.', '#.#.##.#.', '#.#....#.', '#.######.', '#........')])
    return np.tile(one, (1, repeat)) * 4.0


def cloud(high=13, wide=40):
    """당초 — 가운데 꽃에서 양쪽으로 뻗는 덩굴."""
    out = np.zeros((high, wide))
    x = np.arange(wide)
    for phase, tone in ((0, 4.2), (math.pi, 3.2)):
        y = ((np.sin(x / wide * 4 * math.pi + phase) * 0.36 + 0.5) * (high - 1)).round().astype(int)
        out[y, x] = tone
        out[np.clip(y + 1, 0, high - 1), x] = tone - 1
    yy, xx = np.mgrid[0:high, 0:wide]
    r = np.hypot((yy - (high - 1) / 2) / (high / 2), (xx - (wide - 1) / 2) / (high / 2))
    return np.where(r < 1.0, np.where(r < 0.3, 2.0, 4.6 - r), out)


# ─────────────── 덩어리 ───────────────

class Model:
    def __init__(self, seed=7):
        self.rng = np.random.default_rng(seed)
        self.ghosts, self.fires = [], []      # 지울 불꽃 · 피울 자리
        self.thrifty = False              # 켜면 뒤를 보는 면과 잔 서까래를 덜고 기와를 세 면으로 접는다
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

    @contextlib.contextmanager
    def burning(self, smoke=False):
        """이 안에서 지은 불꽃은 크기를 맞추는 데만 쓰고 지운다. 그 자리에 게임이 타오르는 불(Blaze.cs)을 피운다. smoke 는 자리도 남기지 않는다."""
        first = len(self.faces)
        yield
        self.ghosts.append((first, len(self.faces), smoke))

    def blaze(self, x, y, z, tall):
        """다 지은 뒤의 자리에 불을 피운다."""
        self.fires.append((x, y, z, tall))

    def put_out(self):
        for first, last, smoke in reversed(self.ghosts):
            points = np.vstack([f[0] for f in self.faces[first:last]])
            low, high = points.min(0), points.max(0)
            if not smoke:
                self.blaze((low[0] + high[0]) / 2, low[1], (low[2] + high[2]) / 2, high[1] - low[1])
            del self.faces[first:last]
        self.ghosts = []

    @contextlib.contextmanager
    def moved(self, x=0.0, y=0.0, z=0.0):
        """이 안에서 지은 것을 통째로 옮긴다."""
        first = len(self.faces)
        yield
        for corners, _, _, _ in self.faces[first:]:
            for c in corners:
                c += (x, y, z)

    def part_flush(self, gap=0.004):
        """같은 평면에서 겹친 면은 구우면 까매지고 게임에서는 깜박인다. 작은 쪽을 gap 만큼 앞으로 띄운다."""
        def inside(corners, spots, axes):
            sides = []
            for k in range(4):
                a, b = corners[k][axes], corners[(k + 1) % 4][axes]
                sides.append((b[0] - a[0]) * (spots[:, 1] - a[1]) - (b[1] - a[1]) * (spots[:, 0] - a[0]))
            sides = np.array(sides)
            return (sides >= -1e-9).all(0) | (sides <= 1e-9).all(0)

        for _ in range(3):
            groups, moved = {}, set()
            for i, face in enumerate(self.faces):
                c = np.array(face[0])
                out = np.cross(c[2] - c[0], c[1] - c[3])
                size = np.linalg.norm(out)
                if size < 1e-7:
                    continue
                out = out / size
                if out @ np.sum(face[1], axis=0) < 0:
                    out = -out
                if out[2] > 0.3 or out[1] < -0.3:          # 뒤와 밑은 보이지 않는다
                    continue
                groups.setdefault(tuple(np.round(out, 2) + 0.0), []).append((out @ c[0], size, i, c, out))
            for out, items in groups.items():
                items.sort(key=lambda t: t[0])
                axes = [a for a in range(3) if a != int(np.argmax(np.abs(out)))]
                for k, (da, size_a, ia, a, na) in enumerate(items):
                    for db, size_b, ib, b, nb in items[k + 1:]:
                        if db - da > 0.0008:
                            break
                        low = np.maximum(a[:, axes].min(0), b[:, axes].min(0))
                        high = np.minimum(a[:, axes].max(0), b[:, axes].max(0))
                        if (high - low).min() < 0.008 or ia in moved or ib in moved:
                            continue
                        spots = np.stack(np.meshgrid(*[np.linspace(l, h, 9)[1:-1] for l, h in zip(low, high)]), -1).reshape(-1, 2)
                        if not (inside(a, spots, axes) & inside(b, spots, axes)).any():
                            continue
                        which, way = (ia, na) if size_a < size_b else (ib, nb)
                        moved.add(which)
                        for corner in self.faces[which][0]:
                            corner += way * gap
            if not moved:
                break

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
                if self.thrifty and -math.cos((a + b) / 2) > 0.62:
                    continue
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

    def rib(self, line, reach, wide, ramp, row=0.30, radius=0.092, patch=None, skip=None):
        """수키와 한 줄. line(d) 는 비탈을 거슬러 오르는 점, wide 는 가로 방향."""
        rows = max(1, math.ceil(reach / row - 0.15))
        for k in range(rows):
            d0, d1 = k * row, min(reach, (k + 1) * row)
            if d1 - d0 < 0.04 or (skip and skip((d0 + d1) / 2)):
                continue
            a, b = line(d0), line(d1)
            up = np.cross(b - a, wide)
            up = up if up[1] > 0 else -up
            up /= np.linalg.norm(up)
            tint = patch[0] if patch and self.rng.random() < patch[1] else ramp
            sheet = self.sheet(radius * 2.7, np.linalg.norm(b - a), tint, tile_rib)
            cuts = 3 if self.thrifty else 4
            for s in range(cuts):
                t0, t1 = math.pi * s / cuts, math.pi * (s + 1) / cuts
                n0, n1 = -wide * math.cos(t0) + up * math.sin(t0), -wide * math.cos(t1) + up * math.sin(t1)
                lip = up * 0.035
                self.quad([a + n0 * radius + lip, b + n0 * radius * 0.86, b + n1 * radius * 0.86, a + n1 * radius + lip], [n0 + up * 0.15, n0 + up * 0.15, n1 + up * 0.15, n1 + up * 0.15],
                          ramp, tile_rib, sheet, ((s / cuts, 0), (s / cuts, 1), ((s + 1) / cuts, 1), ((s + 1) / cuts, 0)))
        # 막새 — 처마 끝의 둥근 마구리
        if skip and skip(0.0):
            return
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

    def straw(self, line, lo, hi, reach, wide, full, ramp, patch=None, layers=3, step=0.10):
        """이엉 — 두툼한 겹을 아래에서 위로 덮고, 겹마다 끝을 들쭉날쭉하게 늘어뜨린다."""
        rng, count = self.rng, max(4, round((hi - lo) / 0.30))

        def lay(at, d0, d1, rise0, rise1, w0, w1, paint, sway=0.0):
            a, b = line(at, d0), line(at, d1)
            up = np.cross(b - a, wide)
            up = (up if up[1] > 0 else -up) / np.linalg.norm(up)
            a, b = a + up * rise0 + wide * sway, b + up * rise1
            self.quad([a - wide * w0, b - wide * w1, b + wide * w1, a + wide * w0], up, ramp, paint)
        for k in range(layers):
            low, high = full * k / layers - (0.10 if k == 0 else 0), full * (k + 1.15) / layers
            for i in range(count):
                w = (hi - lo) / count / 2
                at = lo + w * (2 * i + 1)
                d1 = min(max(reach(at - w), reach(at + w)), high)
                if d1 - low > 0.06:
                    lay(at, low, d1, 0.14, 0.03, w, w, sheaf)
            tips = max(4, round((hi - lo) / step))
            for row in (0, 1):
                for i in range(tips):
                    at = lo + (hi - lo) * np.clip((i + 0.5 + (rng.random() - 0.5) * 0.6 + row * 0.5) / tips, 0, 1)
                    d0 = low - (0.15 - row * 0.07) + rng.random() * 0.11
                    d1 = min(reach(at) + 0.05, low + 0.13 + row * 0.05)
                    if d1 - d0 > 0.09:
                        lay(at, d0, d1, 0.13 + row * 0.02, 0.125 + row * 0.012, 0.022, 0.075, strand(3.2 + rng.random() * 0.9), (rng.random() - 0.5) * 0.10)

    def shingle(self, line, lo, hi, reach, wide, full, ramp, patch=None, row=0.52, step=0.25):
        """너와 — 넓적한 널을 비늘처럼 덮는다."""
        rng, count, rows = self.rng, max(3, round((hi - lo) / step)), max(1, round(full / row))
        for k in range(rows):
            for i in range(count):
                at = lo + (hi - lo) * (i + 0.5) / count
                d0, d1 = full * k / rows - rng.random() * 0.05, min(reach(at), full * (k + 1.1) / rows)
                if d1 - d0 < 0.06:
                    continue
                a, b = line(at, d0), line(at, d1)
                up = np.cross(b - a, wide)
                up = (up if up[1] > 0 else -up) / np.linalg.norm(up)
                w, tint = (hi - lo) / count / 2 - 0.006, patch[0] if patch and rng.random() < patch[1] else ramp
                a0, a, b = a - up * 0.02, a + up * (0.055 + rng.random() * 0.02), b + up * 0.012
                paint = shake(1.8 + rng.random() * 1.0)
                self.quad([a - wide * w, b - wide * w, b + wide * w, a + wide * w], up, tint, paint)
                self.quad([a0 - wide * w, a - wide * w, a + wide * w, a0 + wide * w], line(at, 0) - line(at, 0.1), tint, flat(1.2))

    def many_roof(self, x, z, count, wide, top, low, rise, lift=0.3, ramp='teal', trim=None, tip=None, gap=0.28, row=0.30, radius=0.085, wood='wood', hip=(0.07, 0.14)):
        """모임지붕 — count 각. wide · top 은 가운데에서 귀까지의 길이(처마 · 꼭대기). 앞면이 정면을 본다."""
        half = math.pi / count
        side, reach = math.tan(half), (wide - top) * math.cos(half)
        near = wide * math.cos(half)
        shade = lambda rng, h, w: beam(rng, h, w, 3.3)

        def bend(t, s):
            return low + rise * (0.62 * t + 0.38 * t * t) + lift * min(1.2, abs(s)) ** 4 * (1 - t) ** 2
        for k in range(count):
            a = 2 * half * k
            out, along = np.array((math.sin(a), 0, -math.cos(a))), np.array((math.cos(a), 0, math.sin(a)))

            def line(q, d):
                p = np.array((x, 0, z)) + out * (near - d) + along * q
                p[1] = bend(d / reach, q / max(1e-6, (near - d) * side))
                return p
            edge = near * side
            if out[2] < 0.6:
                ribs = max(3, round(edge * 2 / gap))
                for i in range(ribs):
                    q = -edge + edge * 2 * (i + 0.5) / ribs
                    self.rib(lambda d: line(q, d), max(0.05, min(reach, near - abs(q) / side)), along, ramp, row, radius)
            for j in range(5):
                for i in range(6):
                    pts = []
                    for di, dj in ((0, 0), (0, 1), (1, 1), (1, 0)):
                        d = reach * (j + dj) / 5
                        pts.append(line((-1 + 2 * (i + di) / 6) * (near - d) * side, d) - np.array((0, 0.01, 0)))
                    self.quad(pts, out + np.array((0, 1, 0)), ramp, tile_bed)
            for i in range(6):
                a0, b0 = line(-edge + edge * i / 3, 0), line(-edge + edge * (i + 1) / 3, 0)
                drop = np.array((0, -0.10, 0))
                self.quad([a0 + drop, a0, b0, b0 + drop], out, wood, beam)
                self.quad([a0 + drop - out * 0.6 + np.array((0, 0.05, 0)), a0 + drop, b0 + drop, b0 + drop - out * 0.6 + np.array((0, 0.05, 0))], (0, -1, 0), 'dark', flat(1.4))
            c = a + half
            away = np.array((math.sin(c), 0, -math.cos(c)))
            path = [np.array((x, bend(t, 1.0) + 0.03, z)) + away * (wide + (top - wide) * t) for t in np.linspace(0, 1, 7)]
            across = (away[2], 0, -away[0])
            horn = [path[0] + away * p * hip[1] / 0.14 + np.array((0, q * hip[1] / 0.14, 0)) for p, q in ((0.24, 0.30), (0.21, 0.16), (0.12, 0.06))]
            self.sweep(horn + path[:1], hip[0] * 1.05, hip[1] * 1.05, tip or trim or ramp, shade, across)
            self.sweep(path, hip[0], hip[1], trim or ramp, shade, across)
        return bend(1.0, 0.0)

    def roof(self, eave, top, front, ridge, middle, low, rise, lift=0.35, ramp='teal', gap=0.30, row=0.30, ribs_behind=False,
             gable=1.0, cover='tile', trim=None, wood='wood', tip=None, radius=0.092, ends=True, patch=None, gable_wall=None, hip=(0.085, 0.17), horn=1.0, holes=(), fine=1.0):
        """우진각 지붕(또는 층 사이의 눈썹지붕).

        gable 옆 비탈이 올라가는 데까지의 몫 — 1 우진각 · 0.5 쯤 팔작 · 0 맞배(이때 top 은 eave 와 같다). cover 는 tile · straw · shingle.
        trim 마루의 색, tip 처마 귀에 솟은 뿔의 색(없으면 조금 들리기만 한다), horn 그 크기, holes (x0, x1, 아래, 위 0~1) 기와가 빠져 서까래가 드러난 자리, fine 처마 두께의 배율(작은 지붕), patch (색, 몫) 바랜 기와, ends 가 아니면 양 끝이 이웃과 이어진다.

        eave · top 처마와 꼭대기의 반너비, front 앞 처마의 z, ridge 앞 비탈이 끝나는 z, middle 집 한가운데의 z, low 처마 높이, rise 비탈이 오르는 높이.
        """
        run, side_run, deep = ridge - front, eave - top, middle - front
        trim = trim or ramp

        def half_at(t):
            return eave - side_run * (min(1.0, t / gable) if gable else 0.0)

        def bend(t, s):
            return low + rise * (0.68 * t + 0.32 * t * t) + lift * abs(s) ** 5 * (1 - t) ** 2

        def on_front(x, d):
            t = d / run
            return np.array((x, bend(t, x / max(1e-6, half_at(t))), front + d))

        def on_side(z, d, sign):
            t = d / side_run * gable
            return np.array((sign * (eave - d), bend(t, (z - middle) / max(1e-6, deep - run * t)), z))

        def reach_x(x):
            return min(run, (eave - abs(x)) / side_run * run * gable) if side_run > 0 and abs(x) > top else run

        def reach_z(z):
            return min(side_run, (deep - abs(z - middle)) / (run * gable) * side_run)

        right, inward = np.array((1.0, 0, 0)), np.array((0, 0, 1.0))
        if cover == 'tile':
            across = max(3, round(eave * 2 / gap))
            cell = eave * 2 / across
            for i in range(across):
                x = -eave + cell * (i + 0.5)
                self.rib(lambda d: on_front(x, d), reach_x(x), right, ramp, row, radius, patch, (lambda d, n=(i * 7 % 5 - 2) * 0.05: any(a < x < b and p - n * (p > 0.05) < d / run < q + n for a, b, p, q in holes)) if holes else None)
            along = max(3, round(deep * 2 / gap)) if side_run > 0 else 0
            for i in range(along):
                z = front + deep * 2 / along * (i + 0.5)
                for sign in (-1, 1):
                    self.rib(lambda d: on_side(z, d, sign), reach_z(z), inward, ramp, row, radius, patch)
        else:
            lay = self.straw if cover == 'straw' else self.shingle
            lay(on_front, -eave, eave, reach_x, right, run, ramp, patch)
            for sign in (-1, 1) if side_run > 0 else ():
                lay(lambda z, d: on_side(z, d, sign), front, middle * 2 - front, reach_z, inward, side_run, ramp, patch)

        for a, b, p, q in holes:
            def bare(x, t, lift_):
                return on_front(x, run * t) + np.array((0, lift_, 0))
            jag = [p + (q - p) * k / 4 for k in range(5)]
            for t0, t1 in zip(jag, jag[1:]):
                c, d = a - 0.10 + self.rng.random() * 0.16, b + 0.10 - self.rng.random() * 0.16
                self.quad([bare(c, t0, .02), bare(c, t1, .02), bare(d, t1, .02), bare(d, t0, .02)], (0, 1, -0.6), 'night', flat(0.5))
            for x in np.arange(a + 0.2, b, 0.42):
                self.log(bare(x, p - 0.02, .05), bare(x + 0.05, q + 0.02, .05), 0.045, 'wood', sides=5)
            for t in np.arange(p + 0.08, q, 0.17):
                self.log(bare(a - 0.12 * self.rng.random(), t, .11), bare(b + 0.12 * self.rng.random(), t + 0.02, .10), 0.04, 'wood', sides=5)

        # 암키와 바닥 — 골. 뒤 비탈은 그늘을 드리우는 몫만 한다.
        steps, cuts = 6, 12
        under = tile_bed if cover == 'tile' else flat(1.0)
        climb = [j / steps for j in range(steps + 1)]
        if 0 < gable < 1:
            climb = sorted(set(climb + [gable]))
        for back in (False, True):
            for j in range(len(climb) - 1):
                for i in range(cuts):
                    pts = []
                    for (di, dj) in ((0, 0), (0, 1), (1, 1), (1, 0)):
                        t = climb[j + dj]
                        x = (-1 + 2 * (i + di) / cuts) * half_at(t)
                        p = on_front(x, run * t)
                        if back:
                            p[2] = 2 * middle - p[2]
                        pts.append(p - np.array((0, 0.01, 0)))
                    self.quad(pts if not back else pts[::-1], (0, 1, 0.6 if back else -0.6), ramp, under if not back else flat(1.5))
        for sign in (-1, 1) if side_run > 0 else ():
            for j in range(steps):
                for i in range(cuts // 2):
                    pts = []
                    for (di, dj) in ((0, 0), (0, 1), (1, 1), (1, 0)):
                        t = (j + dj) / steps
                        z = middle + (-1 + 2 * (i + di) / (cuts // 2)) * (deep - run * t * gable)
                        pts.append(on_side(z, side_run * t, sign) - np.array((0, 0.01, 0)))
                    self.quad(pts, (sign, 1, 0), ramp, under)


        # 처마 밑 — 평고대와 서까래
        for i in range(cuts * 2):
            x0, x1 = -eave + eave * i / cuts, -eave + eave * (i + 1) / cuts
            a, b = on_front(x0, 0), on_front(x1, 0)
            drop = np.array((0, -0.13 * fine, 0.02))
            self.quad([a + drop, a, b, b + drop], (0, 0, -1), wood, beam)
            inner = np.array((0, 0.06, 0.75 * fine))
            self.quad([a + drop + inner, a + drop, b + drop, b + drop + inner], (0, -1, 0), 'dark', flat(1.4))
        count = max(2, round(eave * 2 / (0.62 if self.thrifty else 0.44))) if fine > 0.6 else 0
        for i in range(count):
            x = -eave * 0.95 + eave * 1.9 * i / (count - 1)
            p = on_front(x, 0.02)
            self.box(x - 0.045, x + 0.045, p[1] - 0.24, p[1] - 0.13, p[2] + 0.06, p[2] + 0.6, wood, beam, 'b')
        for sign in (-1, 1) if side_run > 0 else ():
            for i in range(cuts):
                z0, z1 = front + deep * 2 * i / cuts, front + deep * 2 * (i + 1) / cuts
                a, b = on_side(z0, 0, sign), on_side(z1, 0, sign)
                drop = np.array((0, -0.13 * fine, 0))
                self.quad([a + drop, a, b, b + drop], (sign, 0, 0), wood, beam)

        # 내림마루 — 귀에서 들린다
        shade = lambda rng, h, w: beam(rng, h, w, 3.3)
        for sign in (-1, 1) if ends and side_run > 0 and cover != 'straw' else ():
            for back in (1, -1):
                path = [np.array((sign * (eave - side_run * t), bend(t * gable, 1.0) + 0.04, middle - back * (deep - run * t * gable))) for t in np.linspace(0, 1, 9)]
                away = path[0] - path[2]
                away[1] = 0
                away /= np.linalg.norm(away)
                side = (away[2], 0, -away[0])
                if tip:                                 # 처마 귀에서 하늘로 솟는 뿔
                    curl = [path[0] + away * a * horn + np.array((0, b * horn, 0)) for a, b in ((0.46, 0.62), (0.44, 0.44), (0.34, 0.24), (0.18, 0.09))]
                    self.sweep(curl + path[:1], hip[0] * 1.05, hip[1] * 1.05, tip, shade, side)
                else:
                    path = [path[0] + away * 0.30 * horn + np.array((0, 0.24 * horn, 0)), path[0] + away * 0.16 * horn + np.array((0, 0.09 * horn, 0))] + path
                self.sweep(path, hip[0], hip[1], trim, shade, side)
        if gable < 1:                                   # 합각 — 옆 비탈 위에 남는 세모 벽
            flatten = gable_wall or ('dark', lambda rng, h, w: planks(rng, h, w, 9, 2.2))
            for sign in (-1, 1) if ends else ():
                rungs = np.linspace(gable, 1, 7)
                at = sign * (top - 0.11)
                for t0, t1 in zip(rungs, rungs[1:]):
                    a, b, c, d = middle - deep + run * t0, middle - deep + run * t1, middle + deep - run * t1, middle + deep - run * t0
                    foot = bend(gable, 0) - (0.40 if gable else 0.05)
                    for p, q, y0, y1 in ((a, b, bend(t0, 0.96), bend(t1, 0.96)), (d, c, bend(t0, 0.96), bend(t1, 0.96))):
                        self.quad([(at, foot, p), (at, y0 - 0.04, p), (at, y1 - 0.04, q), (at, foot, q)], (sign, 0, 0), *flatten)
                if ridge < middle:
                    self.quad([(at, bend(gable, 0) - 0.40, ridge), (at, bend(1, 0) - 0.04, ridge), (at, bend(1, 0) - 0.04, 2 * middle - ridge), (at, bend(gable, 0) - 0.40, 2 * middle - ridge)], (sign, 0, 0), *flatten)
                if cover != 'straw':
                    for back in (1, -1):
                        path = [np.array((sign * (top - 0.02), bend(t, 1.0) + 0.05, middle - back * (deep - run * t))) for t in np.linspace(max(0, gable - 0.06), 1, 7)]
                        self.sweep(path, hip[0], hip[1] * 1.15, trim, shade, (1, 0, 0))
        return bend(1.0, 0.0)

    def ridge(self, half, y, z, ramp='teal', tip=None, size=1.0, ends='curl', band=None, fine=1.0):
        """용마루와 양 끝의 치미. ends 는 curl(말린 꼬리) · block(네모 망와) · None, band 는 아랫단의 색."""
        shade = lambda rng, h, w: beam(rng, h, w, 3.4)
        self.box(-half, half, y - 0.06 * fine, y + 0.14 * fine, z - 0.11 * fine, z + 0.11 * fine, band or ramp, shade, 'b')
        self.box(-half - 0.03, half + 0.03, y + 0.14 * fine, y + 0.23 * fine, z - 0.14 * fine, z + 0.14 * fine, ramp, shade, 'b')
        tip = tip or ramp
        if ends == 'block':
            for sign in (-1, 1):
                self.box(sign * half - 0.15 * size, sign * half + 0.15 * size, y - 0.12 * fine, y + 0.34 * size, z - 0.17 * fine, z + 0.17 * fine, tip, shade, 'b')
                self.box(sign * half - 0.19 * size, sign * half + 0.19 * size, y + 0.34 * size, y + 0.46 * size, z - 0.21 * fine, z + 0.21 * fine, tip, shade, 'b')
        for sign in (-1, 1) if ends == 'curl' else ():
            curl = [(-0.10, 0.0, .15), (0.12, 0.02, .16), (0.27, 0.13, .15), (0.35, 0.29, .13), (0.33, 0.45, .10), (0.24, 0.55, .06), (0.14, 0.57, .02)]
            spine = [np.array((sign * (half + dx * size), y + 0.08 + dy * size, z)) for dx, dy, _ in curl]
            sides = []
            for k, at in enumerate(spine):
                way = spine[min(k + 1, len(spine) - 1)] - spine[max(k - 1, 0)]
                out = np.array((way[1], -way[0], 0.0)) / np.linalg.norm(way) * curl[k][2] * size * sign
                sides.append((at + out, at - out))
            deep = np.array((0, 0, 0.11))
            for (o0, i0), (o1, i1) in zip(sides, sides[1:]):
                self.quad([i0 - deep, o0 - deep, o1 - deep, i1 - deep], (0, 0, -1), tip, shade)
                self.quad([o0 - deep, o0 + deep, o1 + deep, o1 - deep], (o0 + o1) / 2 - (i0 + i1) / 2, tip, shade)
                self.quad([i0 - deep, i0 + deep, i1 + deep, i1 - deep], (i0 + i1) / 2 - (o0 + o1) / 2, tip, shade)

    # ─────────────── 벽 ───────────────

    def post(self, x, z, y0, y1, half=0.13, foot=True, ramp='wood', base='stone'):
        if foot:
            self.box(x - half - 0.07, x + half + 0.07, y0, y0 + 0.20, z - half - 0.07, z + half + 0.07, base, stone)
            y0 += 0.20
        self.box(x - half, x + half, y0, y1, z - half, z + half, ramp, beam, 'bdt')

    def window(self, x0, x1, y0, y1, z, leaves=2, frame='dark', sill='wood', glass='lattice', paint=lattice):
        """벽에서 물러난 종이창. 둘레와 문살 사이에 실제로 깊이가 있다."""
        edge, sink = 0.09, 0.09
        self.box(x0, x1, y1 - edge, y1, z - 0.05, z + sink, frame, beam, 'b')
        self.box(x0 - 0.05, x1 + 0.05, y0 - 0.05, y0 + edge, z - 0.11, z + sink, sill, beam, 'b')
        for k in range(leaves + 1):
            x = x0 + (x1 - x0 - edge) * k / leaves
            self.box(x, x + edge, y0 + edge, y1 - edge, z - 0.03, z + sink, frame, beam, 'btd')
        for k in range(leaves):
            a = x0 + (x1 - x0 - edge) * k / leaves + edge
            b = x0 + (x1 - x0 - edge) * (k + 1) / leaves
            self.quad([(a, y0 + edge, z + sink), (a, y1 - edge, z + sink), (b, y1 - edge, z + sink), (b, y0 + edge, z + sink)], (0, 0, -1), glass, paint)

    def wall(self, x0, x1, y0, y1, z, hole=None, ramp='plaster', paint=plaster):
        """회벽. hole 은 (x0, x1, y0, y1) 의 뚫린 곳."""
        if hole is None:
            self.quad([(x0, y0, z), (x0, y1, z), (x1, y1, z), (x1, y0, z)], (0, 0, -1), ramp, paint)
            return
        a, b, c, d = hole
        for p in ((x0, a, y0, y1), (b, x1, y0, y1), (a, b, y0, c), (a, b, d, y1)):
            if p[1] - p[0] > 0.01 and p[3] - p[2] > 0.01:
                self.wall(p[0], p[1], p[2], p[3], z, None, ramp, paint)

    def lamp(self, x, y, z, size=0.21, shell='red', cap='gold', tail='red'):
        self.box(x - 0.012, x + 0.012, y, y + 0.35, z - 0.012, z + 0.012, 'dark', flat(1), 'btd')
        s = size
        self.lathe(x, z, [(y - 0.08, s * 0.5), (y, s * 0.5)], cap, flat(3))
        self.lathe(x, z, [(y - 0.08 - s * 1.75, s * 0.5), (y - 0.08 - s * 1.4, s * 0.92), (y - 0.08 - s * 0.88, s * 1.08), (y - 0.08 - s * 0.35, s * 0.92), (y - 0.08, s * 0.5)], shell, lantern, 10)
        self.lathe(x, z, [(y - 0.08 - s * 2.05, s * 0.46), (y - 0.08 - s * 1.75, s * 0.5)], cap, flat(3))
        self.box(x - 0.045, x + 0.045, y - 0.5 - s * 2.05, y - 0.08 - s * 2.05, z - 0.02, z + 0.02, tail, beam, 'btd')

    def rail(self, x0, x1, y, z, tall=0.62, posts=7, across=True, wood='wood', slat='dark', knob=None):
        """난간. across 가 아니면 z 를 따라 간다(x0 · x1 이 z 의 범위, z 가 x)."""
        def put(a, b, y0, y1, half, ramp=wood, skip='bd'):
            if across:
                self.box(a, b, y0, y1, z - half, z + half, ramp, beam, skip)
            else:
                self.box(z - half, z + half, y0, y1, a, b, ramp, beam, 'd')
        for k in range(0 if across else 1, posts):
            x = x0 + (x1 - x0) * k / (posts - 1)
            end = k in (0, posts - 1)
            r = 0.085 if end else 0.06
            put(x - r, x + r, y, y + tall + (0.16 if end else 0.05), r)
            put(x - r - 0.02, x + r + 0.02, y + tall + (0.16 if end else 0.05), y + tall + (0.23 if end else 0.10), r + 0.02, knob or wood)
        put(x0, x1, y + tall - 0.09, y + tall, 0.045)
        put(x0, x1, y + tall * 0.58, y + tall * 0.58 + 0.05, 0.03)
        put(x0, x1, y + 0.05, y + 0.12, 0.04)
        count = max(2, round((x1 - x0) / 0.2))
        for k in range(count):
            x = x0 + (x1 - x0) * (k + 0.5) / count
            put(x - 0.022, x + 0.022, y + 0.12, y + tall * 0.58, 0.02, slat, 'btd')

    # ─────────────── 둥근 것 · 늘어진 것 ───────────────

    def coin(self, at, out, r, ramp, paint=disc, sides=8):
        """둥근 마구리."""
        at, out = np.array(at, float), np.array(out, float) / np.linalg.norm(out)
        u = np.cross(out, (0, 1, 0)) if abs(out[1]) < 0.9 else np.array((1.0, 0, 0))
        u /= np.linalg.norm(u)
        v = np.cross(u, out)
        turns = [2 * math.pi * k / sides for k in range(sides)]
        ring, spots = [at + (u * math.cos(q) + v * math.sin(q)) * r for q in turns], [(0.5 + 0.5 * math.cos(q), 0.5 + 0.5 * math.sin(q)) for q in turns]
        sheet = self.sheet(r * 2, r * 2, ramp, paint)
        for k in range(1, sides - 2, 2):
            pick = (0, k, k + 1, k + 2)
            self.quad([ring[j] for j in pick], out, ramp, paint, sheet, [spots[j] for j in pick])

    def log(self, p, q, r, ramp='wood', paint=pole, sides=7, caps=True, thin=1.0):
        """두 점을 잇는 통나무."""
        p, q = np.array(p, float), np.array(q, float)
        axis = (q - p) / np.linalg.norm(q - p)
        a = np.cross(axis, (0, 0, 1.0)) if abs(axis[2]) < 0.9 else np.cross(axis, (0, 1.0, 0))
        a /= np.linalg.norm(a)
        b = np.cross(axis, a)
        sheet = self.sheet(2 * math.pi * r, np.linalg.norm(q - p), ramp, paint)
        for k in range(sides):
            t0, t1 = 2 * math.pi * k / sides, 2 * math.pi * (k + 1) / sides
            n0, n1 = a * math.cos(t0) + b * math.sin(t0), a * math.cos(t1) + b * math.sin(t1)
            self.quad([p + n0 * r, q + n0 * r * thin, q + n1 * r * thin, p + n1 * r], [n0, n0, n1, n1], ramp, paint, sheet, ((k / sides, 0), (k / sides, 1), ((k + 1) / sides, 1), ((k + 1) / sides, 0)))
        if caps:
            self.coin(p, -axis, r, ramp, rings)
            self.coin(q, axis, r * thin, ramp, rings)

    def ball(self, x, y, z, r, ramp, paint=None, sides=8, flat_=1.0):
        rings_ = [(y - math.cos(math.pi * k / 6) * r * flat_, max(0.004, math.sin(math.pi * k / 6) * r)) for k in range(7)]
        self.lathe(x, z, rings_, ramp, paint or flat(3), sides)

    def drape(self, at, across, down, wide, tall, ramp, paint, back=True):
        """늘어진 천. at(u, v) 는 왼아래 (0, 0) 에서 오른위 (1, 1) 까지의 점."""
        grid = [[np.array(at(i / across, j / down), float) for i in range(across + 1)] for j in range(down + 1)]

        def out(j, i):
            n = np.cross(grid[min(down, j + 1)][i] - grid[max(0, j - 1)][i], grid[j][min(across, i + 1)] - grid[j][max(0, i - 1)])
            return n / max(1e-9, np.linalg.norm(n))
        for turn in (1, -1) if back else (1,):
            sheet = self.sheet(wide, tall, ramp, paint)
            for j in range(down):
                for i in range(across):
                    spots = ((j, i), (j + 1, i), (j + 1, i + 1), (j, i + 1))
                    self.quad([grid[a][b] - (out(a, b) * 0.025 if turn < 0 else 0) for a, b in spots], [out(a, b) * turn for a, b in spots], ramp, paint, sheet, [(b / across, a / down) for a, b in spots])

    def hoop(self, x, y, z, r, ramp='gold', wide=0.035):
        """문고리."""
        self.ball(x, y + r, z - 0.02, wide * 1.3, ramp, sides=6)
        for k in range(8):
            a, b = 2 * math.pi * k / 8, 2 * math.pi * (k + 1) / 8
            for r0, r1, out in ((r - wide / 2, r + wide / 2, None),):
                self.quad([(x + math.sin(a) * r0, y + math.cos(a) * r0, z - .03), (x + math.sin(a) * r1, y + math.cos(a) * r1, z - .03), (x + math.sin(b) * r1, y + math.cos(b) * r1, z - .03), (x + math.sin(b) * r0, y + math.cos(b) * r0, z - .03)],
                          (0, 0, -1), ramp, flat(4.2 - 1.4 * (0.5 - 0.5 * math.cos(a + 0.8))))

    def block(self, at, size, turn=0.0, tilt=0.0, lean=0.0, ramp='stone', paint=None):
        """아무렇게나 놓인 네모 덩이. at 은 한가운데, 각도는 도(세로축 · 앞뒤 · 좌우)."""
        first = len(self.faces)
        w, h, d = size
        self.box(-w / 2, w / 2, -h / 2, h / 2, -d / 2, d / 2, ramp, paint or smoothstone(2.8), 'b')
        a, b, c = (math.radians(q) for q in (turn, tilt, lean))
        spin = np.array(((math.cos(a), 0, math.sin(a)), (0, 1, 0), (-math.sin(a), 0, math.cos(a)))) @ np.array(((1, 0, 0), (0, math.cos(b), -math.sin(b)), (0, math.sin(b), math.cos(b)))) @ np.array(((math.cos(c), -math.sin(c), 0), (math.sin(c), math.cos(c), 0), (0, 0, 1)))
        for k in range(first, len(self.faces)):
            corners, normals, sheet, uv = self.faces[k]
            self.faces[k] = ([spin @ p + at for p in corners], [spin @ n for n in normals], sheet, uv)

    def tuft(self, x, y, z, size=0.3, ramp='bronze', blades=7):
        """마른 풀 한 포기."""
        for k in range(blades):
            a = (k / (blades - 1) - 0.5) * 1.9
            tip = np.array((x + math.sin(a) * size, y + math.cos(a) * size * (0.8 + 0.3 * self.rng.random()), z - 0.05 * self.rng.random()))
            w = size * 0.07
            self.quad([(x - w + a * 0.05, y, z), tip - (0.004, 0, 0), tip + (0.004, 0, 0), (x + w + a * 0.05, y, z)], (0, 0.5, -1), ramp, flat(2.4 + self.rng.random() * 1.8))

    # ─────────────── 오려 붙인 조각 ───────────────

    def cut(self, tones, x, y, z, ramp, deep=0.10, size=1.0, flip=False, edge=None, lean=0.0):
        """무늬를 오려 두께를 준 조각(용머리 · 꽃 장식 · 현판). tones 는 도트 한 칸이 한 값, 음수는 뚫린 곳. (x, y) 는 아래 가운데, z 는 앞면."""
        tones = tones[:, ::-1] if flip else tones
        h, w = tones.shape
        self.sheets.append((h, w, ramp, lambda rng, a, b: np.maximum(tones, 0)))
        sheet, cell = len(self.sheets) - 1, size / DENSITY
        left = x - w * cell / 2
        first = ramp.split('|')[0] if edge is None else edge
        rim = self.sheet(0.1, 0.1, first, flat(1.6))
        solid = np.pad(tones >= 0, 1)                          # 이웃 조각에 맞닿은 옆면은 만들지 않는다
        ways = blocks(tones >= 0), [(c, b, r, e) for r, e, c, b in blocks((tones >= 0).T)]
        for r, b, c, e in min(ways, key=len):
            x0, x1, y0, y1 = left + c * cell, left + e * cell, y + (h - b) * cell, y + (h - r) * cell
            za, zb = z + (h - b) * cell * lean, z + (h - r) * cell * lean
            self.quad([(x0, y0, za), (x0, y1, zb), (x1, y1, zb), (x1, y0, za)], (0, 0, -1), ramp, None, sheet, ((c / w, 1 - b / h), (c / w, 1 - r / h), (e / w, 1 - r / h), (e / w, 1 - b / h)))
            if deep and not solid[r + 1:b + 1, c].all():
                self.quad([(x0, y0, za + deep), (x0, y1, zb + deep), (x0, y1, zb), (x0, y0, za)], (-1, 0, 0), first, None, rim)
            if deep and not solid[r + 1:b + 1, e + 1].all():
                self.quad([(x1, y0, za), (x1, y1, zb), (x1, y1, zb + deep), (x1, y0, za + deep)], (1, 0, 0), first, None, rim)
            if deep and not solid[r, c + 1:e + 1].all():
                self.quad([(x0, y1, zb), (x0, y1, zb + deep), (x1, y1, zb + deep), (x1, y1, zb)], (0, 1, 0), first, None, rim)

    # ─────────────── 기둥 · 공포 · 문 ───────────────

    def pillar(self, x, z, y0, y1, r=0.15, ramp='red', collar=None, base='stone', foot=0.22, sides=10):
        """둥근 기둥. collar 는 위아래 띠의 색."""
        if base:
            self.lathe(x, z, [(y0, r + 0.09), (y0 + foot * 0.55, r + 0.09), (y0 + foot * 0.7, r + 0.05), (y0 + foot, r + 0.03)], base, smoothstone(3.2, False), sides)
            y0 += foot * 0.95
        self.lathe(x, z, [(y0, r), (y1, r)], ramp, lacquer, sides)
        if collar:
            self.lathe(x, z, [(y1 - 0.24, r + 0.025), (y1 - 0.04, r + 0.025)], collar, lacquer, sides)
            self.lathe(x, z, [(y0, r + 0.03), (y0 + 0.14, r + 0.03)], collar, lacquer, sides)

    def bracket(self, x, y, z, ramp='wood', trim=None, size=1.0, tiers=3):
        """공포 — 위로 갈수록 넓어지며 처마를 받친다."""
        for k in range(tiers):
            half, out, y0 = (0.09 + 0.10 * k) * size, (0.10 + 0.10 * k) * size, y + 0.11 * k * size
            self.box(x - half, x + half, y0, y0 + 0.075 * size, z - out, z, ramp, beam, 'b')
            if trim:
                for at in (-half, half):
                    self.box(x + at - 0.035 * size, x + at + 0.035 * size, y0 + 0.01, y0 + 0.095 * size, z - out - 0.012, z - out + 0.05, trim, beam, 'bd')
            if k < tiers - 1:
                self.box(x - 0.05 * size, x + 0.05 * size, y0 + 0.075 * size, y0 + 0.11 * size, z - out * 0.8, z, trim or ramp, beam, 'btd')

    def yoke(self, x, y, z, ramp='log', size=1.0, out=0.13):
        """홑공포 — 받침 하나가 두 팔을 벌려 도리를 받친다."""
        s, face = size, lambda rng, h, w: beam(rng, h, w, 3.0)
        self.box(x - 0.07 * s, x + 0.07 * s, y, y + 0.12 * s, z - out * 0.8, z, ramp, face, 'b')
        self.box(x - 0.20 * s, x + 0.20 * s, y + 0.12 * s, y + 0.20 * s, z - out, z, ramp, face, 'b')
        for at in (-0.17, 0, 0.17):
            self.box(x + (at - 0.055) * s, x + (at + 0.055) * s, y + 0.20 * s, y + 0.30 * s, z - out - 0.01, z, ramp, face, 'bd')

    def brace(self, x, y, z, sign, wide, tall, ramp='gold', thick=0.05, steps=5):
        """낙양각 — 기둥과 창방이 만나는 귀의 까치발. (x, y) 는 귀, sign 은 뻗는 쪽."""
        for k in range(steps):
            a, b = sorted((x + sign * wide * k / steps, x + sign * wide * (k + 1) / steps))
            self.box(a, b, y - tall * (1 - k / steps) ** 1.4, y, z - thick, z + thick, ramp, knurl, 'bt')

    def door(self, x0, x1, y0, y1, z, leaves=2, ramp='wood', paint=None, frame='dark', sink=0.10, edge=0.08, ring=None, sill=True):
        """닫힌 문. 문틀이 앞으로 나오고 문짝은 sink 만큼 들어간다."""
        paint = paint or (lambda rng, h, w: planks(rng, h, w, 8, 2.7))
        a, b = x0 - edge - 0.25, x1 + edge + 0.25               # 문틀과 기둥 사이의 틈을 막는 판
        self.quad([(a, y0, z + sink + 0.03), (a, y1 + edge, z + sink + 0.03), (b, y1 + edge, z + sink + 0.03), (b, y0, z + sink + 0.03)], (0, 0, -1), frame, flat(1.6))
        self.box(x0 - edge, x1 + edge, y1, y1 + edge * 1.3, z - 0.05, z + sink, frame, beam, 'b')
        for a in (x0 - edge, x1):
            self.box(a, a + edge, y0, y1, z - 0.04, z + sink, frame, beam, 'btd')
        if sill:
            self.box(x0 - edge, x1 + edge, y0 - 0.02, y0 + 0.07, z - 0.07, z + sink, frame, beam, 'bd')
        for k in range(leaves):
            a, b = x0 + (x1 - x0) * k / leaves, x0 + (x1 - x0) * (k + 1) / leaves
            self.quad([(a, y0, z + sink), (a, y1, z + sink), (b, y1, z + sink), (b, y0, z + sink)], (0, 0, -1), ramp, paint)
        if ring:
            middle, y = (x0 + x1) / 2, y0 + (y1 - y0) * 0.46
            for sign in (-1, 1) if leaves % 2 == 0 else (1,):
                self.hoop(middle + sign * (0.15 if leaves % 2 == 0 else (x1 - x0) * 0.32), y, z + sink, 0.075, ring)

    def flanks(self, half, z0, z1, y0, y1, ramp='plaster', paint=plaster, posts=(), post='wood', beams=(), thick=0.09, foot=False):
        """양 옆벽 — 벽 한 장에 기둥과 띳장을 덧댄다."""
        for sign in (-1, 1):
            self.quad([(sign * half, y0, z1), (sign * half, y1, z1), (sign * half, y1, z0), (sign * half, y0, z0)], (sign, 0, 0), ramp, paint)
            for z in posts:
                self.post(sign * half, z, y0, y1, thick, foot, post)
            for y in beams:
                a, b = sorted((sign * (half - 0.02), sign * (half + 0.05)))
                self.box(a, b, y, y + 0.12, z0, z1, post, beam, 'b')

    # ─────────────── 돌일 ───────────────

    def arch_wall(self, x0, x1, y0, y1, z, middle, half, spring, rise, ramp, paint, steps=10):
        """무지개문이 뚫린 벽. 문은 middle ± half, spring 까지 곧게 서고 거기서 rise 만큼 둥글게 닫힌다."""
        sheet = self.sheet(x1 - x0, y1 - y0, ramp, paint)

        def put_(a, b, low_a, low_b):
            uv = [((p - x0) / (x1 - x0), (q - y0) / (y1 - y0)) for p, q in ((a, low_a), (a, y1), (b, y1), (b, low_b))]
            self.quad([(a, low_a, z), (a, y1, z), (b, y1, z), (b, low_b, z)], (0, 0, -1), ramp, paint, sheet, uv)
        put_(x0, middle - half, y0, y0)
        put_(middle + half, x1, y0, y0)
        turns = [math.pi * k / steps for k in range(steps + 1)]
        for a, b in zip(turns, turns[1:]):
            put_(middle - math.cos(a) * half, middle - math.cos(b) * half, spring + math.sin(a) * rise, spring + math.sin(b) * rise)

    def arch(self, middle, half, y0, spring, rise, z, deep, ramp='stone', thick=0.16, proud=0.06, steps=9):
        """무지개문의 테두리 돌과 안쪽 벽."""
        def at(turn, more, z_):
            return (middle - math.cos(turn) * (half + more), spring + math.sin(turn) * (rise + more), z_)
        paint = smoothstone(3.4)
        for k in range(steps):
            a, b = math.pi * k / steps, math.pi * (k + 1) / steps
            m = (a + b) / 2
            self.quad([at(a, 0, z - proud), at(a, thick, z - proud), at(b, thick, z - proud), at(b, 0, z - proud)], (0, 0, -1), ramp, paint)
            self.quad([at(a, thick, z), at(a, thick, z - proud), at(b, thick, z - proud), at(b, thick, z)], (-math.cos(m), math.sin(m), 0), ramp, flat(3))
            self.quad([at(a, 0, z + deep), at(a, 0, z - proud), at(b, 0, z - proud), at(b, 0, z + deep)], (math.cos(m), -math.sin(m), 0), ramp, bricks(12, 24, 2.0))
        courses = max(1, round((spring - y0) / 0.32))
        for sign in (-1, 1):
            a, b = sorted((middle + sign * half, middle + sign * (half + thick)))
            for k in range(courses):
                self.box(a, b, y0 + (spring - y0) * k / courses, y0 + (spring - y0) * (k + 1) / courses, z - proud, z, ramp, paint, 'btd')
            self.quad([(middle + sign * half, y0, z - proud), (middle + sign * half, spring, z - proud), (middle + sign * half, spring, z + deep), (middle + sign * half, y0, z + deep)], (-sign, 0, 0), ramp, bricks(12, 24, 2.0))

    def stairs(self, x0, x1, z0, z1, y, count, ramp='stone', cheeks=None, paint=None):
        """z0 에서 z1 로 오르는 계단. cheeks 는 소맷돌의 색."""
        paint = paint or stone
        for k in range(count):
            self.box(x0, x1, y * k / count, y * (k + 1) / count, z0 + (z1 - z0) * k / count, z1, ramp, paint, 'bdlr')
        for sign in (-1, 1):
            a, b = sorted(((x0, x1)[sign > 0], (x0, x1)[sign > 0] + sign * 0.18))
            c = cheeks or ramp
            low, high, near = 0.12, y + 0.06, z0 - 0.08
            self.quad([(a, 0, near), (a, low, near), (b, low, near), (b, 0, near)], (0, 0, -1), c, smoothstone())
            self.quad([(a, low, near), (a, high, z1), (b, high, z1), (b, low, near)], (0, z1 - near, near - z1), c, smoothstone(3.6))
            for x, way in ((a, -1), (b, 1)):
                self.quad([(x, 0, z1), (x, high, z1), (x, low, near), (x, 0, near)], (way, 0, 0), c, smoothstone(2.6, False))

    def balustrade(self, x0, x1, y, z, posts=4, tall=0.55, ramp='white', motif=None, across=True, knob=True, knobs=None):
        """돌난간 — 기둥마다 둥근 머리를 얹고 사이에 새긴 판을 끼운다. across 가 아니면 z 를 따라 간다."""
        def put_(a, b, c, d, half, paint):
            if across:
                self.box(a, b, c, d, z - half, z + half, ramp, paint, 'd')
            else:
                self.box(z - half, z + half, c, d, a, b, ramp, paint, 'd')
        panel = carved(motif, 2.8) if motif is not None else smoothstone(2.8)
        for k in range(posts):
            at = x0 + (x1 - x0) * k / (posts - 1)
            put_(at - 0.075, at + 0.075, y, y + tall + 0.10, 0.075, smoothstone(3.2))
            if knob:
                px, pz = (at, z) if across else (z, at)
                self.lathe(px, pz, [(y + tall + 0.10, 0.05), (y + tall + 0.14, 0.085), (y + tall + 0.21, 0.09), (y + tall + 0.27, 0.05), (y + tall + 0.32, 0.005)], knobs or ramp, flat(3.4), 7)
            if k < posts - 1:
                end = x0 + (x1 - x0) * (k + 1) / (posts - 1)
                put_(at + 0.075, end - 0.075, y + 0.03, y + tall - 0.11, 0.035, panel)
                put_(at + 0.075, end - 0.075, y + tall - 0.11, y + tall, 0.06, smoothstone(3.8))

    def stone_eave(self, x, z, count, body, wide, top, y, rise, ramp='stone', cut_=0, horn=1.0):
        """돌탑의 옥개 — 받침 · 얇은 처마 · 깎은 비탈 · 들린 귀. cut_ 는 한 면에 새긴 기왓골의 수(0 이면 민돌)."""
        def slope(rng, h, w):
            tone = np.repeat(np.linspace(2.6, 4.0, h)[:, None], w, 1) + (rng.random((h, w)) - 0.5) * 0.7
            if cut_:
                at = (np.arange(w) + 0.5) / w * cut_ % 1
                tone += np.where(at < 0.16, -1.7, np.where(at < 0.45, 0.7, 0))[None]
                tone[-3:] += 0.6
            return tone
        thick = wide * 0.07
        self.prism(x, z, count, body, wide - 0.01, y - thick * 1.6, y, ramp, flat(1.7))
        self.prism(x, z, count, wide, wide, y, y + thick, ramp, flat(4.0))
        self.prism(x, z, count, wide, top, y + thick, y + rise, ramp, slope, True, True)
        for k in range(count):
            a = 2 * math.pi / count * (k - 0.5)
            away = np.array((math.sin(a), 0, -math.cos(a)))
            at = np.array((x, y, z))
            path = [at + away * (wide + (top - wide) * t) + np.array((0, thick + (rise - thick) * t, 0)) for t in (-0.0, 0.45, 1.0)]
            path = [at + away * wide * (1 + 0.13 * horn) + np.array((0, thick + 0.15 * wide * horn, 0)), at + away * wide * (1 + 0.07 * horn) + np.array((0, thick + 0.05 * wide * horn, 0))] + path
            self.sweep(path, wide * 0.035, wide * 0.06, ramp, lambda rng, h, w: beam(rng, h, w, 3.8, False), (away[2], 0, -away[0]))

    def prism(self, x, z, count, r0, r1, y0, y1, ramp, paint, top=False, behind=False):
        """각기둥(또는 각뿔대). 앞면이 정면을 본다. paint 는 면마다 따로 칠한다."""
        half = math.pi / count

        def at(k, r, y):
            a = 2 * half * k - half
            return (x + math.sin(a) * r, y, z - math.cos(a) * r)
        for k in range(count):
            a = 2 * half * k
            if math.cos(a) < -0.5 and not behind:
                continue
            self.quad([at(k, r0, y0), at(k, r1, y1), at(k + 1, r1, y1), at(k + 1, r0, y0)], (math.sin(a), (r0 - r1) / max(1e-6, y1 - y0), -math.cos(a)), ramp, paint)
        if top:
            for k in range(count):
                self.quad([at(k, r1, y1), (x, y1, z), (x, y1, z), at(k + 1, r1, y1)], (0, 1, 0), ramp, smoothstone(3.4, False))


def rings(rng, h, w):
    """나이테."""
    y, x = np.mgrid[0:h, 0:w]
    r = np.hypot((x + 0.5) / w - 0.5, (y + 0.5) / h - 0.5) * 2
    return np.where(r > 0.86, 1.4, 3.6 + np.sin(r * 9) * 0.7)


def knurl(rng, h, w):
    """금칠한 당초 조각 — 멀리서는 자잘한 돋을새김으로 보인다."""
    y, x = np.mgrid[0:h, 0:w]
    tone = 2.9 + np.where((x // 2 + y // 2) % 3 == 0, 1.3, 0) - np.where((x + y * 2) % 5 == 0, 1.5, 0) + (rng.random((h, w)) - 0.5) * 0.4
    if h > 3 and w > 3:
        tone[0], tone[-1], tone[:, 0], tone[:, -1] = 4.2, 0.6, 3.6, 0.8
    return tone


def blocks(solid):
    """찬 칸들을 네모로 묶는다. (위, 아래, 왼, 오른) 의 목록."""
    (h, w), done, found = solid.shape, np.zeros(solid.shape, bool), []
    for r in range(h):
        for c in range(w):
            if not solid[r, c] or done[r, c]:
                continue
            e = c
            while e < w and solid[r, e] and not done[r, e]:
                e += 1
            b = r + 1
            while b < h and solid[b, c:e].all() and not done[b, c:e].any():
                b += 1
            done[r:b, c:e] = True
            found.append((r, b, c, e))
    return found


def coarse(tones, step=2, ink=0.6):
    """윤곽을 step 칸 단위로 고르고 안의 구멍을 메운다 — 오려 붙인 조각의 면 수가 준다."""
    h, w = (-n % step for n in tones.shape)
    full = np.pad(tones, ((h, 0), (0, w)), constant_values=-1)
    solid = (full >= 0).reshape(full.shape[0] // step, step, -1, step).mean((1, 3)) >= 0.5
    rows, cols = np.maximum.accumulate(solid, 1) & np.maximum.accumulate(solid[:, ::-1], 1)[:, ::-1], np.maximum.accumulate(solid, 0) & np.maximum.accumulate(solid[::-1], 0)[::-1]
    solid = np.kron(solid | (rows & cols), np.ones((step, step), bool))
    return np.where(solid, np.where(full >= 0, full, ink), -1)


def framed(rng, h, w):
    """금테 두른 기둥 받침."""
    tone = 12.6 + knurl(rng, h, w) * 0.4
    if min(h, w) > 10:
        tone[3:-3, 3:-3] = 11.4 + knurl(rng, h - 6, w - 6) * 0.7
        tone[2, 2:-2] = tone[2:-2, 2] = 11
        tone[-3, 2:-2] = tone[2:-2, -3] = 14.4
    tone[0], tone[:, 0], tone[-1], tone[:, -1] = 14.5, 14, 10.4, 10.8
    return tone


# ─────────────── 자리 잡기 ───────────────
# 옛 그림의 높이(m)를 그 깊이에서의 진짜 높이로 옮긴다. 카메라가 31도 내려다보므로 뒤로 물러난 것은 더 높이 보인다.
SIN, COS = math.sin(math.radians(31)), math.cos(math.radians(31))


def up(seen, z=0.0):
    return (seen - z * SIN) / COS


def draft(wide, tall):
    """옛 그림의 도트 자리를 미터로 옮기는 두 자. X(왼쪽에서 몇 칸), Y(위에서 몇 줄, 그 자리의 깊이)."""
    return lambda px: (px - wide / 2) / DENSITY, lambda row, z=0.0: up(tall - row / DENSITY, z)


def fit(eave, ridge, front, pitch=0.75):
    """그림에서 처마가 eave, 용마루가 ridge 높이에 보이는 지붕의 (처마 높이, 오르는 높이, 용마루의 z)."""
    run = (ridge - eave) / (COS * pitch + SIN)
    return up(eave, front), run * pitch, front + run


_CUTS = None


def piece(name):
    """parts.py 가 만들어 둔 글씨와 조각."""
    global _CUTS
    if _CUTS is None:
        _CUTS = np.load(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'houses', 'parts.npz'))
    return _CUTS[name]
