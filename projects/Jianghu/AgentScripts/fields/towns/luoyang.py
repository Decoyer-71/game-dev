"""낙양과 세 구역의 땅. 본보기는 draw_fields.py 의 village()(청하진)다.

  python AgentScripts/fields/draw_fields.py 낙양 "낙양 남시" "낙양 동촌" "낙양 서원"        이 땅의 글만 다시 쓴다
"""

# 큰길의 돌. 네모반듯하게 다듬은 잿빛 판돌이다
PAVE = dict(name="avenue", stones=[(190, 188, 182), (202, 198, 190), (178, 178, 176), (210, 204, 192), (184, 180, 170)], joint=(120, 114, 106), soil=(146, 134, 116),
            moss=(116, 126, 84), talls=(16, 18, 20), wides=(26, 44), bare=0.6, creep=1.2, sinks=0.05, cracks=0.16, seed=11)


def capital(M):
    Land, aspect = M.Land, M.aspect
    a = Land("낙양", 64, 42, "o")
    a.look("공기 낮 맑음"); a.look("해 1.25 46 -28 FFF2D8"); a.look("안개 28 76 D8E2E8"); a.look("노출 0.4"); a.look("둘레 tree_oak|tree_cherry 5"); a.look("소리 town")
    a.rect(0, 0, 64, 6, "~"); a.path([(0, 7), (64, 7)], 2, ":")
    a.rect(14, 1, 18, 8, "=")
    a.rect(0, 28, 9, 38, "."); a.rect(55, 28, 64, 38, "."); a.rect(24, 9, 39, 14, "."); a.rect(0, 38, 64, 42, ".")
    a.rect(28, 36, 34, 42, ",")
    a.path([(31, 8), (31, 14)], 4, "o"); a.path([(16, 8), (16, 12)], 3, "o")
    a.rim("T", "북", 2, ".", 0.8); a.scatter("Tb", 14, ".", (0, 29, 8, 36)); a.scatter("Tb", 14, ".", (56, 29, 64, 36)); a.scatter("C*b*", 26, ".", (24, 9, 39, 14)); a.scatter("L", 24, "~"); a.scatter("R", 16, "~", (20, 0, 64, 6))
    a.stand("citygate", 31, 36, 9.4, solid=2, foot=0.1)
    w = 9.4 * aspect("citygate") / 2
    a.row("citywall", -6, 31 - w + 0.4, 36, 5.6, 2); a.row("citywall", 31 + w - 0.4, 72, 36, 5.6, 2)
    a.stand("restaurant", 14.5, 24, 9.4, solid=3.4)
    a.stand("armory", 24.4, 26.4, 4.9, solid=2.2)
    a.stand("silkshop", 40, 26.4, 5, solid=2.4)
    a.stand("hqgate", 52, 25, 8, solid=2.6)
    a.stand("house", 5, 24.5, 4.8, solid=2.2)
    a.stand("paifang", 31, 22.6, 5.4)
    a.stand("arena", 47.5, 12.4, 3, solid=4.7)
    a.stand("pond", 21.5, 15, 2.6, solid=1.8)
    a.stand("greenshop", 8.6, 14.4, 2.9, solid=1.1); a.stand("redshop", 13, 11.8, 2.8, solid=1.1)
    a.row("railing", 20, 58, 7.4, 1.1, 0.3, skip=((27.5, 34.5),))
    a.stand("board", 27, 21, 2.3, solid=0.4); a.stand("echostele", 24.6, 20.2, 1.9, solid=0.5); a.stand("lion", 48, 23.6, 1.9, solid=0.6); a.stand("lion", 56, 23.6, 1.9, "뒤집기", solid=0.6)
    a.stand("jars", 20.4, 23.4, 1.2, solid=0.6); a.stand("cauldron", 40.5, 18.6, 1.8, solid=0.6)
    a.stand("boat1", 11, 1.4, 3.4); a.stand("smallshrine", 5, 30.8, 1.9, solid=0.7)
    a.gate("낙양 남시", 16, 2.4); a.gate("낙양 북문 밖", 31, 38.6); a.gate("낙양 동촌", 62.6, 18); a.gate("낙양 서원", 1.4, 18)
    a.rect(28, 34, 34, 40, ",")
    for x, z in ((5, 29.6), (59, 32), (26, 11), (36, 11.5), (31, 38.6)):
        a.clear(x, z, 1.3, ".")
    a.path([(9, 27), (5, 29)], 2, ".", "Tb"); a.path([(56, 28), (59, 32)], 2, ".", "Tb")
    return a


