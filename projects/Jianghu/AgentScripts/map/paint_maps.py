"""지도 세 장을 짓는다 — 해안선 · 강 · 산줄기는 실제 경위도로, 산과 숲과 배는 GPT 가 그린 먹그림 조각(ArtDrafts/raw/map3)으로.
  python paint_maps.py        → Assets/Resources/Map/china.png · mid.png · west.png · icons.png · pin.png
그림의 가장자리가 곧 경위도 범위다. 여기 RANGE 를 바꾸면 MapScreen.cs 의 Sheet 도 같이 바꾼다."""
import io, os, re
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
RAW, OUT, STORY = (os.path.join(ROOT, *p.split('/')) for p in ('ArtDrafts/raw/map3', 'Assets/Resources/Map', 'Assets/Resources/Story'))
W, H = 2400, 1350
RANGE = {'china': (92.0, 130.0, 20.8, 42.2), 'mid': (109.2, 113.7, 33.25, 35.35), 'west': (92.6, 112.0, 31.3, 42.2)}      # 서 동 남 북
PAPER, SEA = np.array([216, 206, 180.]), np.array([190, 196, 196.])
FONT = os.path.join(ROOT, 'Assets/Resources/Fonts/NotoSansKR-Medium.otf')

COAST = [(105.0,20.0),(106.6,20.4),(107.0,21.0),(108.0,21.55),(108.6,21.8),(109.1,21.45),(109.6,21.5),(109.7,20.9),(109.9,20.2),(110.4,20.3),(110.5,21.1),(111.0,21.5),(111.9,21.75),(112.9,21.9),(113.5,22.2),(113.6,22.8),(114.1,22.4),(114.9,22.6),(115.8,22.8),(116.6,23.2),(117.2,23.6),(118.1,24.4),(118.8,24.8),(119.4,25.3),(119.7,26.0),(120.0,26.7),(120.6,27.4),(121.2,28.1),(121.6,28.8),(121.9,29.3),(122.0,29.9),(121.2,30.3),(120.9,30.45),(121.9,30.9),(121.9,31.6),(121.3,31.9),(121.8,32.0),(121.0,32.7),(120.4,33.7),(120.2,34.3),(119.3,34.8),(119.4,35.2),(120.2,36.0),(120.9,36.5),(122.0,36.9),(122.6,37.3),(121.6,37.5),(120.8,37.8),(119.9,37.3),(119.1,37.3),(119.0,37.8),(118.3,38.1),(117.7,38.6),(117.8,39.1),(118.9,39.2),(119.6,39.8),(120.7,40.3),(121.2,40.9),(122.0,40.8),(122.1,40.3),(121.4,39.5),(121.3,38.9),(122.2,39.3),(123.4,39.7),(124.4,39.9),(125.1,39.5),(125.3,38.7),(124.9,38.0),(126.0,37.7),(126.6,37.1),(126.3,36.5),(126.6,35.7),(126.4,34.7),(127.4,34.6),(128.6,34.9),(129.3,35.4),(129.5,36.4),(129.2,37.3),(128.4,38.4),(127.5,39.3),(127.8,39.9),(129.6,40.9),(129.8,41.7),(130.7,42.4),(131,44),(90,44),(90,20)]
ISLES = [[(121.6,25.2),(121.0,25.0),(120.2,23.8),(120.1,23.0),(120.8,22.0),(121.1,22.8),(121.6,24.0),(121.9,25.0)], [(126.2,33.4),(126.6,33.5),(126.9,33.4),(126.5,33.2)], [(130.0,33.5),(131.5,34.0),(132,32),(131,31.1),(130.2,31.3),(129.8,32.6)]]
LAKES = [(112.8,29.05,.75,.32),(116.3,29.1,.45,.45),(120.2,31.2,.4,.35),(100.2,36.9,.75,.32),(102.75,24.8,.14,.3),(117.6,31.55,.35,.16),(118.6,33.3,.4,.2)]
RIVERS = {
 'china': [
  (7,[(94.5,34.9),(96,34.7),(98,34.9),(100,33.9),(101.8,33.4),(102.1,34.2),(100.7,35.3),(101.8,36.0),(103.8,36.1),(104.6,37.1),(105.7,37.6),(106.4,38.6),(106.8,39.6),(107.2,40.7),(108.8,40.9),(110.0,40.55),(111.1,40.3),(111.2,39.4),(110.6,38.3),(110.4,37.0),(110.5,35.8),(110.3,34.65),(111.5,34.85),(112.8,34.85),(113.6,34.95),(114.6,35.0),(115.4,35.9),(116.4,36.5),(117.2,36.9),(118.2,37.5),(119.3,37.8)]),
  (8,[(91,34.3),(94,34.2),(97.2,32.5),(98.6,30.8),(99.1,29.2),(99.4,27.6),(100.2,26.9),(100.4,26.3),(101.7,26.5),(102.9,27.3),(103.8,28.6),(104.7,28.8),(105.5,28.9),(106.6,29.6),(107.7,29.9),(108.5,30.8),(109.6,31.0),(110.8,30.9),(111.6,30.4),(112.3,30.1),(113.0,29.5),(113.6,29.9),(114.3,30.6),(115.2,30.2),(116.1,29.75),(117.0,30.5),(118.0,31.1),(118.7,32.0),(119.5,32.25),(120.5,31.95),(122.2,31.5)]),
  (4,[(104.3,35.0),(105.7,34.6),(107.2,34.35),(108.6,34.3),(109.6,34.6),(110.3,34.65)]),
  (4,[(106.9,33.1),(108.5,32.9),(109.8,32.8),(111.2,32.6),(112.1,32.05),(112.5,31.0),(113.4,30.6),(114.3,30.6)]),
  (4,[(113.4,32.5),(115,32.4),(116.5,32.6),(117.6,33.0),(118.6,33.3),(120.4,34.1)]),
  (5,[(103.0,25.0),(104.5,24.6),(106.8,24.9),(108.2,23.8),(110.0,23.4),(111.3,23.4),(112.6,23.1),(113.6,22.7)]),
  (3,[(111.0,25.6),(112.5,26.8),(112.9,28.1),(112.8,29.0)]), (3,[(114.9,25.8),(115.0,27.2),(115.9,28.7),(116.3,29.1)]),
  (3,[(103.6,32.8),(103.6,31.2),(103.8,30.2),(104.6,28.8)]), (3,[(105.8,34),(105.9,32.3),(106.1,30.8),(106.6,29.6)]),
  (3,[(112.1,38.8),(112.4,37.6),(111.5,36.1),(110.5,35.5)]), (3,[(110.0,34.1),(111.0,34.2),(112.4,34.65),(113.0,34.85)]),
  (3,[(119.0,42.3),(121.0,42.0),(122.5,41.6),(122.0,40.8)]), (3,[(128.0,41.9),(126.2,41.0),(124.4,39.9)])],
 'mid': [
  (30,[(110.42,35.6),(110.42,35.2),(110.27,34.85),(110.32,34.62),(110.8,34.66),(111.2,34.80),(111.7,34.90),(112.3,34.93),(112.9,34.90),(113.4,34.95),(113.9,34.92)]),
  (18,[(109.0,34.46),(109.5,34.60),(109.9,34.62),(110.32,34.62)]),
  (17,[(109.7,34.12),(110.2,34.08),(110.7,33.95),(111.05,33.88),(111.35,34.12),(111.75,34.28),(112.05,34.48),(112.45,34.55),(112.9,34.70),(113.08,34.90)]),
  (11,[(111.55,33.72),(111.95,34.0),(112.35,34.3),(112.5,34.55)]),
  (12,[(109.5,33.85),(110.0,33.62),(110.6,33.45),(111.1,33.1)]),
  (10,[(112.9,34.15),(113.3,34.0),(113.8,33.85)]), (9,[(112.9,35.4),(112.85,35.1),(113.05,34.92)])]}
