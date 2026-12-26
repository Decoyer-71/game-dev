"""개봉의 땅. 무지개다리가 변하(汴河)를 건너고, 그 밑에 개방의 총타가 있다.

  python AgentScripts/fields/draw_fields.py 개봉        이 땅의 글만 다시 쓴다

⚠ 자리의 이름과 좌표는 이야기(ch33.txt · folk.txt)가 쓴다. 거리를 새로 지을 때도 옮기지 않는다.
"""


def wards(M, new):
    w = new("개봉", 54, 34, "도성"); a = w.a
    a.look("시야 39")
    a.path([(0, 8), (54, 8)], 4.4, "~"); w.grow()
    a.path([(1, 17), (53, 17)], 6, "x"); a.path([(27, 17), (27, 30)], 4, "x"); a.path([(27, 17), (27, 3)], 4, "x"); a.rect(25, 4, 29, 12, "=")
    a.blob(12, 4, 8, 3, ","); a.blob(41, 20, 8, 3, "x")
    w.hub = (27, 17); w.door("낙양", 1.4, 17)
    a.stand("inn", 14, 23, 7, solid=3.2); a.stand("armory", 35.4, 23, 4.9, solid=2.2); a.stand("hqgate", 27, 30, 8, solid=2.6); a.stand("arena", 45, 22, 3, solid=4.7)
    a.stand("board", 21.4, 21.6, 2.3, solid=0.4); a.stand("echostele", 30.6, 21.8, 1.9, solid=0.5); a.stand("well", 20, 13.4, 1.3, solid=0.8)
    w.spot("다리 위", 27, 8).spot("다리 밑", 20, 4).spot("거지들의 화톳불", 12, 4.6).spot("투기장 앞", 45, 16.6).spot("관아 앞", 27, 25).spot("객잔 문", 14, 19.6).spot("강가 좌판", 38, 12.4).spot("성벽 밑", 48, 27).spot("서쪽 길머리", 5, 17)
