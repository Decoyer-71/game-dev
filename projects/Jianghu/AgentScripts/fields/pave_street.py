# -*- coding: utf-8 -*-
"""돌길 타일을 짓는다 → Resources/Stage/Tiles/<이름>.png (12m × 12m, 1m = 32칸, 사방이 이어진다)

  python AgentScripts/fields/pave_street.py                 청하진의 street
  python AgentScripts/fields/pave_street.py luoyang         towns/luoyang.py 의 PAVE 대로

줄마다 높이가 다르고 돌마다 폭과 빛깔이 다르다. 돌 틈에는 흙과 이끼가 끼고, 몇 장은 금이 가거나 닳았다.
"""
import importlib
import os
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SIDE = 384
STONE = [(208, 174, 138), (196, 162, 130), (218, 186, 148), (188, 158, 134), (204, 168, 126), (182, 154, 138), (212, 180, 152)]


def pave(name, stones=STONE, joint=(118, 96, 80), soil=(138, 112, 88), moss=(112, 122, 70), talls=(10, 12, 13, 15, 17), wides=(14, 33),
         bare=0.42, creep=0.98, sinks=0.10, cracks=0.13, seed=7):
    """talls · wides 는 돌의 높이와 폭(칸). bare 가 낮으면 돌 틈의 이끼가, creep 이 낮으면 돌 위로 번진 이끼가 많다."""
    dice = np.random.RandomState(seed)

    def smooth(cell):
        """사방이 이어지는 부드러운 얼룩. -1~1"""
        n = SIDE // cell
        grid = dice.uniform(-1, 1, (n, n))
        t = np.arange(SIDE) / float(cell)
        i, f = t.astype(int) % n, t - np.floor(t)
        f = f * f * (3 - 2 * f)
        a = grid[i][:, i] * (1 - f) + grid[i][:, (i + 1) % n] * f
        b = grid[(i + 1) % n][:, i] * (1 - f) + grid[(i + 1) % n][:, (i + 1) % n] * f
        return a * (1 - f[:, None]) + b * f[:, None]

    out = np.zeros((SIDE, SIDE, 3), float)
    out[:] = joint
    mottle, fine, wild = smooth(48), smooth(8), smooth(24)
    out[fine > 0.25] = soil
    out[(wild + fine * 0.6) > bare] = moss

    y = 0
    while y < SIDE:
        tall = int(dice.choice(talls))
        if SIDE - y - tall < min(talls):
            tall = SIDE - y
        x, start = 0, int(dice.randint(0, 30))
        while x < SIDE:
            wide = int(dice.randint(*wides))
            if SIDE - x - wide < wides[0]:
                wide = SIDE - x
            base = np.array(stones[dice.randint(len(stones))], float)
            sunk = dice.uniform() < sinks                      # 가라앉아 흙이 덮인 돌
            gap = 1 if dice.uniform() < 0.6 else 2
            cut = [int(dice.randint(2, 5)) for _ in range(4)]   # 네 귀의 닳은 정도
            h, w = tall - gap, wide - gap
            for j in range(h):
                for i in range(w):
                    ends = ((i, j, cut[0]), (w - 1 - i, j, cut[1]), (i, h - 1 - j, cut[2]), (w - 1 - i, h - 1 - j, cut[3]))
                    if any(a + b < c for a, b, c in ends):
                        continue
                    py, px = (y + j) % SIDE, (x + start + i) % SIDE
                    k = 1.0 + round(mottle[py, px] * 2) * 0.035 + (0.05 if fine[py, px] > 0.45 else -0.05 if fine[py, px] < -0.5 else 0)
                    if j == 0 or (i == 0 and j < h - 2):
                        k += 0.13
                    elif j >= h - 2 or i == w - 1:
                        k -= 0.17
                    c = base * k
                    if sunk:
                        c = c * 0.62 + np.array(soil) * 0.38
                    if (wild[py, px] + fine[py, px] * 0.7) > creep and (j < 3 or j > h - 4 or i < 3 or i > w - 4):
                        c = np.array(moss) * (1.12 if fine[py, px] > 0.3 else 0.95)
                    out[py, px] = c
            if dice.uniform() < cracks and w > 18:              # 금
                i, j = int(dice.randint(5, w - 5)), 1
                while j < h - 1:
                    out[(y + j) % SIDE, (x + start + i) % SIDE] = base * 0.66
                    j += 1
                    i = int(np.clip(i + dice.choice([-1, 0, 0, 1]), 2, w - 3))
            x += wide
        y += tall

    picture = Image.fromarray(np.clip(out, 0, 255).astype("uint8"))
    picture = picture.quantize(28, dither=Image.Dither.NONE if hasattr(Image, "Dither") else 0).convert("RGB")
    picture.transpose(Image.FLIP_TOP_BOTTOM).save(os.path.join(HERE, "..", "..", "Assets", "Resources", "Stage", "Tiles", name + ".png"))


if __name__ == "__main__":
    if len(sys.argv) < 2:
        pave("street")
    for town in sys.argv[1:]:
        pave(**importlib.import_module("towns." + town).PAVE)
