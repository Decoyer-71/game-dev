"""타오르는 도트 불꽃 한 벌을 굽는다 → Assets/Resources/Stage/Fx/flame.png (열두 장 가로, 되풀이된다).

  python AgentScripts/fx/cook_flame.py      (projects/Jianghu 에서)

물방울 모양의 몸을 위로 흐르는 결로 일그러뜨리고 끝을 뜯는다. 결이 열두 장에 정확히 한 바퀴 올라가므로 끝과 처음이 이어진다.
"""
import numpy as np
from PIL import Image
from scipy import ndimage

W, H, FRAMES = 40, 60, 12
RAMP = np.array([(0, 0, 0, 0), (150, 28, 14, 255), (206, 54, 16, 255), (240, 100, 24, 255), (255, 154, 44, 255), (255, 204, 88, 255), (255, 240, 170, 255), (255, 255, 238, 255)], np.uint8)


def grain(rng, high, wide, soft):
    """위아래가 이어지는 결. -1 ~ 1."""
    a = ndimage.gaussian_filter(rng.standard_normal((high, wide)), soft, mode=('wrap', 'nearest'))
    return a / np.abs(a).max()


def main():
    rng = np.random.default_rng(5)
    sway, tear, fine = grain(rng, 48, W, (7, 9)), grain(rng, 48, W, (5, 2.6)), grain(rng, 24, W, (2.2, 1.6))
    y, x = np.mgrid[:H, :W]
    up, across = (H - 1 - y) / (H - 1), (x - (W - 1) / 2) / (W / 2)
    out = []
    for t in range(FRAMES):
        def flow(a):
            high = a.shape[0]
            return ndimage.map_coordinates(a, [(y + t * high / FRAMES) % high, x], order=1, mode='grid-wrap')
        bent = across + flow(sway) * 0.55 * up ** 1.2
        body = np.where(up < 0.16, 0.44 + up * 1.5, 0.68 * (1 - np.clip((up - 0.16) / 0.84, 0, 1) ** 1.35))          # 그 높이의 반 너비
        heat = 1 - np.abs(bent) / np.maximum(body, 0.02) - up * 0.42 + flow(tear) * (0.25 + 0.95 * up) + flow(fine) * 0.35 * up
        level = np.clip(np.floor(np.clip(heat, 0, 1) ** 1.35 * 1.12 * len(RAMP)), 0, len(RAMP) - 1).astype(int)
        parts, count = ndimage.label(level > 0)
        sizes = ndimage.sum(level > 0, parts, range(1, count + 1))
        level[np.isin(parts, 1 + np.where(sizes < 5)[0])] = 0
        out.append(RAMP[level])
    Image.fromarray(np.concatenate(out, 1)).save("Assets/Resources/Stage/Fx/flame.png")


main()