# 산줄기: (굵기 2 높음 · 1 중간 · 0 언덕, 줄 수, 길)
RANGES = {
 'china': [
  (2,2,[(103.5,34.0),(106,33.85),(108,33.75),(110,34.05),(111.5,33.95)]), (2,2,[(113.2,40.3),(113.6,38.8),(113.4,37.2),(113.0,35.9)]), (1,2,[(111.3,39.2),(111.0,37.8),(111.2,36.6)]),
  (2,3,[(96,36.0),(98,35.7),(100,35.0)]), (2,2,[(96.5,39.6),(98.5,38.9),(100.5,38.2),(102.5,37.4)]), (2,4,[(98.2,32.0),(98.8,30.0),(98.8,28.0),(99.0,26.4)]), (2,3,[(101.2,33.0),(101.6,31.0),(101.8,29.0),(101.4,27.4)]),
  (1,2,[(106.6,32.2),(108.4,31.9),(110.2,31.6)]), (2,2,[(109.6,30.6),(109.4,29.4),(108.6,28.4)]), (1,3,[(104.0,26.6),(106.0,26.4),(108.0,26.0)]), (1,2,[(110.3,28.6),(110.0,27.2)]),
  (2,2,[(109.8,25.6),(111.8,25.2),(113.4,25.1),(114.8,24.8)]), (2,2,[(118.2,28.2),(117.2,27.0),(116.4,25.8)]), (1,2,[(114.0,28.6),(113.9,27.2)]), (1,2,[(114.4,31.6),(116.0,31.1)]), (1,2,[(117.0,36.2),(118.2,36.1)]),
  (1,2,[(114.6,41.0),(116.6,40.7),(118.6,40.7)]), (2,2,[(126.0,41.8),(127.4,41.6)]), (1,2,[(127.2,40.2),(127.0,38.8)]), (1,1,[(118.0,30.1),(118.8,29.8)]), (1,2,[(120.0,28.8),(119.4,27.8)]), (0,3,[(104.6,37.0),(106.5,36.2),(108.6,36.4)]),
  (0,2,[(107.0,39.0),(109.0,38.8)]), (1,3,[(101.0,25.4),(102.6,23.8),(101.0,22.6)]), (1,2,[(106.6,23.4),(107.8,22.3)]), (0,2,[(112.6,24.0),(114.6,23.6)]), (1,1,[(121.3,24.6),(121.0,23.0)]), (1,2,[(121.0,41.8),(120.0,41.2)]), (0,2,[(105,31.2),(106.5,31.0)]), (0,2,[(115.4,29.0),(117.0,29.4)]), (2,3,[(92,28.4),(94.5,29.0),(96.6,28.6)]), (2,3,[(92,31.6),(94.6,31.6),(96.8,31.2)]), (1,2,[(92,37.6),(94,38.4),(96,38.9)]), (1,2,[(128.4,38.2),(128.8,37.2),(128.4,36.2)]), (0,3,[(92,40.8),(94.5,41.2),(97,41.4)]), (0,2,[(107,41.8),(111,41.7)])],
 'mid': [
  (2,3,[(109.35,34.22),(109.85,34.30),(110.25,34.32),(110.6,34.36)]), (1,2,[(110.9,34.50),(111.5,34.60),(111.95,34.70)]), (2,2,[(111.15,34.02),(111.5,33.98),(111.9,33.82)]), (2,3,[(111.3,33.50),(111.9,33.45),(112.5,33.50)]),
  (2,2,[(112.7,34.40),(113.0,34.42),(113.35,34.36)]), (1,2,[(110.65,34.96),(111.2,35.04),(111.8,35.12)]), (2,2,[(112.1,35.22),(112.7,35.26),(113.4,35.24)]), (0,1,[(112.4,34.81),(112.8,34.80)]), (1,2,[(110.35,33.98),(110.7,33.86)]), (1,2,[(109.35,33.62),(109.9,33.45)]), (0,2,[(113.1,33.62),(113.5,33.5)])]}
