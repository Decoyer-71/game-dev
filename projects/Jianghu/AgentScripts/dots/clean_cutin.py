# -*- coding: utf-8 -*-
"""절초 원화의 뒷손질 — 초록 물을 빼고, 앞머리에 노랗게 탄 테두리 빛을 머리색으로 되돌린다.

쓰는 법: python AgentScripts/dots/clean_cutin.py <그림> <낼 곳> [머리 테두리 x,y,x,y,…] [칼날 늘리기 x,y0,y1,배율] [온몸 색 r,g,b 배율]
  쓰지 않는 자리는 -
머리 테두리(다각형) 안의 따뜻한 점만 머리색의 밝은 단으로 바꾼다. 살빛과 색으로는 갈리지 않으니 얼굴 · 귀 · 목이 들지 않게 짚는다. 칼날 늘리기는 수평으로 누운 날에만 쓴다.
"""
import sys
import numpy as np
from PIL import Image, ImageDraw

HAIR = np.array([118.0, 90.0, 98.0])   # 열아홉의 머리에서 가장 밝은 단


def grow(mask):
    out = mask.copy()
    out[1:] |= mask[:-1]; out[:-1] |= mask[1:]; out[:, 1:] |= mask[:, :-1]; out[:, :-1] |= mask[:, 1:]
    return out


def main(src, dst, hair=None, blade=None, tint=None):
    a = np.array(Image.open(src).convert('RGB')).astype(float)
    back = (a[..., 1] > 170) & (a[..., 0] < 120) & (a[..., 2] < 120)
    if blade:
        x, y0, y1, scale = blade
        strip = np.zeros_like(a[y0:y1, x:]); strip[..., 1] = 255
        end = x + int(np.where(~back[y0:y1, x:].all(axis=0))[0].max()) + 1
        wide = int((end - x) * scale)
        assert x + wide < a.shape[1]
        strip[:, :wide] = a[y0:y1, x + (np.arange(wide) / scale).astype(int)]
        a[y0:y1, x:] = strip
        back = (a[..., 1] > 170) & (a[..., 0] < 120) & (a[..., 2] < 120)
    near = back.copy()
    for _ in range(5): near = grow(near)
    top = np.maximum(a[..., 0], a[..., 2])
    spill = near & ~back & (a[..., 1] > top + 6)
    a[..., 1] = np.where(spill, top, a[..., 1])
    sour = near & ~back & (a[..., 1] > a[..., 0] * 0.86) & (a[..., 2] < a[..., 0] * 0.7)   # 갈색 머리 끝에 남은 풀빛
    a[..., 1] = np.where(sour, a[..., 0] * 0.68, a[..., 1])
    burnt = 0
    if hair:
        zone = Image.new('L', (a.shape[1], a.shape[0]), 0)
        ImageDraw.Draw(zone).polygon(hair, fill=1)
        r, b = a[..., 0], a[..., 2]
        hit = (np.array(zone) > 0) & ~back & (r > b + 26) & (r > 95)
        light = a.mean(axis=2)[hit] / 165.0
        a[hit] = np.clip(HAIR * light[:, None], 0, 255)
        burnt = int(hit.sum())
    if tint: a = np.clip(a * np.array(tint), 0, 255)
    a[back] = (0, 255, 0)
    Image.fromarray(a.astype('uint8')).save(dst)
    print(dst, 'spill', int(spill.sum()), 'hair', burnt)


def ints(text): return tuple(float(v) if '.' in v else int(v) for v in text.split(','))


if __name__ == '__main__':
    rest = [ints(v) if v != '-' else None for v in sys.argv[3:]]
    main(sys.argv[1], sys.argv[2], *rest)
