"""화면의 물건들(Resources/Ui/Relic)을 원본 셋(ArtDrafts/raw/ui/relic_a · b · c.png)에서 자른다.
  python AgentScripts/dots/cut_relics.py
초록 바탕을 걷고, 자홍은 게이지의 속이라 구멍으로 뚫는다. 구멍의 모양은 <이름>Hole.png, 자리는 spans.txt 에 남긴다."""
import os
import numpy as np
from PIL import Image, ImageDraw

RAW, OUT = 'ArtDrafts/raw/ui/', 'Assets/Resources/Ui/Relic/'
CELL, LONG = 128, 900


def keyed(path):
    rgb = np.asarray(Image.open(path).convert('RGB')).astype(np.float32)
    red, green, blue = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    over = green - np.maximum(red, blue)
    alpha = 1 - np.clip((over - 60) / 60, 0, 1)
    hole = np.clip((np.minimum(red, blue) - green - 90) / 70, 0, 1) * alpha
    rgb[..., 1] = np.where((alpha < 1) & (alpha > 0), np.minimum(green, np.maximum(red, blue)), green)
    dark = rgb.max(-1) < 120                      # 짙은 윤곽선에 스민 초록과 자홍을 뺀다. 밝은 옥색은 그대로 둔다
    rgb[..., 1] = np.where(dark, np.minimum(rgb[..., 1], np.maximum(red, blue)), rgb[..., 1])
    stain = np.minimum(red, blue) - rgb[..., 1] > 14
    for c in (0, 2):
        rgb[..., c] = np.where(stain & (hole < 1) & (hole > 0) | stain & dark, rgb[..., 1] + 8, rgb[..., c])
    return rgb, alpha, hole


def shrink(rgb, alpha, size):
    """속이 빈 점의 빛깔이 가장자리로 번지지 않게, 알파를 곱해 줄인 뒤 다시 나눈다."""
    flat = [np.asarray(Image.fromarray(rgb[..., c] * alpha).resize(size, Image.BOX)) for c in range(3)]
    small = np.asarray(Image.fromarray(alpha.astype(np.float32)).resize(size, Image.BOX))
    color = np.stack(flat, -1) / np.maximum(small, 1e-4)[..., None]
    return Image.fromarray(np.dstack([np.clip(color, 0, 255), small * 255]).astype(np.uint8), 'RGBA')


def box(mask):
    rows, cols = np.where(mask.any(1))[0], np.where(mask.any(0))[0]
    return cols[0], rows[0], cols[-1] + 1, rows[-1] + 1


def cells(sheet, names):
    rgb, alpha, _ = keyed(RAW + sheet)
    high, wide = alpha.shape
    step_x, step_y = wide / 4, high / 3
    for row, name in enumerate(names):
        cut = [(slice(round(row * step_y), round((row + 1) * step_y)), slice(round(col * step_x), round((col + 1) * step_x))) for col in range(4)]
        groups = [(name, cut)] if isinstance(name, str) else [(each, [cut[i]]) for i, each in enumerate(name)]
        for title, parts in groups:
            low = min(alpha[p].shape[0] for p in parts), min(alpha[p].shape[1] for p in parts)
            union = np.any([alpha[p][:low[0], :low[1]] > 0.5 for p in parts], axis=0)
            x0, y0, x1, y1 = box(union)
            side = int(max(x1 - x0, y1 - y0) * 1.04)
            left, top = (x0 + x1 - side) // 2, (y0 + y1 - side) // 2
            strip = Image.new('RGBA', (CELL * len(parts), CELL))
            for i, p in enumerate(parts):
                body, veil = np.zeros((side, side, 3), np.float32), np.zeros((side, side), np.float32)
                for (y, x) in [(max(0, -top), max(0, -left))]:
                    piece = alpha[p][max(0, top):top + side, max(0, left):left + side]
                    veil[y:y + piece.shape[0], x:x + piece.shape[1]] = piece
                    body[y:y + piece.shape[0], x:x + piece.shape[1]] = rgb[p][max(0, top):top + side, max(0, left):left + side]
                strip.paste(shrink(body, veil, (CELL, CELL)), (i * CELL, 0))
            strip.save(OUT + title + '.png')


