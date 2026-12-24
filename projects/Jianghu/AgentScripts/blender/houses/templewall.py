"""소림사 담 — 초록 기와를 얹은 붉은 담. 옆으로 이어 세운다: 너비는 지도가 세우는 간격과 같다."""
import numpy as np

import kit

TALL = 2.6
HALF = 192 / 125 * TALL * 0.98 / 2                 # draw_fields.row 가 너비의 0.98 마다 하나씩 세운다


def worn_red(rng, h, w):
    """벗겨진 붉은 칠. 양 끝은 늘 성해서 이음새가 드러나지 않는다."""
    calm = np.clip(np.minimum(np.arange(w), w - 1 - np.arange(w)) / 14, 0, 1)[None]
    tone = 2.8 + (kit.smooth(rng, h, w, 15) - 0.5) * 1.3 * calm
    lost = (kit.smooth(rng, h, w, 12) + np.abs(np.linspace(-0.4, 1, h))[:, None] * 0.22) * calm
    bare = lost > np.quantile(lost, 0.87)
    tone = np.where(bare, 12.6 + kit.smooth(rng, h, w, 5) - (bare & ~np.roll(bare, 1, 0)) * 1.5, tone)
    tone[:3] = 1.0
    return tone


def segment(m, x0, x1, z=0.0, ribs=None):
    front, middle = z + 0.08, z + 0.30
    low, rise = 2.30, 0.40
    m.box(x0, x1, 0, 0.42, front - 0.07, middle + 0.3, 'stone', kit.bricks(10, 22, 3.0), 'bdlr')
    m.wall(x0, x1, 0.42, 1.72, front, None, 'red|stone', worn_red)
    m.box(x0, x1, 1.68, 1.80, front - 0.06, front, 'door', lambda r, h, w: np.repeat(np.linspace(4, 1, h)[:, None], w, 1), 'blr')
    m.quad([(x0, 1.80, front), (x0, 2.34, front), (x1, 2.34, front), (x1, 1.80, front)], (0, 0, -1), 'red', kit.flat(2.4))
    count = max(1, round((x1 - x0) / 0.98))
    for k in range(count):
        x = x0 + (x1 - x0) * (k + 0.5) / count
        m.yoke(x, 1.80, front, 'log', 1.0, 0.10)
    m.box(x0, x1, 2.10, 2.20, front - 0.16, front, 'red', lambda r, h, w: np.repeat(np.linspace(4, 1, h)[:, None], w, 1), 'blr')
    for sign, x in ((-1, x0), (1, x1)):                      # 줄의 끝을 막는 마구리
        m.quad([(x, 0, front), (x, 2.3, front), (x, 2.3, middle + .3), (x, 0, middle + .3)], (sign, 0, 0), 'red', kit.flat(2.4))
        m.quad([(x, low, z - .18), (x, low + rise, middle), (x, low + rise, middle), (x, low, middle * 2 - z + .18)], (sign, 0, 0), 'red', kit.flat(1.6))
    with m.moved((x0 + x1) / 2):
        half = (x1 - x0) / 2
        y = m.roof(half, half, z - 0.20, middle, middle, low, rise, 0.0, 'jade', (x1 - x0) / (ribs or round((x1 - x0) / 0.262)), 0.27, wood='red', gable=0, ends=False, radius=0.085, fine=0.7)
        even = lambda r, h, w: np.repeat(np.linspace(4.6, 1.2, h)[:, None], w, 1)
        m.box(-half, half, y - 0.05, y + 0.12, middle - 0.10, middle + 0.10, 'jade', even, 'blr')
        m.box(-half, half, y + 0.12, y + 0.20, middle - 0.13, middle + 0.13, 'jade', even, 'blr')


def build(m):
    segment(m, -HALF, HALF, 0.0, 15)