def wards(M, new):
    """draw_wilds.py 의 new 로 짓는 구역."""
    w = new("낙양 남시", 50, 32, "도성"); a = w.a
    a.rect(0, 0, 50, 8, "~"); a.path([(0, 8.6), (50, 8.6)], 2, ":", ".~"); a.scatter("R", 14, "~", (0, 3, 50, 8)); w.grow(); a.rect(8, 13, 44, 20, "o")
    w.hub = (25, 16); w.door("낙양", 25, 30.6)
    a.rect(14, 2, 18, 10, "="); w.walk([(16, 9), (16, 16)], 2.6, "o"); w.doors.append(("낙수나루", 16, 3))
    a.stand("tavern", 11, 20.6, 5, solid=2.4); a.stand("greenshop", 19, 20.4, 2.9, solid=1.1); a.stand("redshop", 31, 20.4, 2.8, solid=1.1); a.stand("silkshop", 39.4, 20.8, 5, solid=2.4)
    a.stand("cargo", 21.4, 11.2, 1.6, solid=0.7); a.stand("boat1", 24, 1.4, 3.4); a.stand("jars", 34.6, 20, 1.2, solid=0.5); a.stand("cauldron", 25.6, 21, 1.6, solid=0.5)
    w.spot("좌판 골목", 29, 17.6).spot("짐 부리는 곳", 22, 9.8).spot("비단전 앞", 39.4, 18.6).spot("뒷골목", 45.6, 25.4).spot("물가 끝", 42, 10.4)

    w = new("낙양 동촌", 48, 32, "들길"); a = w.a
    a.rect(29, 20, 41, 26, "#"); a.path([(0, 7), (20, 5), (34, 8), (48, 6)], 2.4, "~"); w.grow()
    w.door("낙양", 1.4, 18).door("소림사", 46.6, 16)
    a.stand("tilehouse", 12, 22, 4.8, solid=2.4); a.stand("thatch", 21, 23.4, 4.4, solid=2.2); a.stand("watermill", 28, 9.4, 4.6, solid=2); a.stand("well", 17, 19.4, 1.3, solid=0.8); a.stand("veg", 32, 21, 2.2, "눕힘"); a.stand("veg", 37, 21, 2.2, "눕힘")
    w.spot("물레방앗간", 27.6, 8.2).spot("우물가", 18.6, 18.6).spot("마을 타작마당", 24, 20.4).spot("다리 밑", 9, 9.4).spot("동쪽 숲", 42, 28)

    w = new("낙양 서원", 46, 32, "도성"); a = w.a
    w.grow(); a.rect(14, 18, 32, 24, "h")
    w.door("낙양", 44.6, 14).door("화산", 1.4, 14)
    a.stand("taohouse", 23, 24, 5, solid=2.2); a.stand("pavilion", 36, 21, 4.6, solid=1.6, foot=3); a.stand("pond", 9.6, 20, 2.6, solid=1.8); a.stand("steles", 16, 21.6, 1.8, solid=0.4); a.stand("plum_pink", 31, 24.6, 4.8, solid=0.6, foot=1); a.stand("stele", 29.4, 20.4, 2.2, solid=0.5)
    w.spot("서원 마당", 22, 20).spot("정자", 36, 19.4).spot("연못가", 10, 17.8).spot("비석 앞", 29.4, 18.8).spot("담장 밖", 34, 5)
