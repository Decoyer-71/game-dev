# -*- coding: utf-8 -*-
"""위지헌 · 강운 흉상의 흰자를 칠한다 — 그림을 도트로 옮길 때 흰자가 살빛에 묻혔다. 칸 번호는 6px 한 칸 기준이다.

python AgentScripts/dots/fix_eye.py   (projects/Jianghu 에서. 여러 번 돌려도 같다)
"""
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


def main():
    for who, eye in EYES.items():
        im = Image.open(HOME + who + ".png").convert("RGBA")
        for color, cells in eye.items():
            for x, y in cells:
                im.paste(color + (255,), (x * DOT, y * DOT, (x + 1) * DOT, (y + 1) * DOT))
        im.save(HOME + who + ".png")


if __name__ == "__main__":
    main()
