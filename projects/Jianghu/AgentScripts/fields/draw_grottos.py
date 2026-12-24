"""숨은 석실 네 곳. 어둠 위에 떠 있는 바닥 하나와 뒤쪽 바위벽, 기둥, 등불로 짓는다.

혼자 돌린다 — python AgentScripts/fields/draw_grottos.py
석실과, 석실이 숨은 땅(HOSTS)만 새로 쓰고 다른 지도는 건드리지 않는다.
"""
import sys

import draw_fields
import draw_wilds

HOSTS = ("흑풍산 봉우리", "북망산 뒷비탈", "소림사 뒷산", "서역 눈길")

DARK = ["공기 밤 반딧불", "해 0.7 58 -24 A8B4D8", "안개 16 46 141A28", "노출 1.0", "소리 night"]


def grotto(name, to, floor, edge, sky, lamp, back, props):
    a = draw_fields.Land(name, 32, 22, "@")
    for line in DARK + ["하늘빛 " + sky]:
        a.look(line)
    a.blob(16, 11.5, 12.6, 7.6, edge, "@")
    a.blob(16, 11.5, 11, 6.2, floor, edge)
    a.path([(16, 0), (16, 9)], 3.4, edge, "@")
    for i, x in enumerate((6.4, 11.2, 16, 20.8, 25.6)):
        a.stand(back[i % len(back)], x, 17 + (0.8 if i in (1, 3) else 0) + (1 if i == 2 else 0), 5.4 if i != 2 else 6.2, solid=1.2)
    for x, z in ((7, 13.8), (25, 13.8), (8.4, 6.6), (23.6, 6.6)):
        a.stand("cavepillar", x, z, 3.8, solid=0.7, foot=1)
    for x, z, h in ((5.2, 10.6, 1.6), (27, 10.2, 1.9), (12.6, 5, 1.2), (20.4, 4.8, 1.4)):
        a.stand("stalagmite", x, z, h, solid=0.4, foot=0.8)
    for name_, x, z, h, solid in props:
        a.stand(name_, x, z, h, solid=solid)
    for x, z, power, far in ((16, 14.4, 7, 9), (8.6, 12.6, 5, 7), (23.4, 12.6, 5, 7), (16, 3.6, 4, 6)):
        a.look("등불 %g 2.4 %g %g %g %s" % (x, z, power, far, lamp))
    a.gate(to, 16, 1.4)
    for word, x, z in (("석실 한가운데", 16, 12), ("석실 왼쪽", 10.4, 11), ("석실 오른쪽", 21.6, 11), ("석실 입구", 13.4, 7.6)):
        a.clear(x, z, 1)
        a.name_spot(word, x, z)
    return a


def grottos():
    return [
        grotto("곰굴 석실", "흑풍산 봉우리", "%", "a", "5A5668 241E1C", "FFA24A", ("cliffwall", "cliff"), [("brazier", 13, 14.6, 1.6, 0.4), ("brazier", 19, 14.6, 1.6, 0.4), ("logs", 25.6, 9, 1.1, 0.5)]),
        grotto("이름 없는 석실", "북망산 뒷비탈", "k", "a", "4C5C74 1E2430", "7FC8FF", ("cliffwall", "cliffwall", "cliff"), [("swordmound", 16, 15, 2.2, 0.8), ("steles", 10.6, 14.4, 1.6, 0.4), ("steles", 21.6, 14.4, 1.6, 0.4)]),
        grotto("면벽 석실", "소림사 뒷산", "h", "%", "6A6458 2A241C", "FFD078", ("cliff", "cliffwall"), [("stonebuddha", 16, 14.8, 3, 0.9), ("censer", 12.4, 14, 1.3, 0.4), ("censer", 19.6, 14, 1.3, 0.4)]),
        grotto("얼음 석실", "서역 눈길", "s", "a", "6C80A8 28303E", "9FD4FF", ("snow_wall", "cliff"), [("cairnflag", 11.6, 14.6, 2, 0.5), ("cairnflag", 20.4, 14.6, 2, 0.5)]),
    ]


if __name__ == "__main__":
    made = [land for land in draw_wilds.all_lands(draw_fields) if land.name in HOSTS] + grottos()
    for land in made:
        land.save()
    if len(sys.argv) > 1:
        draw_fields.preview(made, sys.argv[1])
