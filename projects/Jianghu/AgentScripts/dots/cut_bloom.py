# -*- coding: utf-8 -*-
"""특성망의 둘째 특성 문양 열다섯(ArtDrafts/raw/trait/trait_6.png, 4×4)과 개화 연꽃(ArtDrafts/raw/bloom/lotus.png)을 게임에 넣는다.

python AgentScripts/dots/cut_bloom.py        (projects/Jianghu 에서)

여기 적힌 이름의 파일만 쓴다. 다른 특성 문양은 건드리지 않는다.
"""
from PIL import Image

NAMES = ("흙에_그린_초식 떨리지_않는_손 동틀_녘의_물지게 장부_밖의_셈 웃으며_찌르기 사백_식구의_밥 두_번_묻지_않는_법 다정한_선고 "
         "봉인이_남긴_길 세_줄짜리_보고서 칼집째로 서서_조는_재주 눈짓_하나 대신_맞는_팔 모닥불_곁의_잠").split()


def main():
    sheet = Image.open("ArtDrafts/raw/trait/trait_6.png").convert("RGBA")
    cell = sheet.width // 4
    for i, name in enumerate(NAMES):
        icon = sheet.crop((i % 4 * cell, i // 4 * cell, (i % 4 + 1) * cell, (i // 4 + 1) * cell))
        icon = icon.crop(icon.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox())
        side = max(icon.size) + 8
        square = Image.new("RGBA", (side, side))
        square.paste(icon, ((side - icon.width) // 2, (side - icon.height) // 2))
        square.save("Assets/Resources/Traits/" + name.replace("_", " ") + ".png")
    lotus = Image.open("ArtDrafts/raw/bloom/lotus.png").convert("RGBA")
    solid = Image.new("RGBA", lotus.size, (96, 90, 100, 255))        # 꽃잎이 비치지 않게 잿빛을 받친다
    solid.alpha_composite(lotus)
    solid.putalpha(lotus.getchannel("A").point(lambda a: 255 if a > 8 else 0))
    solid.save("Assets/Resources/Ui/bloom_lotus.png")
    print(len(NAMES), "+ 1")


if __name__ == "__main__":
    main()
