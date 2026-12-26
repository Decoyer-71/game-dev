# -*- coding: utf-8 -*-
"""절초 그림책에서 빠르게 흩날리는 천에 밴 초록을 걷는다. 그림책을 구운 뒤 그 사람에게 한 번 돌린다.

  python AgentScripts/dots/mend_sash.py 단목비      붉은 띠와 옷자락의 누런 끝
  python AgentScripts/dots/mend_sash.py 열아홉      보랏빛 목도리의 청록빛 끝
"""
import sys
import numpy as np
from PIL import Image

WHO = sys.argv[1]
SHEET, W, H, COLUMNS, PAGES = 'Assets/Resources/Cutin/' + WHO + '_mate_film.png', 512, 480, 8, 64
f = np.asarray(Image.open(SHEET).convert('RGBA')).astype(np.int32).copy()


def red_sash():
    mended = 0
    for page in range(PAGES):
        top, left = page // COLUMNS * H, page % COLUMNS * W
        cell = f[top + 310:top + H, left:left + W]
        r, g, b = cell[..., 0], cell[..., 1], cell[..., 2]
        stained = (cell[..., 3] > 0) & (g > b * 1.2 + 6) & (r > 70)
        across = np.arange(W)[None, :]
        if page < 15:
            stained &= (across < 130) | (across > 230)          # 내린 손의 금빛 코등이는 그대로 둔다
        if page >= 55:
            stained &= across < 340                             # 뻗은 손과 칼자루
        cell[..., 0] = np.where(stained, np.clip(r * 1.08, 0, 205), r)
        cell[..., 1] = np.where(stained, np.minimum(g, (b * 1.05 + r * 0.1).astype(np.int32)), g)
        mended += int(stained.sum())
    return mended


def violet_scarf():
    r, g, b = f[..., 0], f[..., 1], f[..., 2]
    top, low = f[..., :3].max(-1), f[..., :3].min(-1)
    stained = (f[..., 3] > 0) & (g > r) & (top - low > 26)          # 칼의 은빛은 빛깔이 거의 없어 걸리지 않는다
    blue = np.maximum(b, g)
    f[..., 0] = np.where(stained, (blue * 0.71).astype(np.int32), r)          # 목도리의 가운데 빛 135 123 189 의 비율
    f[..., 1] = np.where(stained, (blue * 0.65).astype(np.int32), g)
    f[..., 2] = np.where(stained, blue, b)
    return int(stained.sum())


print('고친 점', {'단목비': red_sash, '열아홉': violet_scarf}[WHO]())
Image.fromarray(f.astype(np.uint8)).save(SHEET)
