# -*- coding: utf-8 -*-
"""동료의 길이 주는 특성(Story/ways.txt)의 문양 마흔넷(ArtDrafts/raw/trait/trait_7~9.png, 4×4)을 게임에 넣는다.

python AgentScripts/dots/cut_ways.py        (projects/Jianghu 에서)

판의 차례가 ways.txt 의 차례다. 특성을 더하면 새 판을 그리고 아래에 한 줄을 더한다.
"""
from PIL import Image

SHEETS = {
    7: "둘째 수의 상대, 삯 없는 나루, 도련님의 앞물, 내리지 않은 판결, 흔들리지 않는 배, 줄이지 않는 주먹, 담을 따라 난 발자국, 깨우지 않는 비질, 또 온 손님, 반값의 독, 앞에 선 사람, 먼저 일어난 아침, 식기를 기다린 차, 그늘 반쪽, 마흔한 번째 못, 함께 참은 숨",
    8: "밤을 맡은 귀, 지키는 문 한 장, 배 밑판 문, 삼백한 권째 첫 줄, 두 판관의 붓, 한 줄로 줄인 글, 걸지 않은 판, 반반의 판돈, 적히지 않은 백 판, 두 사람이 놓는 돌, 밑지지 않는 후퇴, 적장의 자리, 백서른 집, 외상 떡값, 호피 이불, 비워 둔 죄목",
    9: "묻지 않은 죄, 낮잠에 씌운 우산, 벌을 청한 손, 열흘에 아홉 번, 봉인을 짚은 손끝, 세 번 짚은 맥, 세 닢짜리 단추, 흰 실의 수, 제 손으로 긋는 줄, 새로 쓴 장부, 이름을 찾는 벌, 용서받은 불씨",
}


def main():
    for number, names in SHEETS.items():
        sheet = Image.open("ArtDrafts/raw/trait/trait_%d.png" % number).convert("RGBA")
        cell = sheet.width // 4
        for i, name in enumerate(names.split(", ")):
            icon = sheet.crop((i % 4 * cell, i // 4 * cell, (i % 4 + 1) * cell, (i // 4 + 1) * cell))
            icon = icon.crop(icon.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox())
            side = max(icon.size) + 8
            square = Image.new("RGBA", (side, side))
            square.paste(icon, ((side - icon.width) // 2, (side - icon.height) // 2))
            square.save("Assets/Resources/Traits/" + name + ".png")


if __name__ == "__main__":
    main()
