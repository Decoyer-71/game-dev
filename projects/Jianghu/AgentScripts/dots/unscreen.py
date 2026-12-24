"""초록 바탕에 그린 도트를 바탕 없는 그림으로 바꾼다 → 다른 폴더에 같은 이름으로.

  python AgentScripts/dots/unscreen.py <결과 폴더> <그림...>

바탕은 (0,255,0) 언저리다. 옷의 초록은 남긴다 — 바탕만큼 밝고 순수한 초록만 뺀다. 가장자리에 번진 초록은 이웃의 가장 큰 붉은·푸른 값까지 낮춘다.
"""
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage


def unscreen(path):
    a = np.array(Image.open(path).convert("RGBA")).astype(np.int16)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    back = (g > 170) & (g - np.maximum(r, b) > 110)
    solid = ~back
    parts, count = ndimage.label(solid, np.ones((3, 3)))
    sizes = ndimage.sum(solid, parts, range(1, count + 1))
    solid &= np.isin(parts, 1 + np.where(sizes >= 24)[0])          # 티끌
    edge = solid & ndimage.binary_dilation(~solid, iterations=2) & (g > np.maximum(r, b) + 24)
    a[..., 1] = np.where(edge, np.maximum(r, b) + 8, g)
    a[..., 3] = np.where(solid, 255, 0)
    a[~solid] = 0
    return Image.fromarray(a.astype("uint8"))


if __name__ == "__main__":
    os.makedirs(sys.argv[1], exist_ok=True)
    for path in sys.argv[2:]:
        unscreen(path).save(os.path.join(sys.argv[1], os.path.basename(path)))
