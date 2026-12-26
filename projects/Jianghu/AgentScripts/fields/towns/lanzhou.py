"""난주와 천마신교 아랫마을의 땅. 본보기는 draw_fields.py 의 village()(청하진)다.

  python AgentScripts/fields/draw_fields.py 난주 "천마신교 아랫마을"        이 땅의 글만 다시 쓴다
"""

# 모래에 반쯤 묻힌 누런 돌. 이끼가 없다
PAVE = dict(name="caravan", stones=[(214, 184, 138), (204, 172, 128), (222, 194, 150), (196, 164, 124), (210, 176, 128)], joint=(170, 136, 96), soil=(204, 170, 122),
            moss=(206, 174, 128), talls=(10, 12, 14, 16), wides=(14, 32), bare=0.35, creep=0.8, sinks=0.38, cracks=0.12, seed=31)


def wards(M, new):
    """draw_wilds.py 의 new 로 짓는 구역."""
    w = new("난주", 54, 34, "자갈길"); a = w.a
    a.path([(0, 5), (18, 4), (36, 6), (54, 4)], 5, "~"); a.path([(0, 8.4), (18, 7.4), (36, 9.4), (54, 7.4)], 2, ":", "a"); w.grow(); a.rect(14, 14, 42, 21, ",")
    w.door("화산", 52.6, 17).door("천마신교", 1.4, 18)
    a.stand("inn", 17, 22, 7, solid=3.2); a.stand("smithy", 28.6, 22.4, 4.8, solid=2.2); a.stand("house", 38.6, 22.6, 4.8, solid=2.2); a.stand("smalltile", 46.4, 21, 4.4, solid=2.2); a.stand("greenshop", 23, 13, 2.9, solid=1.1); a.stand("redshop", 33.4, 12.6, 2.8, solid=1.1)
    a.stand("board", 24.2, 21.6, 2.3, solid=0.4); a.stand("echostele", 21.8, 22, 1.9, solid=0.5); a.stand("cargo", 41.6, 14.6, 1.6, solid=0.8); a.stand("cargo", 9, 23, 1.8, solid=0.9); a.stand("well", 34, 20.6, 1.3, solid=0.8); a.stand("signpost", 47.6, 15.4, 2.1, solid=0.3)
    w.spot("객잔 문", 16, 20.4).spot("대장간", 28.6, 20.6).spot("우물", 35.4, 19.6).spot("말 매는 곳", 41, 13).spot("강가", 24, 9.6).spot("상단 천막", 10, 21).spot("서쪽 언덕", 8, 28.6).spot("동쪽 숲", 49, 27).spot("게시판", 24.2, 20.4)

    w = new("천마신교 아랫마을", 50, 32, "신교"); a = w.a
    w.grow(); w.door("천마신교", 25, 30.6).door("난주", 48.6, 15)
    a.stand("culthouse", 12, 20, 4.6, solid=2.2); a.stand("culthouse", 34, 20.6, 4.6, solid=2.2); a.stand("thatch", 41.6, 21, 4.2, solid=2); a.stand("strawhut", 7, 13, 3.6, solid=1.8); a.stand("well", 20.6, 18.6, 1.3, solid=0.8); a.stand("brazier", 29.4, 18.4, 1.9, solid=0.5); a.look("등불 29.4 1.8 18 9 8 FFA050"); a.stand("jars", 16, 19.4, 1.2, solid=0.5); a.stand("snow_wall", 38, 8, 1.6, solid=0.5); a.stand("cargo", 37.6, 19.4, 1.4, solid=0.6)
    w.spot("우물가", 19.6, 17.4).spot("화로 곁", 30.4, 17).spot("눈길", 39, 10.6).spot("초가 앞", 8, 11.4).spot("마을 뒤", 7, 25).spot("짐 부리는 곳", 38, 17.6)
