# -*- coding: utf-8 -*-
"""위지헌 · 강운 흉상의 흰자를 칠한다 — 그림을 도트로 옮길 때 흰자가 살빛에 묻혔다. 칸 번호는 6px 한 칸 기준이다.

python AgentScripts/dots/fix_eye.py                          (projects/Jianghu 에서. 여러 번 돌려도 같다)
python AgentScripts/dots/fix_eye.py <모습> <원본.png> <강운 | 도경>   원본에서 흰자와 이를 찾아 되살린다. pack_dots.py bust 바로 다음에 한 번
"""
import sys

import numpy as np
from PIL import Image

HOME, DOT = "Assets/Resources/Portraits/", 6
WHITE, SHADE, DEEP = (236, 231, 228), (178, 171, 190), (120, 112, 136)
EYES = {
    "마교주인공": {
        WHITE: [(119, 86), (120, 86), (121, 86), (122, 86), (127, 86), (128, 86), (140, 86)],
        SHADE: [(118, 85), (119, 85), (120, 85), (121, 85), (118, 86), (143, 86), (144, 86)],
        DEEP: [(117, 85), (122, 85), (127, 85)],
    },
    "주인공": {
        WHITE: [(114, 96), (115, 96), (116, 96), (117, 96), (115, 97), (116, 97), (117, 97), (118, 97), (117, 98), (122, 94), (122, 95), (124, 96), (123, 97), (124, 97), (139, 96)],
        SHADE: [(113, 95), (114, 95), (115, 95), (116, 95), (117, 95), (118, 98), (124, 95), (123, 98), (140, 96)],
        DEEP: [(112, 94), (113, 94), (114, 94), (115, 94), (116, 94), (117, 94)],
    },
}


EYES["마교주인공_법"] = EYES["마교주인공"]
EYES["마교주인공_소교주"] = {
    WHITE: [(121, 84), (122, 84), (123, 84), (124, 84), (125, 84), (130, 84), (131, 84), (143, 84)],
    SHADE: [(120, 83), (121, 83), (122, 83), (123, 83), (124, 83), (120, 84), (146, 84), (147, 84)],
    DEEP: [(119, 83), (125, 83), (130, 83)],
}
EYES["마교주인공_천마"] = {WHITE: [(119, 85), (120, 85), (121, 85), (122, 85), (127, 85), (128, 85), (140, 85)], SHADE: [(118, 85), (119, 84), (120, 84), (121, 84)], DEEP: []}


# 눈과 입이 있는 자리(왼쪽 위 오른쪽 아래)
FACES = {"강운": [(104, 88, 126, 100), (132, 88, 144, 99)], "도경": [(112, 92, 130, 106), (106, 110, 128, 121)]}


def restore(look, raw, face):
    im = Image.open(HOME + look + ".png").convert("RGBA")
    dots = np.array(im.resize((im.width // DOT, im.height // DOT), 0))
    tall, wide = dots.shape[:2]
    source = Image.open(raw).convert("RGBA")
    source = source.crop(source.getbbox()).resize((wide * 3, tall * 3), Image.Resampling.BOX)
    source = np.array(source).reshape(tall, 3, wide, 3, 4)[:, 1, :, 1, :3].astype(int)
    for left, top, right, bottom in FACES[face]:
        for y in range(top, bottom):
            for x in range(left, right):
                c = source[y, x]
                if c.max() > 125 and c[0] - c[2] < 38 and np.ptp(c) < 48:       # 살빛은 붉은 쪽이 훨씬 크다
                    dots[y, x, :3] = WHITE if c.mean() > 200 else SHADE if c.mean() > 150 else DEEP
    Image.fromarray(dots).resize((wide * DOT, tall * DOT), 0).save(HOME + look + ".png")


def main():
    for who, eye in EYES.items():
        im = Image.open(HOME + who + ".png").convert("RGBA")
        for color, cells in eye.items():
            for x, y in cells:
                im.paste(color + (255,), (x * DOT, y * DOT, (x + 1) * DOT, (y + 1) * DOT))
        im.save(HOME + who + ".png")


if __name__ == "__main__":
    restore(*sys.argv[1:]) if len(sys.argv) > 1 else main()