NAMES = {
 'china': [('요동',123.4,41.4),('하북',115.7,38.9),('산서',111.9,37.0),('섬서',109.2,35.7),('감숙',103.3,35.6),('서량',100.4,39.5),('산동',118.6,36.9),('하남',113.9,33.7),('강소',119.6,33.6),('안휘',116.2,32.0),('호북',112.6,31.4),('사천',104.6,32.0),('호남',111.7,27.8),('강서',115.7,27.6),('절강',120.6,29.6),('복건',118.3,26.2),('광동',114.5,24.4),('광서',108.9,24.5),('귀주',106.8,27.4),('운남',101.9,25.0),('청해',97.6,37.2),('고려',127.3,37.3),('토번',94.4,30.4),('서역',93.6,39.8),('막북',104.6,41.4)],
 'mid': [('관중',109.55,34.86),('하동',110.95,35.22),('하내',113.35,35.08),('홍농',111.35,34.44),('상락',110.1,33.86),('남양',112.75,33.75),('영천',113.5,34.16),('이천',112.15,34.12)]}
# 세력의 땅: 곳 → 물들일 색(None 은 임자 없는 땅)
RIVERS['west'], RANGES['west'] = [(wide * 1.7, course) for wide, course in RIVERS['china']], RANGES['china']
NAMES['west'] = [(word, x, y) for word, x, y in NAMES['china'] if word in ('섬서', '감숙', '서량', '청해', '사천')] + [('서역', 95.4, 41.2), ('관중', 108.0, 34.9)]
BLUE, PLUM, RUST, OCHRE, TEAL, SMOKE = (70,96,132), (78,64,104), (170,62,48), (140,100,58), (66,112,112), (74,80,84)
OWNER = {
 '화산':BLUE,'소림사':OCHRE,'북망산':PLUM,'흑풍산':SMOKE,'낙수나루':TEAL,'낙양':RUST,'청하진':None,'운대암':None,
 '무당산':BLUE,'종남산':BLUE,'청성산':BLUE,'점창산':BLUE,'곤륜산':BLUE,'공동산':BLUE,'아미산':OCHRE,'남궁세가':TEAL,'사천당가':PLUM,'하북팽가':OCHRE,'제갈세가':TEAL,'모용세가':PLUM,'황보세가':OCHRE,'진주언가':SMOKE,'천마신교':RUST,'난주':None,'장강수로채':SMOKE,'서량':SMOKE}

