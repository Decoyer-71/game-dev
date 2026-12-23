"""화면 틀 — 먹판 · 종이 · 먹 단추 · 붓 제목 · 아이콘. 붓자국과 아이콘은 GPT 그림(ArtDrafts/raw/ui3), 나머지는 여기서 짓는다.
  python ink_frames.py   → Assets/Resources/Ui/*.png · Fishing/ring.png"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
RAW, OUT = os.path.join(ROOT, 'ArtDrafts', 'raw', 'ui3'), os.path.join(ROOT, 'Assets', 'Resources', 'Ui')
SILVER, GOLD, INK = (168, 166, 160), (206, 164, 82), (11, 10, 10)

def noise(w, h, cells, octaves=4, seed=0, tile=False):
    r = np.random.default_rng(seed); out = np.zeros((h, w)); amp, total = 1., 0
    for o in range(octaves):
        nx = max(1, cells * 2 ** o); ny = max(1, round(nx * h / w)); g = r.random((ny, nx))
        g = np.pad(g, 2, mode='wrap' if tile else 'edge'); sx, sy = w / nx, h / ny
        big = Image.fromarray((g * 255).astype('uint8')).resize((round((nx + 4) * sx), round((ny + 4) * sy)), Image.BICUBIC)
        x, y = round(2 * sx), round(2 * sy); out += np.asarray(big, float)[y:y + h, x:x + w] / 255 * amp; total += amp; amp *= .55
    return out / total

def save(name, rgb, alpha, folder=OUT):
    a = np.dstack([np.broadcast_to(np.asarray(rgb, float), alpha.shape + (3,)), alpha * 255]).clip(0, 255).astype('uint8')
    Image.fromarray(a, 'RGBA').save(os.path.join(folder, name + '.png'), optimize=True)

def key(image):
    """흰 바탕의 먹 → 검은 먹에 투명도만."""
    return np.clip((250 - np.asarray(image.convert('L'), float)) / 236, 0, 1)

def panel():
    """먹판. 가장자리는 붓이 지나간 듯 거칠고, 가운데는 이어 붙여도 무늬가 맞는다."""
    b, mid = 40, 256; n = b * 2 + mid; r = np.random.default_rng(3)
    wave = noise(mid, 4, 10, 4, 5, True)[0]; wave = np.concatenate([wave[-b:], wave, wave[:b]])
    fine = noise(mid, 4, 60, 2, 6, True)[0]; fine = np.concatenate([fine[-b:], fine, fine[:b]])
    ragged = 3 + wave * 9 + fine * 5
    x = np.arange(n); alpha = np.ones((n, n))
    for k, edge in enumerate((x[None], (n - 1 - x)[None], x[:, None], (n - 1 - x)[:, None])):
        shift = np.roll(ragged, k * 31); shift = shift[:, None] if k < 2 else shift[None]
        alpha = np.minimum(alpha, np.clip((edge - shift) / 2.2, 0, 1))
    cloud = noise(mid, mid, 3, 4, 8, True); cloud = np.pad(cloud, b, mode='wrap')
    rgb = np.array([13, 12, 12.]) + (cloud[..., None] - .4) * 16
    save('Panel', rgb, alpha * .95)

def sheet():
    """종이 위에 얹는 옅은 판 — 희끗한 종이에 가는 먹선."""
    n = 64; a = np.full((n, n), .46); rgb = np.full((n, n, 3), 250.)
    d = np.minimum(np.minimum(np.arange(n), n - 1 - np.arange(n))[None], np.minimum(np.arange(n), n - 1 - np.arange(n))[:, None])
    for at, dark, strong in ((0, 40, .75), (1, 40, .35), (5, 60, .22)): rgb[d == at] = dark; a[d == at] = strong
    save('Sheet', rgb, a)

def button(name, line, inner):
    w, h = 360, 88; cloud = noise(w, h, 7, 5, 21); wisp = np.clip((noise(w, h, 5, 5, 22) - .50) * 5, 0, 1)
    rgb = np.array(INK, float) + (cloud[..., None] * 14) + wisp[..., None] * np.array([44, 43, 42.]) * (.9 if inner is None else .6)
    x, y = np.minimum(np.arange(w), w - 1 - np.arange(w))[None], np.minimum(np.arange(h), h - 1 - np.arange(h))[:, None]; d = np.minimum(x, y)
    worn = noise(w, h, 40, 3, 23)
    for at, color, strong in ((0, INK, 1), (1, INK, 1), (2, line, .95), (3, line, .7), *(((7, inner, .55),) if inner else ())):
        s = np.clip(strong * (1.25 - worn * .75), 0, 1)[..., None] * (d == at)[..., None]; rgb = rgb * (1 - s) + np.array(color, float) * s
    corner = (x + y) < 5; alpha = np.where(corner, 0., 1.)
    save(name, rgb, alpha)

def small():
    n = 64; d = np.minimum(np.minimum(np.arange(n), n - 1 - np.arange(n))[None], np.minimum(np.arange(n), n - 1 - np.arange(n))[:, None])
    rgb = np.array([15, 14, 14.]) + noise(n, n, 5, 3, 4)[..., None] * 14; rgb[d == 2] = (206, 198, 178); rgb[d == 3] = (120, 114, 100)
    save('Glyph', rgb, np.full((n, n), .95))
    w, h = 40, 20; x = np.minimum(np.arange(w), w - 1 - np.arange(w))[None]; y = np.minimum(np.arange(h), h - 1 - np.arange(h))[:, None]; d = np.minimum(x, y)
    rgb = np.full((h, w, 3), 14.); rgb[d == 1] = (196, 188, 168); save('Meter', rgb, np.where(d == 1, .95, .82))
    s = 4 * 32; i = Image.new('L', (s, s)); ImageDraw.Draw(i).polygon([(s * .14, s * .12), (s * .92, s * .5), (s * .14, s * .88), (s * .36, s * .5)], fill=255)
    a = np.asarray(i.resize((32, 32), Image.LANCZOS), float) / 255; edge = np.asarray(i.filter(ImageFilter.MaxFilter(13)).resize((32, 32), Image.LANCZOS), float) / 255
    save('Cursor', np.array(GOLD, float) * a[..., None] + np.array(INK, float) * (1 - a[..., None]), edge)
    s = 512; yy, xx = np.mgrid[0:s, 0:s] - s / 2 + .5; r = np.hypot(xx, yy) / (s / 2); a = np.asarray(Image.fromarray((np.clip((1 - r) * 60, 0, 1) * 255).astype('uint8')).resize((128, 128), Image.LANCZOS), float) / 255
    save('disc', (255, 255, 255), a)

def brush():
    im = Image.open(os.path.join(RAW, 'brush.png')).convert('RGB'); a = key(im); rows = (a > .3).sum(1) > 4; bands = []; start = None
    for y, on in enumerate(list(rows) + [False]):
        if on and start is None: start = y
        if not on and start is not None:
            if y - start > 6: bands.append((start, y))
            start = None
    merged = [bands[0]]
    for s, e in bands[1:]:
        if s - merged[-1][1] < 26: merged[-1] = (merged[-1][0], e)
        else: merged.append((s, e))
    print('붓자국', merged)
    def cut(i, name, width):
        s, e = merged[i]; part = a[max(0, s - 3):e + 3]; xs = np.where((part > .15).any(0))[0]; part = part[:, xs.min():xs.max() + 1]
        im = Image.fromarray((part * 255).astype('uint8')); im = im.resize((width, max(1, round(im.height * width / im.width))), Image.LANCZOS); print(name, im.size)
        save(name, INK, np.asarray(im, float) / 255)
    cut(0, 'Plate', 640); cut(2, 'stroke', 1200); cut(3, 'Mist', 900)

    # 먹 번짐 — 테두리 없는 판. 왼쪽은 진하고 오른쪽으로 갈수록 묽게 풀린다. 고른 자리에는 금빛 붓금(WashLine)이 밑에 깔린다.
    w, h = 960, 270
    def band(i, tall, flip=False):
        s, e = merged[i]; part = a[max(0, s - 3):e + 3]; xs = np.where((part > .15).any(0))[0]; part = part[:, xs.min():xs.max() + 1]
        im = Image.fromarray((part * 255).astype('uint8')).resize((w, tall), Image.LANCZOS); out = np.asarray(im, float) / 255; return out[::-1, ::-1] if flip else out
    def lay(top, part):
        full = np.zeros((h, w)); y0, y1 = max(0, top), min(h, top + part.shape[0]); full[y0:y1] = part[y0 - top:y1 - top]; return full
    body = lay(38, band(0, 194)); smoke = np.maximum(lay(0, band(3, 170)), lay(100, band(3, 170, True)))
    thin = 1 - .30 * np.clip(np.linspace(-.5, 1.1, w), 0, 1)[None] * (.6 + .8 * noise(w, h, 4, 4, 71))
    alpha = np.clip(1 - (1 - body * .97 * thin) * (1 - smoke * .62), 0, 1)
    pool = np.clip((noise(w, h, 4, 5, 72) - .46) * 3.2, 0, 1)[..., None]
    save('Wash', np.array(INK, float) + pool * np.array([30, 31, 34.]), alpha)
    line = band(2, 26); save('WashLine', np.array([236, 196, 112.]), np.clip(line * 1.2, 0, 1))
    c = Image.fromarray((key(Image.open(os.path.join(RAW, 'corner.png'))) * 255).astype('uint8')).resize((640, 640), Image.LANCZOS); save('corner', INK, np.asarray(c, float) / 255)

def icons():
    out = Image.new('RGBA', (8 * 128, 4 * 128)); s = 256; yy, xx = np.mgrid[0:s, 0:s] - s / 2 + .5
    for half, name in enumerate(('icons_a', 'icons_b')):
        sheet_ = Image.open(os.path.join(RAW, name + '.png')).convert('RGB')
        for i in range(16):
            c = sheet_.crop((i % 4 * s, i // 4 * s, i % 4 * s + s, i // 4 * s + s)); rgb = np.asarray(c, float); dark = rgb.max(2) < 90; ys, xs = np.where(dark)
            cx, cy = np.median(xs), np.median(ys); cy, cx = (ys.min() + ys.max()) / 2 * .5 + cy * .5, (xs.min() + xs.max()) / 2 * .5 + cx * .5
            r = np.hypot(np.arange(s)[None] - cx, np.arange(s)[:, None] - cy); a = np.where(r < 91, 1., np.clip((250 - rgb.min(2)) / 236, 0, 1)); gold = (rgb[..., 0] - rgb[..., 2]) > 45; a = np.where(gold & (r < 112), 1., a)
            own = np.where((a < 1)[..., None], np.array(INK, float), rgb); tile = Image.fromarray(np.dstack([own, a * 255]).astype('uint8'), 'RGBA')
            k = half * 16 + i; out.paste(tile.resize((128, 128), Image.LANCZOS), (k % 8 * 128, k // 8 * 128))
    out.save(os.path.join(OUT, 'icons.png'), optimize=True)

def rings():
    """붓으로 한 바퀴 돌린 둥근 테 — 인장과 낚시의 물 창."""
    for name, folder, n, inside in (('seal', OUT, 232, False), ('ring', os.path.join(ROOT, 'Assets', 'Resources', 'Fishing'), 760, True)):
        s = n * 2; yy, xx = np.mgrid[0:s, 0:s] - s / 2 + .5; r = np.hypot(xx, yy) / (s / 2); t = (np.arctan2(yy, xx) / (2 * np.pi)) % 1
        ring = noise(1024, 4, 18, 4, 31, True)[0]; hair = noise(1024, 4, 220, 2, 32, True)[0]; at = (t * 1023).astype(int)
        outer = .93 + (ring[at] - .5) * .07 + (hair[at] - .5) * .05; hole = (.80 if inside else .74) + (np.roll(ring, 300)[at] - .5) * .03
        streak = noise(s, s, 6, 3, 33); grain = hair[at] * .6 + noise(256, s, 90, 1, 34).mean(1)[(r.clip(0, .999) * s).astype(int)] * .6
        body = np.clip((outer - r) * 90, 0, 1); rim = np.clip((r - hole) * 60, 0, 1); a = body * rim * np.clip(1.6 - (r > .87) * grain * .8, 0, 1); rgb = np.full((s, s, 3), 12.)
        if inside:
            deep = np.clip(r / .82, 0, 1)[..., None]; water = np.array([74, 116, 128.]) * (1.16 - .55 * deep) + (noise(s, s, 7, 4, 35)[..., None] - .5) * 26
            for k in range(26):                             # 잔물결의 가는 빛
                g = np.random.default_rng(k); y0 = g.uniform(-.7, .7); x0 = g.uniform(-.6, .5); w = g.uniform(.08, .26)
                m = (np.abs(yy / (s / 2) - y0 - .006 * np.sin(xx / 30 + k)) < .004) & (xx / (s / 2) > x0) & (xx / (s / 2) < x0 + w); water[m] += 34
            gold = (np.abs(r - .795) < .006)[..., None]; keep = rim[..., None]; rgb = water * (1 - keep) + 12. * keep; rgb = np.where(gold, np.array(GOLD, float), rgb); a = np.where(r < .81, 1., a)
        im = Image.fromarray(np.dstack([rgb, a * 255]).clip(0, 255).astype('uint8'), 'RGBA').resize((n, n), Image.LANCZOS); im.save(os.path.join(folder, name + '.png'), optimize=True)

def page():
    """수묵 종이 — 옅은 회백색에 먼 산이 번진다."""
    w, h = 1600, 900; base = np.array([222, 220, 213.]) * (.93 + .12 * noise(w, h, 4, 5, 41)[..., None]) + np.random.default_rng(1).normal(0, 1.6, (h, w, 1))
    yy = np.arange(h)[:, None] / h; layers = np.zeros((h, w))
    for k, (level, tall, strong) in enumerate(((.60, .30, .10), (.74, .26, .13), (.90, .24, .17))):
        ridge = level - tall * (noise(w, 4, 5 + k * 2, 5, 50 + k)[0] - .35) - .05 * np.abs(np.sin(np.arange(w) / 190 + k * 2)); d = yy - ridge[None]
        layers = np.maximum(layers * .8, np.clip(d * 70, 0, 1) * np.exp(-np.clip(d, 0, 1) * 9) * strong * (.6 + .8 * noise(w, h, 9, 4, 60 + k)))
    edge = np.minimum(np.minimum(np.arange(w), w - 1 - np.arange(w))[None] / 260, np.minimum(np.arange(h), h - 1 - np.arange(h))[:, None] / 220)
    base = base * (1 - layers[..., None] * 1.5) * (1 - .13 * (1 - np.clip(edge, 0, 1)) ** 2)[..., None]
    Image.fromarray(base.clip(0, 255).astype('uint8')).save(os.path.join(OUT, 'page.png'), optimize=True)

if __name__ == '__main__':
    panel(); sheet(); button('Quiet', SILVER, None); button('Light', GOLD, GOLD); small(); brush(); icons(); rings(); page()
