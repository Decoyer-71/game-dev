# -*- coding: utf-8 -*-
"""4×4 로 그린 아이콘 판을 낱장으로 자른다 → Resources/Gear/<그림>.png · Resources/Traits/<특성>.png

python AgentScripts/dots/cut_gear.py <그림 폴더> [traits|goods]   (projects/Jianghu 에서)

그림 이름은 Story/items.txt 의 이름, 또는 그 「그림」 이 가리키는 이름이다.
"""
import os
import sys

from PIL import Image

SHEETS = [
    "철검 용천검 박도 참마도 장창 구련창 소도 추혼비 가죽_권갑 철골_권갑 삿갓 영웅건 봉황관 무명옷 비단_도포 천잠보의",
    "짚신 가죽_장화 답설화 옥패 염주 호심경 스승의_검 화산_매화검 유엽비도 먹빛_검 물뱀도 곽대산의_대도 호랑이_이빨 흑풍_호피 벽산도 그믐_두건",
    "월영비 총관의_학창의 군자검 매화_비녀 낙매검 백팔염주 금강권갑 침묵의_가사 달마의_신 자하관 자하신검 무영화 저승_등불 물뱀_가죽신 쌍어비 쇠사슬_띠",
    "적철도 수룡피_장화 교룡도 붉은_견갑 염왕창 은부채 독사아 무면 단죄검 혈교의_적포 혈옥_가락지 황하_철갓 황하철권 사막의_두건 봉화지기의_외투 태을창",
]
GOODS = [
    "약초 금창약 산삼 송이버섯 철광석 한철_조각 탁주 잉어 매화차 향 붉은_댕기 들꽃 작은_짚신 젖은_종이_보따리 쌀_한_자루 등잔_기름",
    "빈_지환 붕어 메기 쏘가리 자라 물풀 헌_짚신 비단_주머니 붉은_글 붉은_봉투 무공서책 은전꾸러미",
]
TRAITS = [
    "깊은_뿌리 우직한_숨 읽히는_검 물뱀의_눈 싸움꾼 거른_아침 천무지체 단전밀봉 천_번의_첫_수 서른_해의_팔 쓸고_또_쓴_마당 꽃_던지는_손 마흔_해의_구름 식지_않는_잔 서른_해의_보초 감은_한쪽_눈",
    "문짝_지는_등 삼백_권의_눈 남은_한_팔 흔들리지_않는_창끝 범에게_배운_몸 젖지_않는_걸음 식은_손 손톱 한_땀 소리_없는_발 불_곁의_열한_해",
    "선봉조장의_팔 담_밑의_여섯_해 벼랑의_열_해 고여_있던_물 서른_해의_구령 뜨지_않는_왼눈 한_달에_아홉_장 외운_삼백_권 백_판의_주먹 사백_번의_진_싸움 물려_나온_목숨 접지_않는_우산 눈에_묻은_손 한_번_멎은_맥 단추만_한_틈 성화대의_백_바퀴",
    "그림자의_걸음 문짝_두_장 추격대장의_발",
    "스승의_눈 빚_갚는_검 사당의_비 밑장_보는_눈 먼저_뜨는_배 물살_타기 판결하는_눈 성화의_숨 식지_않는_몸 졸음_속의_한_칼 귀찮은_손짓 낮잠의_둑 등_뒤의_눈 맞춘_숨 함께_걷는_다리 삼화취정",
]


def main():
    home, stem, lists = {"traits": ("Assets/Resources/Traits/", "trait", TRAITS), "goods": ("Assets/Resources/Goods/", "goods", GOODS)}.get(
        sys.argv[2] if len(sys.argv) > 2 else "", ("Assets/Resources/Gear/", "gear", SHEETS))
    os.makedirs(home, exist_ok=True)
    for number, names in enumerate(lists):
        sheet = Image.open(os.path.join(sys.argv[1], "%s_%d.png" % (stem, number + 1))).convert("RGBA")
        cell = sheet.width // 4
        for i, name in enumerate(names.split()):
            icon = sheet.crop((i % 4 * cell, i // 4 * cell, (i % 4 + 1) * cell, (i // 4 + 1) * cell))
            icon = icon.crop(icon.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox())
            side = max(icon.size) + 8
            square = Image.new("RGBA", (side, side))
            square.paste(icon, ((side - icon.width) // 2, (side - icon.height) // 2))
            square.save(home + name.replace("_", " ") + ".png")
    print(len(os.listdir(home)))


if __name__ == "__main__":
    main()