rng = np.random.default_rng(7)

def fog(w, h, cells, octaves=4, seed=0):
    """부드러운 얼룩 0~1."""
    r = np.random.default_rng(seed); out = np.zeros((h, w)); amp = 1.; total = 0
    for o in range(octaves):
        n = cells * 2 ** o
        g = Image.fromarray((r.random((max(2, int(n * h / w)) + 2, n + 2)) * 255).astype('uint8'))
        out += np.asarray(g.resize((w, h), Image.BICUBIC), float) / 255 * amp; total += amp; amp *= .55
    return out / total

def smooth(points, step=.12):
    p = np.array([points[0], *points, points[-1]], float); out = []
    for i in range(1, len(p) - 2):
        a, b, c, d = p[i - 1:i + 3]; n = max(2, int(np.hypot(*(c - b)) / step))
        for t in np.linspace(0, 1, n, endpoint=False):
            out.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(out + [p[-1]])

def rough(points, amount, step):
    """길을 촘촘히 나누고 물결지게 흔든다."""
    p = smooth(points, step); n = len(p); t = np.arange(n)
    for wave, a in ((2.7, .5), (6.1, .8), (15.0, 1.)):
        p[:, 0] += amount * a * np.sin(t / wave + rng.random() * 9) * .6; p[:, 1] += amount * a * np.cos(t / (wave * .83) + rng.random() * 9) * .6
    return p

def cell(sheet, i, across, down):
    w, h = sheet.width // across, sheet.height // down
    c = sheet.crop((i % across * w, i // across * h, i % across * w + w, i // across * h + h))
    a = np.asarray(c.convert('L')); ys, xs = np.where(a < 236)
    return c.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))

