"""도트 인물 시트에서 굴곡(노멀맵)을 뽑는다 → Resources/Relief/<시트 이름>.png

python AgentScripts/dots/give_relief.py [이름...]   (projects/Jianghu 에서)

판 한 장이라도 몸이 둥글게 빛을 받게 한다. 몸의 가장자리에서 안쪽으로 부풀리고(실루엣), 그림의 밝고 어두운 결을 조금 얹는다(옷 주름).
크기는 시트의 반이다. 시트를 새로 묶으면 다시 돌린다.
"""
import glob
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

DOTS, TARGET = 'Assets/Resources/Dots/', 'Assets/Resources/Relief/'
ROUND, FOLD = 11.0, 1.6          # 부푸는 폭(도트) · 주름의 세기


def relief(picture):
    art = np.array(Image.open(picture).convert('RGBA')).astype(np.float32) / 255
    solid = art[..., 3] > 0.5
    far = np.clip(ndimage.distance_transform_edt(solid) / ROUND, 0, 1)
    height = np.sqrt(1 - (1 - far) ** 2) * ROUND * 0.9
    light = art[..., :3].mean(-1)
    mass = np.maximum(0.05, ndimage.gaussian_filter(solid.astype(np.float32), 1.0))
    fold = ndimage.gaussian_filter(np.where(solid, light, 0), 1.0) / mass
    broad = ndimage.gaussian_filter(np.where(solid, light, 0), 5.0) / np.maximum(0.05, ndimage.gaussian_filter(solid.astype(np.float32), 5.0))
    height = ndimage.gaussian_filter(height, 1.0) + (fold - broad) * FOLD * 4
    height = height[::2, ::2]
    down, right = np.gradient(height)
    normal = np.stack([-right / 2, down / 2, np.ones_like(right)], -1)
    normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
    normal[~solid[::2, ::2]] = (0, 0, 1)
    out = np.full(normal.shape[:2] + (4,), 255, np.uint8)
    out[..., :3] = np.round((normal * 0.5 + 0.5) * 255)
    return Image.fromarray(out)


def main(only):
    count = 0
    for folder, _, files in os.walk(DOTS):
        for name in files:
            if not name.endswith('.png') or name.endswith('_얼굴.png') or (only and name[:-4] not in only):
                continue
            target = TARGET + os.path.relpath(folder, DOTS).replace('\\', '/').strip('.') + '/'
            os.makedirs(target, exist_ok=True)
            relief(folder + '/' + name).save(target + name)
            count += 1
    print('굴곡', count)


if __name__ == '__main__':
    main(sys.argv[1:])
