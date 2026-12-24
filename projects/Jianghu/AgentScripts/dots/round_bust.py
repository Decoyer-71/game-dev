# -*- coding: utf-8 -*-
"""그림 가장자리에서 곧게 잘린 흉상의 어깨를 둥글게 다듬는다 — 차림 화면처럼 흉상이 화면 가운데 서면 잘린 자리가 보인다.

python AgentScripts/dots/round_bust.py <모습>   (projects/Jianghu 에서. pack_dots.py bust 바로 다음에 한 번만)
"""
import sys

import numpy as np
from PIL import Image

HOME, DOT, DEEP, OUTLINE = "Assets/Resources/Portraits/", 6, 13, (17, 15, 18, 255)


def main(who):
    path = HOME + who + ".png"
    im = Image.open(path).convert("RGBA")
    dots = np.array(im.resize((im.width // DOT, im.height // DOT), 0))
    tall, wide = dots.shape[:2]
    chance = np.random.default_rng(5)
    for side in (0, -1):
        cut = np.where(dots[:, side, 3] > 0)[0]
        if len(cut) < 12:
            continue
        top, before = cut.min(), None
        for y in range(top, tall):
            down, share = y - top, (y - top) / (tall - 1 - top)
            reach = int(round(min(1.6 * down, DEEP * (1 - share) ** 1.4 + 3 + chance.choice([-1, 0, 0, 0, 1]))))      # 털 끝은 살리고 그 밑에서 안으로 들어온다
            for x in range(reach):
                dots[y, x if side == 0 else wide - 1 - x] = 0
            edge = reach if side == 0 else wide - 1 - reach
            low, high = sorted((edge, edge if before is None else before))
            for x in range(low, high + 1):
                if dots[y, x, 3]:
                    dots[y, x] = OUTLINE
            before = edge
    Image.fromarray(dots).resize((wide * DOT, tall * DOT), 0).save(path)


main(sys.argv[1])