def solid(piece):
    """뒤의 산이 비치지 않게, 능선 아래를 종이로 막고 기슭만 풀어 준다."""
    rgb = np.asarray(piece.convert('RGB'), float) / 255; lum = rgb.min(2); h, w = lum.shape
    ink = lum < .93; top = np.where(ink.any(0), ink.argmax(0), h)
    yy = np.arange(h)[:, None]; inside = (yy >= top[None]).astype(float)
    fade = np.clip((h - yy) / (h * .34), 0, 1); ends = np.clip(np.minimum(np.arange(w), w - 1 - np.arange(w)) / (w * .10), 0, 1)
    alpha = np.maximum(inside * fade * ends, np.clip((1 - lum) * 1.6, 0, 1) * np.clip(ends * 3, 0, 1))
    alpha = np.asarray(Image.fromarray((alpha * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(.8)))
    return Image.merge('RGBA', [*Image.fromarray((rgb * PAPER * 1.02).clip(0, 255).astype('uint8')).split(), Image.fromarray(alpha)])

def inked(piece, color=None):
    """흰 바탕의 먹그림 → 투명한 먹그림."""
    rgb = np.asarray(piece.convert('RGB'), float); alpha = np.clip((250 - rgb.min(2)) / 250 * 1.25, 0, 1)
    own = np.where(alpha[..., None] > .01, (rgb - 255 * (1 - alpha[..., None])) / np.maximum(alpha[..., None], .01), 0) if color is None else np.broadcast_to(np.array(color, float), rgb.shape)
    return Image.fromarray(np.dstack([own.clip(0, 255), alpha * 255]).astype('uint8'), 'RGBA')

def places(name):
    found = {}
    for f in (('places.txt', 'atlas.txt') if name != 'mid' else ('places.txt',)):
        for block in io.open(os.path.join(STORY, f), encoding='utf-8').read().split('\n=== ')[1:]:
            m = re.search(r'^경위: ([\d.]+) ([\d.]+)', block, re.M)
            if m: found[block.split('\n')[0].strip()] = (float(m[1]), float(m[2]))
    return found

def paint(name):
    west, east, south, north = RANGE[name]; near = name == 'mid'
    to = lambda p: ((p[0] - west) / (east - west) * W, (north - p[1]) / (north - south) * H)
    deg = W / (east - west)
    base = np.broadcast_to(PAPER, (H, W, 3)) * (0.90 + .17 * fog(W, H, 5, 5, 1)[..., None])
    grain = rng.normal(0, 2.2, (H, W, 1)); weave = (np.sin(np.arange(W) * 1.9)[None, :, None] + np.sin(np.arange(H) * 1.9)[:, None, None]) * .9
    green = np.clip(fog(W, H, 7, 4, 5) - .52, 0, 1)[..., None] * 1.6
    base = base * (1 - green * .55) + np.array([176, 180, 146.]) * green * .55 + grain + weave

    # 땅과 바다
    land = Image.new('L', (W, H), 255)
    if not near:
        land = Image.new('L', (W, H), 0); d = ImageDraw.Draw(land)
        for shape in [COAST, *ISLES]: d.polygon([to(p) for p in rough(shape, .05, .10)], fill=255)
    lm = np.asarray(land.filter(ImageFilter.GaussianBlur(1)), float)[..., None] / 255
    shade = np.asarray(land.filter(ImageFilter.GaussianBlur(26)), float)[..., None] / 255
    sea = SEA * (.94 + .10 * fog(W, H, 6, 4, 3)[..., None]) * (1 - .13 * shade) + grain * .6
    img = base * lm + sea * (1 - lm)
    img = Image.fromarray(img.clip(0, 255).astype('uint8')).convert('RGBA')
    edge = ImageChops.subtract(land.filter(ImageFilter.MaxFilter(5)), land.filter(ImageFilter.MinFilter(3)))
    img.paste(Image.new('RGBA', (W, H), (104, 86, 62, 255)), (0, 0), edge.point(lambda v: int(v * .75)))

    # 강과 호수
    water = Image.new('L', (W, H), 0); d = ImageDraw.Draw(water)
    for wide, course in RIVERS[name]:
        pts = [to(p) for p in rough(course, .006 if near else .035, .02 if near else .10)]; n = len(pts)
        for i in range(n - 1):
            r = wide * (.45 + .55 * min(1, i / n * 2.2)) * (.9 + .2 * np.sin(i * .21)) / 2
            d.line([pts[i], pts[i + 1]], fill=255, width=max(2, int(r * 2))); x, y = pts[i]; d.ellipse([x - r, y - r, x + r, y + r], fill=255)
    if not near:
        for x, y, rx, ry in LAKES:
            ring = [to((x + rx * np.cos(t) * (1 + .16 * np.sin(3 * t + x)), y + ry * np.sin(t) * (1 + .16 * np.cos(4 * t + y)))) for t in np.linspace(0, 6.28, 60)]; d.polygon(ring, fill=255)
    water = ImageChops.multiply(water.filter(ImageFilter.GaussianBlur(1.1)), land)
    bank = ImageChops.subtract(water.filter(ImageFilter.MaxFilter(5)), water)
    img.paste(Image.new('RGBA', (W, H), (112, 104, 86, 255)), (0, 0), bank.point(lambda v: int(v * .55)))
    img.paste(Image.new('RGBA', (W, H), (176, 188, 190, 255)), (0, 0), water)

    # 산 · 숲 — 북쪽(위)부터 겹쳐 그린다
    hills = Image.open(os.path.join(RAW, 'mountains.png')).convert('RGB'); bits = Image.open(os.path.join(RAW, 'bits.png')).convert('RGB')
    stamps = [[solid(cell(hills, r * 4 + i, 4, 3)) for i in range(4)] for r in range(3)]; trees = [solid(cell(bits, i, 4, 3)) for i in range(4)]
    wet = np.asarray(water); ground = np.asarray(land); todo = []
    spots = [to(p) for p in places(name).values()]
    def free(x, y, w, h):
        if not (0 <= x < W and 0 <= y < H): return True
        if ground[int(y), int(x)] < 200: return False
        for f in (-.35, 0, .35):
            xx = int(np.clip(x + w * f, 0, W - 1)); 
            if wet[int(np.clip(y, 0, H - 1)), xx] > 100 or wet[int(np.clip(y - h * .3, 0, H - 1)), xx] > 100: return False
        return True
    for high, rows, course in RANGES[name]:
        size = {2: 1.55, 1: 1.35, 0: 1.25}[high] * deg * (.36 if near else 1.30)
        path = smooth(course, .02 if near else .1); length = np.hypot(*np.diff(np.array([to(p) for p in path]), axis=0).T).sum(); n = max(1, int(length / (size * .40)))
        for k in range(n + 1):
            x, y = to(path[min(len(path) - 1, int(k / max(1, n) * (len(path) - 1)))])
            for r in range(rows):
                s = size * rng.uniform(.72, 1.12); st = stamps[2 - high][rng.integers(4)]; h = s * st.height / st.width
                xx, yy = x + rng.uniform(-.28, .28) * size, y + (r - (rows - 1) / 2) * size * .30 + rng.uniform(-.06, .06) * size
                if free(xx, yy, s, h): todo.append((yy, xx, st, s, .95))
                if rng.random() < .34:
                    t = trees[rng.integers(4)]; ts = size * rng.uniform(.20, .30); tx, ty = xx + rng.uniform(-.6, .6) * size, yy + size * rng.uniform(.10, .22)
                    if free(tx, ty, ts, ts * .4): todo.append((ty, tx, t, ts, .8))
    for _ in range(46 if near else 170):                    # 들에 흩어진 숲과 언덕
        x, y = rng.uniform(0, W), rng.uniform(0, H); tree = rng.random() < .72
        st = trees[rng.integers(4)] if tree else stamps[2][rng.integers(4)]; s = deg * (.12 if near else .42) * rng.uniform(.8, 1.3) * (1 if tree else 1.7)
        if not near and y < H * .16 and tree: continue
        if free(x, y, s, s * .4) and min(np.hypot(x - a, y - b) for a, b in spots) > s * .7: todo.append((y, x, st, s, .7))
    for y, x, st, s, strong in sorted(todo, key=lambda t: t[0]):
        w, h = int(s), max(1, int(s * st.height / st.width)); p = st.resize((w, h), Image.LANCZOS)
        if rng.random() < .5: p = p.transpose(Image.FLIP_LEFT_RIGHT)
        if strong < 1: p.putalpha(p.getchannel('A').point(lambda v: int(v * strong)))
        overlay(img, p, int(x - w / 2), int(y - h * .8))
    if not near:
        for i, x, y, s, a in ((4, 123.6, 32.6, 2.3, .55), (5, 124.6, 28.6, 2.0, .5), (6, 119.6, 38.6, .9, .55), (7, 117.6, 21.9, 1.2, .55), (8, 123.6, 35.4, 1.9, .5), (9, 122.9, 26.9, 2.1, .5), (8, 126.6, 30.6, 2.2, .5), (4, 127.4, 26.0, 2.6, .5), (9, 125.4, 23.4, 2.0, .45), (8, 119.3, 22.4, 1.5, .45), (9, 122.0, 34.6, 1.6, .5)):
            p = inked(cell(bits, i, 4, 3)); w = int(s * deg); p = p.resize((w, int(w * p.height / p.width)), Image.LANCZOS); p.putalpha(p.getchannel('A').point(lambda v: int(v * a))); overlay(img, p, *(int(v) for v in to((x, y))))
        wall = [(98.4,39.9),(100.6,39.4),(102.9,38.7),(105.2,37.6),(107.3,37.7),(109.5,38.7),(111.4,39.7),(113.3,40.5),(115.4,40.75),(117.4,40.95),(119.6,40.2)]
        ink = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(ink); pts = [to(p) for p in rough(wall, .03, .06)]
        for i in range(len(pts) - 1):
            d.line([pts[i], pts[i + 1]], fill=(96, 78, 56, 190), width=4)
            if i % 3 == 0: x, y = pts[i]; d.rectangle([x - 1, y - 6, x + 2, y], fill=(96, 78, 56, 190))
            if i % 26 == 0: x, y = pts[i]; d.rectangle([x - 7, y - 14, x + 7, y + 4], fill=(206, 192, 160, 255), outline=(90, 72, 50, 220), width=2)
        img.alpha_composite(ink)

    # 세력의 땅 — 가까운 곳의 임자를 따라 나누고, 경계를 흔든다
    known = {n: p for n, p in places(name).items() if near or n not in ('청하진', '운대암', '흑풍산', '낙수나루', '북망산')}; names = list(known); at = np.array([to(known[n]) for n in names]); q = 3
    yy, xx = np.mgrid[0:H:q, 0:W:q].astype(float); warp = 52 if near else 40
    xx += (fog(W // q, H // q, 8, 3, 11) - .5) * 5 * warp; yy += (fog(W // q, H // q, 8, 3, 12) - .5) * 5 * warp
    def nearest(points):
        far = np.stack([np.hypot(xx - x, yy - y) for x, y in points]); return far.argmin(0), far.min(0)
    # 고을과 성의 경계 — 임자 없는 땅에도 가는 줄이 지난다
    part, _ = nearest([to((x, y)) for _, x, y in NAMES[name]]); line = np.zeros(part.shape, bool)
    line[1:] |= part[1:] != part[:-1]; line[:, 1:] |= part[:, 1:] != part[:, :-1]
    m = Image.fromarray(line.astype('uint8') * 255).resize((W, H), Image.BICUBIC).filter(ImageFilter.GaussianBlur(1)); m = ImageChops.multiply(m, land)
    img.paste(Image.new('RGBA', (W, H), (92, 74, 52, 255)), (0, 0), m.point(lambda v: int(min(255, v * 1.4) * .42)))
    who, far = nearest(at); reach = 420 if near else 200
    reach = reach * (.85 + .35 * fog(W // q, H // q, 5, 2, 13))
    for i, n in enumerate(names):
        color = OWNER.get(n)
        if color is None: continue
        m = Image.fromarray(((who == i) & (far < reach)).astype('uint8') * 255).resize((W, H), Image.BICUBIC).filter(ImageFilter.GaussianBlur(3)).point(lambda v: 255 if v > 127 else 0).filter(ImageFilter.GaussianBlur(1.2))
        m = ImageChops.multiply(m, land)
        rim = ImageChops.subtract(m, m.filter(ImageFilter.GaussianBlur(9)).point(lambda v: min(255, int(v * 1.05))))
        flat = np.asarray(img.convert('RGB'), float); a = np.asarray(m, float)[..., None] / 255 * (.40 if near else .42) * (.82 + .3 * fog(W, H, 8, 4, 20 + i)[..., None])
        mix = flat * np.array(color, float) / 205                 # 산의 먹선이 색 아래로 비친다
        img = Image.fromarray((flat * (1 - a) + (mix * .55 + np.array(color, float) * .45) * a).clip(0, 255).astype('uint8')).convert('RGBA')
        img.paste(Image.new('RGBA', (W, H), tuple(int(c * .55) for c in color) + (255,)), (0, 0), rim.point(lambda v: int(min(255, v * 1.5) * .7)))

    # 큰 지명은 세로로, 옅은 먹으로
    ink = Image.new('RGBA', (W, H)); d = ImageDraw.Draw(ink); size = 66 if near else 48; font = ImageFont.truetype(FONT, size)
    for word, x, y in NAMES[name]:
        x, y = to((x, y))
        for i, c in enumerate(word): d.text((x, y + (i - (len(word) - 1) / 2) * size * 1.12), c, font=font, fill=(58, 48, 37, 132), anchor='mm')
    img.alpha_composite(ink)
    # 가장자리는 어둑하게
    ex = np.minimum(np.arange(W), W - 1 - np.arange(W))[None] / 260; ey = np.minimum(np.arange(H), H - 1 - np.arange(H))[:, None] / 200
    v = 1 - .20 * (1 - np.clip(np.minimum(ex, ey), 0, 1)) ** 2
    Image.fromarray((np.asarray(img.convert('RGB'), float) * v[..., None]).clip(0, 255).astype('uint8')).save(os.path.join(OUT, name + '.png'), optimize=True)

def overlay(img, piece, x, y):
    left, top = max(0, -x), max(0, -y); right, bottom = min(piece.width, img.width - x), min(piece.height, img.height - y)
    if right > left and bottom > top: img.alpha_composite(piece.crop((left, top, right, bottom)), (x + left, y + top))

def marks():
    sheet = Image.open(os.path.join(RAW, 'marks.png')).convert('RGB'); out = Image.new('RGBA', (8 * 128, 128))
    for i in range(8):
        c = cell(sheet, i, 4, 2); a = 255 - np.asarray(c.convert('L'), float); a = np.clip(a * 1.15, 0, 255)
        glow = Image.new('L', (128, 128)); s = min(104 / c.width, 104 / c.height); size = (int(c.width * s), int(c.height * s)); spot = ((128 - size[0]) // 2, (128 - size[1]) // 2)
        glow.paste(Image.fromarray(a.astype('uint8')).resize(size, Image.LANCZOS), spot)
        halo = glow.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(2.5))
        one = Image.new('RGBA', (128, 128), (226, 216, 190, 0)); one.putalpha(halo.point(lambda v: int(v * .85)))
        dark = Image.new('RGBA', (128, 128), (34, 28, 25, 0)); dark.putalpha(glow); one.alpha_composite(dark); out.paste(one, (i * 128, 0))
    out.save(os.path.join(OUT, 'icons.png'), optimize=True)
    pins = Image.open(os.path.join(RAW, 'pin.png')).convert('RGB')
    for i, name in ((0, 'pin'), (3, 'star')):                # 흰 속은 남기고 바깥의 흰 바탕만 걷는다
        p = cell(pins, i, 2, 2); p = Image.fromarray(np.pad(np.asarray(p), ((3, 3), (3, 3), (0, 0)), constant_values=255)); outside = p.convert('L')
        for corner in ((0, 0), (p.width - 1, 0), (0, p.height - 1), (p.width - 1, p.height - 1)): ImageDraw.floodfill(outside, corner, 1, thresh=40)
        alpha = Image.fromarray(np.where(np.asarray(outside) != 1, 255, 0).astype('uint8')).filter(ImageFilter.GaussianBlur(.7)); p = p.convert('RGBA'); p.putalpha(alpha); p.save(os.path.join(OUT, name + '.png'))
        if i == 0:
            g = np.asarray(p.convert('L')).copy(); h, w = g.shape; print('pin', w, h, [(x, y) for y in range(0, h, 12) for x in (0,)][:0])
            m = Image.fromarray(g); best = max(((sum(g[y + dy, x + dx] < 60 for dx, dy in ((0, 0), (14, 0), (-14, 0), (0, 14), (0, -14))), -abs(x - w * .3)), x, y) for y in range(16, h - 16, 2) for x in range(16, int(w * .6), 2)); print(best)

if __name__ == '__main__':
    import sys
    from multiprocessing import Pool
    marks()
    with Pool(2) as pool: pool.map(paint, sys.argv[1:] or ['china', 'mid', 'west'])
