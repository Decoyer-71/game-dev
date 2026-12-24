"""건물에 붙이는 글씨와 조각을 만든다 → houses/parts.npz

  python AgentScripts/blender/parts.py [견본.png]      (projects/Jianghu 에서)

- 글씨  현판의 한자. 바탕이 0 번 색, 글자와 테가 1 번 색 — 집에서 '바탕색|글자색' 으로 칠한다
- 조각  옛 그림(Fields)에서 용머리 · 돌사자 · 꽃 장식처럼 손으로 그린 자리를 오려 kit 의 빛깔 띠로 옮긴 것. 음수는 뚫린 곳
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import kit                                                      # noqa: E402

FONT = 'C:/Windows/Fonts/batang.ttc'

# 이름: (글자, 글자 크기, 세로로 쓰는가)
WORDS = {
    'sign_arms': ('兵 器', 22, False), 'sign_drink': ('酒 樓', 24, False), 'sign_silk': ('綢 緞', 20, False), 'sign_city': ('洛 陽', 26, False), 'sign_shaolin': ('少 林 寺', 22, False),
    'sign_nun': ('雲 臺 庵', 18, False), 'sign_wine': ('酒', 30, False), 'sign_store': ('貨 棧', 18, False), 'sign_hall': ('大 雄 寶 殿', 24, False), 'sign_huashan': ('華 山', 20, False), 'sign_cult': ('天 魔 神 敎', 24, False),
}

# 이름: (그림, (왼, 위, 오른, 아래), 쓸 색들, 둘레에서 지울 색들)
CUTS = {
    'city_dragon': ('citygate', (196, 0, 234, 34), 'gold|dark', 'azure'),
    'city_crest': ('citygate', (326, 10, 357, 32), 'gold|dark', 'azure'),
    'city_eave': ('citygate', (327, 87, 357, 104), 'gold|dark', 'azure|red|door'),
    'fine_crest': ('armory', (227, 1, 304, 29), 'gold|dark', 'azure'),
    'fine_end': ('armory', (76, 2, 108, 34), 'gold|dark', 'azure'),
    'swords': ('armory', (145, 122, 263, 185), 'iron|gold|paper', 'dark|night|wood'),
    'spears': ('armory', (315, 120, 382, 190), 'iron|gold|red|paper', 'dark|night|wood'),
    'hq_dragon': ('hqgate', (191, 0, 237, 42), 'gold|dark', 'azure|teal'),
    'hq_crest': ('hqgate', (323, 1, 408, 37), 'gold|dark', 'azure|teal'),
    'hq_lion': ('hqgate', (205, 264, 261, 344), 'ash|white|gold', 'red|door|brick|azure'),
    'hq_ring': ('hqgate', (331, 258, 359, 294), 'gold|dark', 'red|door'),
    'owl_gold': ('mainhall', (170, 3, 221, 50), 'jade|gold', ''),
    'lotus_crest': ('mainhall', (318, 0, 378, 49), 'gold|dark', 'jade'),
    'lotus_panel': ('mainhall', (322, 151, 374, 180), 'gold|dark', 'red|door|wood'),
    'tao_crest': ('taohall', (274, 0, 399, 54), 'gold|dark', 'azure|teal|slate'),
    'tao_curl': ('taohall', (156, 22, 194, 59), 'gold|dark', 'azure|teal|slate'),
    'tao_sign': ('taohall', (285, 241, 387, 290), 'slate|gold|white|dark', 'red|door|plaster|azure'),
    'owl_jade': ('templegate', (75, 0, 104, 37), 'jade|gold', ''),
    'rest_end': ('restaurant', (103, 2, 137, 35), 'gold|dark', 'azure'),
    'steamers': ('restaurant', (299, 129, 340, 154), 'gold|paper', 'night|dark'),
    'silk_dragon': ('silkshop', (37, 0, 63, 25), 'gold|dark', 'azure|teal'),
    'silk_drapes': ('silkshop', (92, 143, 179, 216), 'rose|gold|azure|paper|red', 'dark|door|night|brick|wood'),
    'silk_bolts': ('silkshop', (40, 156, 79, 208), 'rose|gold|azure|paper|dark|red', ''),
    'silk_rolls': ('silkshop', (179, 187, 239, 203), 'rose|gold|azure|paper', 'dark|door|night'),
    'beast_face': ('tombgate', (22, 176, 80, 259), 'tomb', ''),
    'plum_branch': ('taogate', (68, 65, 194, 94), 'white|slate', ''),
    'plum_stem': ('taogate', (30, 120, 54, 200), 'white|slate', ''),
    'notices': ('board', (26, 44, 93, 87), 'paper|wood', ''),
    'black_flag': ('watchtower', (72, 4, 119, 29), 'soot', ''),
    'greens': ('greenshop', (12, 82, 131, 121), 'green|paper|fire', 'dark|night'),
    'folded': ('redshop', (14, 81, 76, 118), 'rose|gold|blue|paper|white', 'wood|dark|night'),
    'firewood': ('smalltile', (197, 143, 270, 200), 'gold|log|night', ''),
}


def word(text, size):
    font = ImageFont.truetype(FONT, size, index=2)
    box = font.getbbox(text)
    wide, high = box[2] - box[0] + size, box[3] - box[1] + size // 2 + 4
    art = Image.new('L', (wide, high), 0)
    ImageDraw.Draw(art).text(((wide - box[2] + box[0]) // 2 - box[0], (high - box[3] + box[1]) // 2 - box[1]), text, 255, font)
    ink = np.array(art) > 95
    ink |= np.roll(np.array(art) > 150, 1, 1)                    # 획을 한 칸 굵게
    tone = np.where(ink, 14.6, 1.6)
    tone[:2] = tone[-2:] = 13.0
    tone[:, :2] = tone[:, -2:] = 13.0
    tone[0] = tone[:, 0] = 14.0
    return tone


def nearest(art, names):
    """도트마다 가장 가까운 (색 번호, 단)."""
    table = np.array([kit.RAMPS[n] for n in names], float)
    far = (((art[:, :, None, None] - table[None, None]) * (0.9, 1.2, 0.8)) ** 2).sum(-1)
    return far.min((2, 3)), far.reshape(*art.shape[:2], -1).argmin(-1)


def crop(name, box, keep, drop):
    art = np.array(Image.open(f'Assets/Resources/Stage/Fields/{name}.png').convert('RGBA'))[box[1]:box[3], box[0]:box[2]].astype(float)
    far, which = nearest(art[..., :3], keep.split('|'))
    tone = which // 6 * 10.0 + which % 6
    empty = art[..., 3] < 128
    if drop:
        other, _ = nearest(art[..., :3], drop.split('|'))
        loose = empty | (other < far)
        marks, _ = ndimage.label(np.pad(loose, 1, constant_values=True), np.ones((3, 3)))
        empty |= (marks == marks[0, 0])[1:-1, 1:-1]
        marks, count = ndimage.label(~empty, np.ones((3, 3)))        # 떨어진 부스러기를 지운다
        sizes = ndimage.sum(~empty, marks, range(1, count + 1))
        for k, size in enumerate(sizes, 1):
            if size < max(12, sizes.max() * 0.04):
                empty |= marks == k
    return np.where(empty, -1, tone)


def main():
    made = {name: word(text, size) for name, (text, size, _) in WORDS.items()}
    made.update({name: crop(*plan) for name, plan in CUTS.items()})
    np.savez_compressed(os.path.join(HERE, 'houses', 'parts.npz'), **made)
    if len(sys.argv) > 1:
        sheet, x, y, tall = Image.new('RGB', (1500, 1500), (120, 130, 110)), 4, 4, 0
        for name, tone in made.items():
            names = (CUTS[name][2] if name in CUTS else 'dark|gold').split('|')
            table = np.array([kit.RAMPS[n] for n in names], np.uint8)
            art = table[np.clip(tone // 10, 0, len(names) - 1).astype(int), np.clip(np.round(tone % 10), 0, 5).astype(int)]
            art[tone < 0] = (120, 130, 110)
            im = Image.fromarray(art).resize((art.shape[1] * 3, art.shape[0] * 3), 0)
            if x + im.width > 1496:
                x, y, tall = 4, y + tall + 14, 0
            sheet.paste(im, (x, y + 11))
            ImageDraw.Draw(sheet).text((x, y), name, (255, 255, 255))
            x, tall = x + im.width + 8, max(tall, im.height)
        sheet.save(sys.argv[1])
    print('조각', len(made))


main()