def longs(sheet, names):
    rgb, alpha, hole = keyed(RAW + sheet)
    lines = (alpha > 0.5).any(1)
    edges = np.flatnonzero(np.diff(np.r_[0, lines.astype(int), 0]))
    rows = [(a, b) for a, b in zip(edges[::2], edges[1::2]) if b - a > 20]
    assert len(rows) == len(names), rows
    spans = []
    for (top, bottom), name in zip(rows, names):
        x0, y0, x1, y1 = box(alpha[top:bottom] > 0.5)
        part = slice(top + y0, top + y1), slice(x0, x1)
        size = LONG, round(LONG * (y1 - y0) / (x1 - x0))
        inside = hole[part]
        shrink(rgb[part], alpha[part] * (1 - inside), size).save(OUT + name + '.png')
        if inside.max() > 0.5:
            fat = np.asarray(Image.fromarray((inside > 0.3).astype(np.uint8) * 255).resize(size, Image.BOX))
            grown = np.maximum.reduce([np.roll(np.roll(fat, dy, 0), dx, 1) for dy in (-2, 0, 2) for dx in (-2, 0, 2)])       # 테두리 밑으로 두 점 파고들어 틈을 없앤다
            Image.merge('RGBA', [Image.new('L', size, 255)] * 3 + [Image.fromarray(grown)]).save(OUT + name + 'Hole.png')
            hx0, hy0, hx1, hy1 = box(grown > 128)
            spans.append('%s %.4f %.4f %.4f %.4f' % (name, hx0 / size[0], hx1 / size[0], 1 - hy1 / size[1], 1 - hy0 / size[1]))
        if name == 'Dragon':          # 대롱은 가로로 고르므로 가운데를 덜어 낸다. 짧을수록 대롱이 굵게 보인다
            whole, hollow = Image.open(OUT + 'Dragon.png'), Image.open(OUT + 'DragonHole.png')
            spans.pop()
            for title, keep in (('Dragon', 0.62), ('DragonShort', 0.36)):
                start, stop = 200, 840
                cut = stop - int((stop - start) * keep)
                for picture, tail in ((whole, ''), (hollow, 'Hole')):
                    short = Image.new('RGBA', (size[0] - (cut - start), size[1]))
                    short.paste(picture.crop((0, 0, start, size[1])), (0, 0))
                    short.paste(picture.crop((cut, 0, size[0], size[1])), (start, 0))
                    short.save(OUT + title + tail + '.png')
                    if tail:
                        hx0, hy0, hx1, hy1 = box(np.asarray(short)[..., 3] > 128)
                        spans.append('%s %.4f %.4f %.4f %.4f' % (title, hx0 / short.width, hx1 / short.width, 1 - hy1 / size[1], 1 - hy0 / size[1]))
        if name == 'Thread':
            pale = np.asarray(Image.open(OUT + 'Thread.png')).astype(np.float32)
            grey = pale[..., :3].mean(-1, keepdims=True) * 0.55 + 96
            Image.fromarray(np.dstack([np.repeat(np.clip(grey, 0, 255), 3, -1), pale[..., 3] * 0.8]).astype(np.uint8), 'RGBA').save(OUT + 'ThreadPale.png')
    # 적의 체력은 테두리 없는 핏빛 붓자국이다. 판에 쓰는 붓자국의 모양만 빌린다
    brush = Image.open('Assets/Resources/Ui/Plate.png').convert('RGBA').getchannel('A')
    brush = brush.crop(brush.getbbox()).resize((LONG, 64), Image.LANCZOS)
    Image.merge('RGBA', [Image.new('L', brush.size, 255)] * 3 + [brush]).save(OUT + 'BrushHole.png')
    Image.new('RGBA', brush.size).save(OUT + 'Brush.png')
    spans.append('Brush 0.0200 0.9800 0.0800 0.9200')
    with open(OUT + 'spans.txt', 'w', encoding='utf-8', newline='\n') as out:
        out.write('\n'.join(spans) + '\n')


os.makedirs(OUT, exist_ok=True)
cells('relic_a.png', ['Lamp', 'Jade', 'Incense'])
if os.path.exists(RAW + 'relic_b.png'):
    cells('relic_b.png', ['Plaque', 'Type', ['Coin', 'String', 'Book', 'Letter']])
# 무공책의 표지 — 초식 진홍 · 내공 쪽빛 · 경공 솔빛 · 절대비기 금빛. 푸른 표지만 물들이고 실과 종이는 둔다
if os.path.exists(RAW + 'relic_b.png'):
    book = np.asarray(Image.open(OUT + 'Book.png').convert('RGBA'))[:, :128].astype(np.float32)
    r, g, b = book[..., 0], book[..., 1], book[..., 2]
    cover, light = (b > r * 1.15) & (b > g * 1.05), (b / 255)[..., None]
    rows = []
    for dye in ((214, 52, 44), None, (46, 150, 96), (226, 168, 58)):
        page = book.copy()
        if dye:
            page[cover, :3] = np.clip(np.float32(dye) * light * 1.15, 0, 255)[cover]
        rows.append(page)
    Image.fromarray(np.concatenate(rows, 1).astype(np.uint8), 'RGBA').save(OUT + 'Book.png')
# 서찰 — 밀랍으로 봉한 서양 봉투가 나와서 세로 봉투로 직접 찍는다. 가운데 붉은 띠에 받는 이의 이름을 적는다
letter = Image.new('RGBA', (32, 32))
dot = ImageDraw.Draw(letter)
edge, paper, shade, red, ink = (42, 18, 8, 255), (246, 230, 190, 255), (214, 188, 140, 255), (196, 40, 32, 255), (40, 24, 20, 255)
dot.rectangle((6, 1, 25, 30), edge)
dot.rectangle((7, 2, 24, 29), paper)
dot.rectangle((23, 2, 24, 29), shade)
dot.rectangle((7, 28, 24, 29), shade)
dot.line((7, 6, 24, 6), shade)                   # 접어 넘긴 덮개
dot.rectangle((12, 2, 19, 29), red)
dot.rectangle((13, 9, 18, 25), paper)
for mark in ((14, 11, 17, 11), (14, 13, 17, 13), (15, 11, 15, 15), (14, 18, 17, 18), (16, 17, 16, 21), (14, 23, 17, 23), (15, 21, 15, 23)):
    dot.line(mark, ink)
letter.resize((128, 128), Image.NEAREST).save(OUT + 'Letter.png')
longs('relic_c.png', ['Gourd', 'Dragon', 'Bamboo', 'BambooDry', 'Thread'])
print(open(OUT + 'spans.txt').read())
