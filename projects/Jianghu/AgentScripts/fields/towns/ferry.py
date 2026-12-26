"""낙수나루와 어시장의 땅. 본보기는 draw_fields.py 의 village()(청하진)다.

  python AgentScripts/fields/draw_fields.py 낙수나루 "낙수나루 어시장"        이 땅의 글만 다시 쓴다
"""

# 물가의 돌. 젖어서 검푸르고 이끼가 짙다
PAVE = dict(name="wharf", stones=[(150, 152, 152), (138, 142, 146), (162, 160, 154), (130, 134, 138), (146, 142, 136)], joint=(78, 78, 80), soil=(104, 98, 88),
            moss=(88, 110, 74), talls=(10, 12, 14, 17), wides=(15, 34), bare=0.3, creep=0.85, sinks=0.12, cracks=0.12, seed=23)


def ferry(M):
    Land, aspect = M.Land, M.aspect
    a = Land("낙수나루", 52, 34, ".")
    a.look("공기 밤 맑음"); a.look("해 1.1 44 -30 A0B4F0"); a.look("하늘빛 5A70A4 2A2E40"); a.look("안개 16 48 2A4684"); a.look("노출 0.95"); a.look("둘레 tree_oak|pine 5"); a.look("소리 river")
    a.rect(0, 0, 52, 11, "~"); a.path([(0, 11), (12, 12), (26, 10.5), (40, 12), (52, 11)], 2.4, ":")
    a.path([(0, 17), (12, 16), (26, 16), (38, 17), (46, 18)], 3.2, ",")
    a.path([(20, 16), (18, 25), (20, 34)], 2.6, ",")
    a.path([(26, 16), (26, 11)], 2.6, ","); a.path([(38, 17), (38, 12)], 2.6, ",")
    a.rect(24, 3, 28, 12, "="); a.rect(18, 3, 25, 6, "="); a.rect(36, 5, 40, 13, "=")
    a.rect(46, 13, 52, 20, ".", ":,")
    a.scatter("R", 60, "~", (0, 6, 17, 11)); a.scatter("R", 26, "~", (41, 5, 52, 11)); a.scatter("L", 20, "~", (29, 1, 52, 9)); a.scatter("L", 8, "~", (2, 1, 15, 6))
    a.rim("T", "서북동", 3, ".", 0.6); a.scatter("gb*g", 70, "."); a.scatter("Tb", 22, ".", (24, 26, 50, 33)); a.scatter("r", 8, ".:")
    a.stand("tavern", 13, 19.6, 5, solid=2.4)
    a.stand("fisher", 30, 20, 4.4, solid=2.2)
    a.stand("warehouse", 39.5, 21, 4.8, solid=2.4)
    a.stand("pavilion", 47, 15.6, 4.6, solid=1.6, foot=3)
    a.stand("cargo", 34.8, 19, 1.6, solid=0.8)
    a.stand("jars", 17, 19, 1.2, solid=0.6)
    a.stand("boat1", 21.4, 0.8, 3.4); a.stand("boat2", 32.6, 5.4, 2.6); a.stand("boat3", 42.6, 6.6, 1.6)
    a.stand("lamp", 23.4, 11.8, 2.4, solid=0.3); a.stand("lamp", 35.4, 12.6, 2.4, solid=0.3)
    a.stand("board", 22.8, 18.2, 2.3, solid=0.4); a.stand("echostele", 25.2, 17.4, 1.9, solid=0.5)
    a.stand("smallshrine", 8.4, 24.6, 1.9, solid=0.7)
    a.look("등불 23.4 2.1 11.4 9 7"); a.look("등불 35.4 2.1 12.2 9 7"); a.look("등불 13 2.2 18.4 12 8"); a.look("등불 47 2 14.8 8 7")
    a.gate("청하진", 1.2, 17); a.gate("흑풍산", 20, 32.6); a.gate("낙양", 19.4, 4.4); a.gate("낙수나루 어시장", 50.6, 22.4); a.gate("낙수나루 갈대섬", 38, 6)
    a.path([(44, 18.6), (47, 22), (52, 22.4)], 2.4, ",", ".Tbrg*")
    for x, z in ((8.4, 23.4), (44, 26), (32, 27), (47, 14.4), (5, 13), (30, 14)):
        a.clear(x, z, 1.3)
    a.path([(9, 17), (8.4, 23)], 1.6, ".", "Tbr"); a.path([(39, 18), (43, 22), (44, 26)], 1.6, ".", "Tbr"); a.path([(19, 28), (32, 27)], 1.6, ".", "Tbr")
    return a


def wards(M, new):
    """draw_wilds.py 의 new 로 짓는 구역."""
    w = new("낙수나루 어시장", 46, 30, "밤강"); a = w.a
    a.rect(0, 0, 46, 8, "~"); a.path([(0, 8.6), (22, 9.2), (46, 8.4)], 2.4, ":", ".~"); a.scatter("R", 18, "~", (0, 4, 46, 9)); w.grow()
    w.door("낙수나루", 1.4, 16)
    a.rect(18, 2, 22, 10, "="); a.stand("fisher", 9, 20, 4.4, solid=2.2); a.stand("greenshop", 19, 18.4, 2.9, solid=1.1); a.stand("redshop", 27, 18.6, 2.8, solid=1.1); a.stand("warehouse", 37, 20, 4.8, solid=2.4)
    a.stand("cargo", 32.4, 18, 1.6, solid=0.8); a.stand("jars", 23, 18, 1.2, solid=0.5); a.stand("lamp", 24.4, 11.6, 2.4, solid=0.3); a.stand("boat2", 13, 4, 2.6)
    a.look("등불 24.4 2.1 11.2 10 7"); a.look("등불 19 1.8 17 7 6"); a.look("등불 27 1.8 17.2 7 6")
    w.spot("좌판 사이", 23, 16).spot("창고 뒤", 41.6, 24).spot("창고 앞", 36, 17.4).spot("선창", 20, 5, False).spot("그물 말리는 곳", 9, 12.6)
    w.walk([(20, 15), (20, 9)], 2.4)
