"""고을에 딸린 구역(십자의 네 끝)과 고을 사이의 걸어가는 길 — draw_fields.py 가 함께 부른다.

한 곳이 한 함수다. 땅의 결(THEMES)을 고르고, 길목 · 이름 붙인 자리 · 세울 것만 적으면 길과 숲은 저절로 깔린다.
이름 붙인 자리는 이야기 파일(wilds.txt · folk.txt …)이 '자리: 폭포 아래' 로 부르고, 거기까지 걸어서 닿게 숲을 튼다.
"""

# 바탕 글자, 길 글자, 두르는 나무, 흩뿌릴 것[(글자들, 100㎡ 마다 몇)], 보이기만 하는 줄
THEMES = {
    "마을숲": (".", ",", "T", [("Tb", 2.2), ("gb*g*", 7), ("r", 0.5)], ["공기 낮 꽃잎", "해 1.25 46 -28 FFF2D8", "안개 26 70 BFE0E6", "노출 0.3", "소리 wind", "둘레 tree_oak|tree_cherry|pine 5"]),
    "대숲": (".", ",", "B", [("BBb", 5), ("gg*", 6), ("r", 0.5)], ["공기 낮 맑음", "해 1.15 40 -30 F0F4D0", "안개 18 52 C4DCC4", "노출 0.3", "소리 wind", "둘레 bamboo 5"]),
    "솔산": ("f", ",", "P", [("PPQ", 6), ("G", 5)], ["공기 노을 맑음", "해 1.35 32 -35 FFC088", "안개 20 56 C08C70", "노출 0.45", "소리 wind", "둘레 pine_big|pine_small 6"]),
    "강가": (".", ",", "T", [("Tb", 1.6), ("gb*g", 6), ("r", 0.6)], ["공기 낮 맑음", "해 1.25 44 -30 FFF4DC", "안개 24 66 C4DCE4", "노출 0.35", "소리 river", "둘레 tree_oak|pine 5"]),
    "밤강": (".", ",", "T", [("Tb", 1.6), ("gb*g", 6), ("r", 0.6)], ["공기 밤 반딧불", "해 1.15 44 -30 A0B4F0", "하늘빛 5A70A4 2A2E40", "안개 16 48 2A4684", "노출 0.95", "소리 river", "둘레 tree_oak|pine 5"]),
    "도성": (".", "o", "T", [("TbC", 2), ("g*b", 5)], ["공기 낮 맑음", "해 1.25 46 -28 FFF2D8", "안개 28 76 D8E2E8", "노출 0.4", "둘레 tree_oak|tree_cherry 5", "소리 town"]),
    "들길": (".", ",", "T", [("Tb", 1.4), ("gb*gg", 7), ("r", 0.6)], ["공기 낮 맑음", "해 1.3 44 -30 FFF0D0", "안개 28 76 D4E2DC", "노출 0.35", "소리 wind", "둘레 tree_oak|pine 5"]),
    "묘지": (";", "a", "K", [("K", 1.8), ("ddD", 6), ("c", 0.8)], ["공기 밤 반딧불", "해 1.25 48 -30 A8BCC4", "하늘빛 74868C 3A4044", "안개 14 46 16303C", "노출 1.35", "둘레 deadtree|crowtree 5", "소리 crow"]),
    "절산": (".", "%", "p", [("pTb", 3), ("gb*g", 6), ("r", 0.7)], ["공기 노을 맑음", "해 1.25 34 -30 FFE4C0", "안개 26 70 F4DCC0", "노출 0.5", "둘레 pine|tree_oak 6", "소리 wind"]),
    "벼랑": (".", "w", "p", [("pC", 2.2), ("gb*g*", 6), ("r", 1)], ["공기 낮 꽃잎", "해 1.25 40 -34 FFF0DC", "안개 24 60 E0E8F4", "노출 0.35", "둘레 rockpeak 9", "소리 wind"]),
    "자갈길": ("a", ",", "t", [("t", 1), ("l", 2)], ["공기 노을 맑음", "해 1.35 34 -32 FFD8A0", "안개 26 74 D8B890", "노출 0.4", "둘레 deadtree|pine 5", "소리 wind"]),
    "설산": ("s", "a", "S", [("SSu", 4), ("u", 1)], ["공기 낮 눈", "해 1.15 36 -32 DCE8FF", "안개 18 56 D4E0F0", "노출 0.15", "둘레 snow_spruce|snow_pine 6", "소리 wind"]),
    "신교": ("s", "k", "S", [("SSu", 2.4), ("u", 1)], ["공기 저녁 눈", "해 1.05 30 -34 FFC8A8", "하늘빛 7C88B8 3A3440", "안개 18 58 8C90B4", "노출 0.5", "둘레 snow_spruce|snow_pine 6", "소리 wind"]),
}


class Wild:
    def __init__(self, M, name, wide, deep, theme):
        self.M = M
        self.ground, self.way, self.tree, self.sown, looks = THEMES[theme]
        self.a = M.Land(name, wide, deep, self.ground)
        for line in looks:
            self.a.look(line)
        self.hub = (wide / 2.0, deep / 2.0)
        self.doors, self.trails, self.sealed = [], [], []

    def grow(self):
        """숲을 두르고 흩뿌린다. 물이나 밭을 먼저 깔고 부른다."""
        a = self.a
        a.rim(self.tree, "서북동남", 2.6, self.ground, 0.62)
        for chars, much in self.sown:
            a.scatter(chars, int(a.wide * a.deep * much / 100), self.ground)
        return self

    def walk(self, points, width=2.6, ch=None):
        """길. 물을 만나면 널다리가 된다."""
        a, ch = self.a, ch or self.way
        for (ax, az), (bx, bz) in zip(points, points[1:]):
            n = int(max(abs(bx - ax), abs(bz - az)) * 4) + 1
            for i in range(n + 1):
                cx, cz = ax + (bx - ax) * i / n, az + (bz - az) * i / n
                for z in range(int(cz - width), int(cz + width) + 1):
                    for x in range(int(cx - width), int(cx + width) + 1):
                        if max(abs(x + 0.5 - cx), abs(z + 0.5 - cz)) <= width / 2.0 and 0 <= x < a.wide and 0 <= z < a.deep:
                            a.cell[z][x] = "=" if self.M.LEGEND[a.cell[z][x]][0] in ("물", "널") else ch
        return self

    def door(self, to, x, z, bend=None):
        """길목. 가운데까지 길을 낸다."""
        ex = 0 if x < 3 else self.a.wide if x > self.a.wide - 3 else x
        ez = 0 if z < 3 else self.a.deep if z > self.a.deep - 3 else z
        self.walk([(ex, ez)] + ([bend] if bend else []) + [self.hub])
        self.doors.append((to, x, z))
        return self

    def secret(self, to, x, z):
        """숨은 석실로 드는 길목. riddles.txt 의 수수께끼를 풀어야 나타난다."""
        self.sealed.append((to, x, z))
        return self

    def stone(self, word, x, z, picture="sealstone", height=1.5):
        """수수께끼의 돌등이나 비석. 그 앞에 서는 자리에 이름이 붙는다."""
        self.a.stand(picture, x, z, height, solid=0.5, foot=0.9)
        return self.spot(word, x, z - 1)

    def spot(self, word, x, z, trail=True):
        self.trails.append((word, x, z, trail))
        return self

    def done(self):
        a = self.a
        for to, x, z in self.doors:
            a.gate(to, x, z)
            self.open_front(x, z)
        for word, x, z, trail in self.trails:
            a.clear(x, z, 1.5)
            if trail:
                self.thread(x, z)
            a.name_spot(word, x, z)
        for to, x, z in self.sealed:
            a.gate(to, x, z)
        return a

    def open_front(self, x, z):
        """길목 앞쪽(화면 아래)의 큰 나무를 걷는다. 들어선 사람이 나무에 가려 안 보인다."""
        for gz in range(max(0, int(z) - 6), min(self.a.deep, int(z) + 2)):
            for gx in range(max(0, int(x) - 4), min(self.a.wide, int(x) + 5)):
                tile = self.M.LEGEND[self.a.cell[gz][gx]]
                if len(tile) > 3 and tile[3] and tile[1] and tile[0] in self.BARE:
                    self.a.cell[gz][gx] = self.BARE[tile[0]]

    BARE = {"풀": ".", "숲": "f", "마른풀": ";", "이끼": "%", "흰돌": "w", "눈": "s", "자갈": "a", "구름": "."}

    def thread(self, x, z):
        """길까지 막힌 나무만 걷어 오솔길을 낸다. 땅의 빛깔은 그대로 둔다."""
        a, (hx, hz) = self.a, self.hub
        n = int(max(abs(hx - x), abs(hz - z)) * 4) + 1
        for i in range(n + 1):
            cx, cz = x + (hx - x) * i / n, z + (hz - z) * i / n
            for dz in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    gx, gz = int(cx) + dx, int(cz) + dz
                    if not (0 <= gx < a.wide and 0 <= gz < a.deep):
                        continue
                    tile = self.M.LEGEND[a.cell[gz][gx]]
                    if tile[0] == "물":
                        a.cell[gz][gx] = "="
                    elif len(tile) > 3 and tile[3]:
                        a.cell[gz][gx] = self.BARE[tile[0]]


def all_lands(M):
    made = []

    def new(name, wide, deep, theme):
        w = Wild(M, name, wide, deep, theme)
        made.append(w)
        return w

    # ─────────────── 청하진 — 네 끝 ───────────────
    w = new("청하진 대숲", 42, 30, "대숲"); a = w.a
    a.path([(0, 6), (14, 8), (26, 4), (42, 6)], 2, "~"); w.grow()
    w.door("청하진", 40.6, 17).door("운대암", 1.4, 20)
    a.stand("smallshrine", 27, 19, 1.9, solid=0.7); a.stand("logs", 14, 12.4, 1.2, solid=0.5); a.stand("dummy", 30.4, 8.6, 1.9, solid=0.5)
    w.spot("대숲 공터", 29, 10).spot("대숲 안쪽", 12, 25).spot("돌감실 뒤", 26.6, 24).spot("개울가", 9, 10.6).spot("갈림길", 20, 17.4)

    w = new("청하진 뒷산", 42, 32, "마을숲"); a = w.a
    w.grow()
    w.door("청하진", 20, 1.4).door("흑풍산", 24, 30.6)
    a.blob(9, 21, 4, 3, ".", ".Tb*gr"); a.stand("cairn", 24.6, 17.6, 1.5, solid=0.6); a.stand("stump", 11, 22.4, 0.7, solid=0.4); a.stand("mound_small", 33, 23, 1.6, solid=1.1)
    w.spot("약수터", 33, 11).spot("산신 나무", 9, 20).spot("오래된 무덤", 33, 21.4).spot("바위 그늘", 9, 8).spot("고갯마루", 23, 24)
    a.stand("shorerock", 34.6, 12.4, 0.9, solid=0.5); a.stand("tree_oak", 7.4, 22.4, 6.4, solid=0.8, foot=1.2)

    w = new("청하진 들녘", 46, 30, "들길"); a = w.a
    a.rect(6, 17, 18, 24, "#"); a.rect(27, 5, 40, 11, "#"); a.rect(28, 19, 38, 25, "#"); w.grow()
    w.door("청하진", 1.4, 14.6).door("낙수나루", 44.6, 15)
    a.stand("thatch", 22.6, 21, 4.4, solid=2.2); a.stand("veg", 9, 18.4, 2.2, "눕힘"); a.stand("veg", 14, 18.4, 2.2, "눕힘"); a.stand("veg", 31, 6.4, 2.2, "눕힘"); a.stand("veg", 36, 6.4, 2.2, "눕힘"); a.stand("cargo", 26.4, 19, 1.4, solid=0.6)
    w.spot("허수아비 옆", 12, 13).spot("농가 앞", 22.6, 18.6).spot("밭두렁", 33, 12.6).spot("들녘 끝", 41, 23).spot("개울목", 8, 5)
    a.stand("dummy", 13.6, 13.8, 1.9, solid=0.4)

    w = new("청하진 강변", 46, 28, "강가"); a = w.a
    a.rect(0, 0, 46, 9, "~"); a.path([(0, 9.6), (16, 10.4), (30, 9), (46, 10)], 2.4, ":", ".~"); a.scatter("R", 30, "~", (0, 5, 46, 10)); a.scatter("L", 10, "~", (0, 0, 46, 5)); w.grow()
    w.hub = (23, 15); w.door("청하진", 22, 26.6)
    a.rect(30, 3, 34, 12, "="); a.stand("fisher", 12, 16, 4.4, solid=2.2); a.stand("boat3", 37.4, 4.6, 1.6); a.stand("jars", 16.6, 15.4, 1.2, solid=0.6); a.stand("campfire", 38, 14.4, 1.5, solid=0.5)
    w.spot("선창 끝", 32, 5.4, False).spot("모닥불", 37, 13.4).spot("갈대밭", 6, 12.4).spot("버드나무 아래", 39, 21).spot("어부의 집", 14.4, 14.6)
    w.walk([(23, 15), (32, 12), (32, 9)], 2.4)

    # ─────────────── 운대암 · 흑풍산 ───────────────
    w = new("운대암 폭포", 40, 32, "대숲"); a = w.a
    a.blob(20, 24, 7, 4, "~"); a.path([(20, 24), (30, 18), (33, 10), (40, 8)], 2.4, "~"); w.grow()
    w.hub = (17, 14); w.door("운대암", 20, 1.4)
    a.stand("cliff", 15.4, 27.4, 6.4, solid=1); a.stand("cliff", 24.6, 27.4, 6.4, solid=1); a.stand("stupa", 10, 17, 1.6, solid=0.5); a.stand("stones", 26, 20, 0.8)
    w.spot("폭포 아래", 17, 18.6).spot("너럭바위", 9, 14.6).spot("약초 비탈", 34, 24).spot("물 건너", 35, 4.6).spot("이끼 낀 길", 8, 25)

    w = new("흑풍산 검은 솔숲", 46, 32, "솔산"); a = w.a
    w.grow(); w.door("흑풍산", 24, 30.6)
    a.stand("campfire", 11.4, 10, 1.5, solid=0.5); a.stand("dugout", 34.6, 22.6, 2.9, solid=1.4); a.stand("totem", 25.6, 21, 2.6, solid=0.4); a.stand("logs", 8.4, 11.6, 1.2, solid=0.5)
    w.spot("산적 모닥불", 11, 8.6).spot("숯가마", 34.6, 20.8).spot("늑대 바위", 38, 8).spot("쓰러진 나무", 9, 24).spot("장승 앞", 24.6, 19)

    w = new("흑풍산 봉우리", 40, 32, "솔산"); a = w.a
    a.rect(0, 22, 40, 32, "@"); a.blob(20, 20, 12, 6, "f", "@"); w.grow(); w.door("흑풍산", 18, 1.4)
    a.stand("cave", 7, 14.6, 5, solid=1.6); a.stand("cairn", 24, 23.4, 1.5, solid=0.6); a.stand("boulder", 32.4, 13, 1.8, solid=0.8)
    w.spot("동굴 앞", 7.4, 12.6).spot("봉우리 끝", 21, 22.4).spot("바람받이 바위", 32, 11.6).spot("솔가지 틈", 32, 5)
    w.stone("동쪽 돌등", 33.4, 18).stone("남쪽 돌등", 23.6, 6.6).stone("서쪽 돌등", 5, 8.6).stone("북쪽 돌등", 16.4, 21).stone("이끼 낀 비석", 11.4, 11, "stele", 1.9).secret("곰굴 석실", 7, 14)

    # ─────────────── 낙수나루 ───────────────
    w = new("낙수나루 어시장", 46, 30, "밤강"); a = w.a
    a.rect(0, 0, 46, 8, "~"); a.path([(0, 8.6), (22, 9.2), (46, 8.4)], 2.4, ":", ".~"); a.scatter("R", 18, "~", (0, 4, 46, 9)); w.grow()
    w.door("낙수나루", 1.4, 16)
    a.rect(18, 2, 22, 10, "="); a.stand("fisher", 9, 20, 4.4, solid=2.2); a.stand("greenshop", 19, 18.4, 2.9, solid=1.1); a.stand("redshop", 27, 18.6, 2.8, solid=1.1); a.stand("warehouse", 37, 20, 4.8, solid=2.4)
    a.stand("cargo", 32.4, 18, 1.6, solid=0.8); a.stand("jars", 23, 18, 1.2, solid=0.5); a.stand("lamp", 24.4, 11.6, 2.4, solid=0.3); a.stand("boat2", 13, 4, 2.6)
    a.look("등불 24.4 2.1 11.2 10 7"); a.look("등불 19 1.8 17 7 6"); a.look("등불 27 1.8 17.2 7 6")
    w.spot("좌판 사이", 23, 16).spot("창고 뒤", 41.6, 24).spot("창고 앞", 36, 17.4).spot("선창", 20, 5, False).spot("그물 말리는 곳", 9, 12.6)
    w.walk([(20, 15), (20, 9)], 2.4)

    w = new("낙수나루 갈대섬", 40, 30, "밤강"); a = w.a
    a.rect(0, 0, 40, 30, "~"); a.blob(20, 15, 15, 9.5, ".", "~"); a.scatter("R", 90, "~"); a.scatter("L", 14, "~"); w.grow()
    w.door("낙수나루", 18, 28.6)
    a.stand("hut", 28.4, 17.4, 3.8, solid=1.8); a.stand("boat3", 6.4, 6, 1.6); a.stand("lamp", 25, 14.6, 2.4, solid=0.3); a.look("등불 25 2.1 14.2 9 7")
    w.spot("갈대 속", 9.4, 15).spot("오두막 앞", 28, 15.6).spot("섬 끝", 20, 8.4).spot("부서진 배", 12, 20.6)

    # ─────────────── 낙양 — 네 끝 ───────────────
    w = new("낙양 북문 밖", 48, 32, "도성"); a = w.a
    w.grow()
    a.row("citywall", -6, 18.6, 3, 5.6, 1.6); a.row("citywall", 29.4, 56, 3, 5.6, 1.6)
    w.door("낙양", 24, 1.6).door("북망산", 25, 30.6)
    a.stand("teahut", 36, 18, 3.4, solid=1.4); a.stand("signpost", 27.6, 20, 2.1, solid=0.3); a.stand("mound_small", 9, 24, 1.8, solid=1.2); a.stand("deadtree", 6, 22, 4.6, solid=0.6, foot=1)
    w.spot("주막 앞", 35, 16).spot("성벽 그늘", 9, 10.4).spot("버려진 무덤", 9.4, 22.4).spot("이정표 옆", 25.4, 19).spot("북쪽 수풀", 40, 26)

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

    # ─────────────── 북망산 · 소림사 · 화산 ───────────────
    w = new("북망산 뒷비탈", 44, 32, "묘지"); a = w.a
    w.grow(); w.door("북망산", 20, 1.4)
    for x, z, h in ((8, 22, 2.8), (14, 26, 2.2), (30, 24, 2.6), (37, 20, 2), (35, 9, 2.4), (6, 10, 2)):
        a.stand("mound_big" if h > 2.3 else "mound_small", x, z, h, solid=h * 0.7)
    a.stand("tombgate", 22, 26, 5, solid=2); a.stand("turtle", 27, 13.4, 2, solid=0.7); a.stand("steles", 12, 14, 1.7, solid=0.4); a.stand("lamp", 25, 22, 2.4, solid=0.3); a.look("등불 25 2.1 21.6 9 7 7FC8FF")
    w.spot("무너진 석실", 22, 24).spot("파인 봉분", 9.4, 19.6).spot("까마귀 나무", 38, 26).spot("돌거북 옆", 28.6, 12.6).spot("도깨비불", 6, 6)
    w.stone("매화 돌등", 28, 19.4).stone("난초 돌등", 16.6, 18.4).stone("국화 돌등", 34.4, 15).stone("대나무 돌등", 15.6, 24).stone("기운 묘비", 15, 11, "stele", 1.9).secret("이름 없는 석실", 22, 25.4)

    w = new("소림사 탑림", 44, 32, "절산"); a = w.a
    w.grow(); w.door("소림사", 42.6, 16)
    for x, z in ((8, 21), (13, 24), (19, 25), (26, 24), (33, 22), (11, 9), (31, 9)):
        a.stand("stupa", x, z, 2.6 + (x % 3) * 0.3, solid=0.7)
    a.stand("stonebuddha", 6, 15.4, 3, solid=1)
    w.spot("가장 오래된 탑", 13, 22.4).spot("돌부처 앞", 7.6, 14).spot("탑 그늘", 26, 22.4).spot("솔밭", 36, 6).spot("탑림 끝", 6, 27)

    w = new("소림사 뒷산", 44, 32, "절산"); a = w.a
    w.grow(); a.rect(14, 12, 30, 20, "h"); w.door("소림사", 24, 1.4)
    a.stand("dummy", 16.4, 18.6, 1.9, solid=0.4); a.stand("dummy", 19.4, 19, 1.9, solid=0.4); a.stand("dummy", 22.4, 18.6, 1.9, solid=0.4); a.stand("cave", 35, 22, 4.6, solid=1.5); a.stand("firewood", 11, 15, 1.2, solid=0.5); a.stand("well", 28, 18.6, 1.3, solid=0.7)
    w.spot("목인 앞", 19.4, 17).spot("면벽 동굴", 35, 20.4).spot("물 긷는 길", 9, 7).spot("장작더미", 11, 13.6).spot("뒷산 마루", 21, 27)
    w.stone("첫째 돌등", 31, 16.6).stone("둘째 돌등", 33.4, 16.6).stone("셋째 돌등", 35.8, 16.6).stone("넷째 돌등", 38.2, 16.6).stone("다섯째 돌등", 40.6, 16.6).stone("닳은 게송비", 30.6, 20.8, "stele", 1.9).secret("면벽 석실", 34, 21.3)

    w = new("화산 잔도", 44, 28, "벼랑"); a = w.a
    a.rect(0, 0, 44, 28, "@"); a.blob(34, 16, 9, 7, ".", "@"); a.blob(8, 15, 8, 7, ".", "@"); a.path([(8, 14), (34, 15)], 4, "."); a.blob(21, 21, 5, 4, ".", "@"); a.path([(21, 21), (21, 14)], 3, "."); a.path([(24, 8), (23, 14)], 3, "."); a.blob(24, 6, 4, 3, ".", "@"); a.scatter("V", 14, "@"); w.grow()
    w.hub = (22, 14.5); w.door("화산", 42.6, 16, (36, 15)).door("난주", 1.4, 14)
    w.walk([(12, 14.5), (32, 14.5)], 2.2, "=")
    a.row("chainrail", 12, 19.4, 12.8, 1.1, 0.2); a.row("chainrail", 26, 32, 12.8, 1.1, 0.2); a.stand("cairn", 9.6, 18.6, 1.5, solid=0.6); a.stand("stele", 36.6, 20, 2.2, solid=0.5); a.stand("plum_white", 21, 23, 4.8, solid=0.6, foot=1)
    w.spot("잔도 한가운데", 24, 7).spot("벼랑 매화", 21, 20.6).spot("돌무더기", 8, 17.4).spot("바람 틈", 36, 11.4)

    w = new("화산 매화골", 44, 30, "벼랑"); a = w.a
    a.scatter("M", 46, "."); w.grow(); w.door("화산", 22, 28.6)
    a.path([(0, 8), (16, 6), (30, 9), (44, 6)], 2.2, "~", ".pCbgr*M"); w.walk([(22, 15), (22, 4)], 2.2)
    a.stand("swordmound", 9, 17, 2.4, solid=1); a.stand("goban", 33, 16.4, 0.9, solid=0.5); a.stand("strawhut", 34, 21, 3.9, solid=2)
    w.spot("검 무덤", 9.6, 15.4).spot("초막 앞", 33.6, 18.8).spot("매화 그늘", 13, 23).spot("개울 건너", 22, 3.4).spot("골짜기 끝", 38, 11.6)

    # ─────────────── 난주 — 비단길의 물목 ───────────────
    w = new("난주", 54, 34, "자갈길"); a = w.a
    a.path([(0, 5), (18, 4), (36, 6), (54, 4)], 5, "~"); a.path([(0, 8.4), (18, 7.4), (36, 9.4), (54, 7.4)], 2, ":", "a"); w.grow(); a.rect(14, 14, 42, 21, ",")
    w.door("화산", 52.6, 17).door("천마신교", 1.4, 18)
    a.stand("inn", 17, 22, 7, solid=3.2); a.stand("smithy", 28.6, 22.4, 4.8, solid=2.2); a.stand("house", 38.6, 22.6, 4.8, solid=2.2); a.stand("smalltile", 46.4, 21, 4.4, solid=2.2); a.stand("greenshop", 23, 13, 2.9, solid=1.1); a.stand("redshop", 33.4, 12.6, 2.8, solid=1.1)
    a.stand("board", 24.2, 21.6, 2.3, solid=0.4); a.stand("echostele", 21.8, 22, 1.9, solid=0.5); a.stand("cargo", 41.6, 14.6, 1.6, solid=0.8); a.stand("cargo", 9, 23, 1.8, solid=0.9); a.stand("well", 34, 20.6, 1.3, solid=0.8); a.stand("signpost", 47.6, 15.4, 2.1, solid=0.3)
    w.spot("객잔 문", 16, 20.4).spot("대장간", 28.6, 20.6).spot("우물", 35.4, 19.6).spot("말 매는 곳", 41, 13).spot("강가", 24, 9.6).spot("상단 천막", 10, 21).spot("서쪽 언덕", 8, 28.6).spot("동쪽 숲", 49, 27).spot("게시판", 24.2, 20.4)

    # ─────────────── 천마신교 — 십만대산 ───────────────
    w = new("천마신교", 58, 42, "신교"); a = w.a
    w.grow(); a.rect(14, 14, 45, 33, "k")
    w.hub = (29, 20); w.door("천마신교 아랫마을", 29, 1.4).door("천마신교 연무장", 1.4, 21).door("천마신교 성화대", 56.6, 21)
    a.stand("culthall", 29, 32, 10, solid=3.6); a.stand("culthouse", 17.4, 29.6, 5, solid=2.2); a.stand("culthouse", 41, 29.6, 5, "뒤집기", solid=2.2)
    a.stand("cultgate", 29, 11, 6.4, solid=0.8, foot=0.1); k = 6.4 * M.aspect("cultgate") / 2
    a.row("cultwall", 12, 29 - k + 0.3, 11.6, 3, 0.6); a.row("cultwall", 29 + k - 0.3, 47, 11.6, 3, 0.6)
    for x in (23, 35):
        a.stand("brazier", x, 27, 1.9, solid=0.5); a.stand("brazier", x, 17, 1.9, solid=0.5); a.look("등불 %g 1.8 26.6 9 8 FFA050" % x); a.look("등불 %g 1.8 16.6 8 7 FFA050" % x)
    a.stand("serpent", 20.6, 21.6, 2.8, solid=0.7); a.stand("serpent", 37.4, 21.6, 2.8, "뒤집기", solid=0.7); a.stand("cultbanner", 24.6, 31, 4, solid=0.3); a.stand("cultbanner", 33.4, 31, 4, solid=0.3); a.stand("board", 25.6, 18.6, 2.3, solid=0.4); a.stand("echostele", 28, 17.6, 1.9, solid=0.5)
    w.spot("대전 앞", 29, 29).spot("산문 안", 29, 14).spot("게시판", 25.6, 17.4).spot("왼쪽 전각", 17.6, 27.4).spot("오른쪽 전각", 41, 27.4).spot("이무기 석상", 37.4, 20).spot("담장 밖 눈밭", 8, 8).spot("뒷담", 48, 36).spot("화로 곁", 23.4, 25.4)

    w = new("천마신교 연무장", 44, 32, "신교"); a = w.a
    w.grow(); a.rect(12, 10, 34, 23, "k"); w.door("천마신교", 42.6, 17)
    a.stand("dummy", 15, 21.6, 1.9, solid=0.4); a.stand("dummy", 18, 22, 1.9, solid=0.4); a.stand("dummy", 21, 21.6, 1.9, solid=0.4); a.stand("culthouse", 29.6, 24, 4.8, solid=2.2); a.stand("brazier", 24.6, 22.6, 1.9, solid=0.5); a.look("등불 24.6 1.8 22.2 9 8 FFA050")
    a.stand("cultbanner", 12.6, 23.4, 4, solid=0.3)
    w.spot("허수아비 줄", 18, 20).spot("비무 자리", 25, 15).spot("숙소 앞", 29.6, 21.8).spot("눈 덮인 비탈", 7, 26).spot("얼음 폭포", 7, 7)

    w = new("천마신교 성화대", 44, 32, "신교"); a = w.a
    a.rect(0, 25, 44, 32, "@"); a.blob(22, 24, 14, 5, "s", "@"); w.grow(); a.blob(22, 18, 9, 6, "k"); w.door("천마신교", 1.4, 16)
    a.stand("culttower", 22, 22, 7.6, solid=2); a.stand("brazier", 17, 18.6, 2.2, solid=0.5); a.stand("brazier", 27, 18.6, 2.2, solid=0.5); a.look("등불 17 2 18.2 10 9 FFA050"); a.look("등불 27 2 18.2 10 9 FFA050"); a.stand("serpent", 34, 17, 2.8, solid=0.7)
    w.spot("성화 앞", 22, 19.6).spot("절벽 끝", 34, 24).spot("기름 창고", 34, 8).spot("석상 뒤", 35.6, 19)

    w = new("천마신교 아랫마을", 50, 32, "신교"); a = w.a
    w.grow(); w.door("천마신교", 25, 30.6).door("난주", 48.6, 15)
    a.stand("culthouse", 12, 20, 4.6, solid=2.2); a.stand("culthouse", 34, 20.6, 4.6, solid=2.2); a.stand("thatch", 41.6, 21, 4.2, solid=2); a.stand("strawhut", 7, 13, 3.6, solid=1.8); a.stand("well", 20.6, 18.6, 1.3, solid=0.8); a.stand("brazier", 29.4, 18.4, 1.9, solid=0.5); a.look("등불 29.4 1.8 18 9 8 FFA050"); a.stand("jars", 16, 19.4, 1.2, solid=0.5); a.stand("snow_wall", 38, 8, 1.6, solid=0.5); a.stand("cargo", 37.6, 19.4, 1.4, solid=0.6)
    w.spot("우물가", 19.6, 17.4).spot("화로 곁", 30.4, 17).spot("눈길", 39, 10.6).spot("초가 앞", 8, 11.4).spot("마을 뒤", 7, 25).spot("짐 부리는 곳", 38, 17.6)

    # ─────────────── 길 ───────────────
    def road(name, theme, west, east, wide=72, deep=26, dip=(0.0, 0.0)):
        w = new(name, wide, deep, theme)
        w.hub = (wide / 2.0, deep / 2.0)
        w.ends = (west, east, dip)
        return w

    def pave(w):
        west, east, dip = w.ends
        wide, deep, mid = w.a.wide, w.a.deep, w.a.deep / 2.0
        w.walk([(0, mid + dip[0]), (wide * 0.2, mid + dip[0]), (wide * 0.38, mid + dip[1]), (wide * 0.5, mid), (wide * 0.66, mid - dip[1]), (wide * 0.82, mid - dip[0]), (wide, mid - dip[0])], 2.8)
        w.doors += [(west, 1.4, mid + dip[0]), (east, wide - 1.4, mid - dip[0])]
        w.a.stand("signpost", 5, mid + dip[0] + 2.4, 2.1, solid=0.3); w.a.stand("signpost", wide - 5, mid - dip[0] + 2.4, 2.1, "뒤집기", solid=0.3)
        return w

    w = road("구름 오르는 길", "대숲", "운대암", "청하진", 60, 26, (4, -3)); w.grow(); pave(w); a = w.a
    a.stand("smallshrine", 21, 15.6, 1.9, solid=0.6); a.stand("stupa", 41, 15.4, 1.8, solid=0.5)
    w.spot("감실 앞", 21, 14).spot("대숲 샛길", 12, 6).spot("돌탑 쉼터", 42.4, 14).spot("샘", 49, 20).spot("굽이", 30, 13)

    w = road("검은 고개", "솔산", "청하진", "흑풍산", 64, 26, (-3, 4)); w.grow(); pave(w); a = w.a
    a.stand("barricade", 38, 15.4, 1.8, solid=0.5); a.stand("brokencart", 17, 14.6, 1.9, solid=0.7); a.stand("campfire", 50, 18.4, 1.5, solid=0.5)
    w.spot("고갯목", 36, 13).spot("부서진 수레", 17.6, 13).spot("모닥불 터", 50, 17).spot("솔숲 안", 27, 21).spot("벼랑 밑", 10, 20)

    w = road("강 따라가는 길", "강가", "청하진", "낙수나루", 76, 26, (2, -2)); a = w.a
    a.rect(0, 0, 76, 6, "~"); a.path([(0, 6.4), (38, 6.8), (76, 6)], 2, ":", ".~"); a.scatter("R", 34, "~", (0, 2, 76, 7)); w.grow(); pave(w)
    a.stand("teahut", 38, 17, 3.4, solid=1.4); a.stand("boat3", 22, 3.4, 1.6); a.stand("cairnflag", 60, 13.4, 2, solid=0.5)
    w.spot("길가 주막", 37, 15).spot("강가 모래톱", 22, 7.4).spot("붉은 돌탑", 61, 12).spot("버들 숲", 52, 21).spot("갈림목", 12, 18.4)

    w = road("산 그늘 길", "솔산", "흑풍산", "낙수나루", 64, 26, (3, 3)); a = w.a
    a.path([(30, 26), (32, 16), (35, 8), (34, 0)], 3, "~"); w.grow(); pave(w)
    a.stand("tent", 48, 16.6, 2.6, solid=1); a.stand("totem", 20, 18.4, 2.6, solid=0.4)
    w.spot("다리목", 27, 13).spot("산적 천막", 47, 14.8).spot("장승 앞", 19, 16.8).spot("계곡 물가", 38, 5).spot("숲 그늘", 56, 20)

    w = road("낙양 가는 길", "들길", "낙수나루", "낙양", 84, 28, (2, 3)); a = w.a
    a.rect(24, 19, 34, 24, "#"); a.rect(56, 4, 66, 9, "#"); w.grow(); pave(w)
    a.stand("teahut", 42, 18, 3.4, solid=1.4); a.stand("brokencart", 22, 15, 1.9, solid=0.7); a.stand("veg", 27, 20, 2.2, "눕힘"); a.stand("veg", 31.6, 20, 2.2, "눕힘"); a.stand("veg", 59, 5, 2.2, "눕힘"); a.stand("thatch", 63, 17.4, 4.4, solid=2.2); a.stand("cargo", 46, 16.6, 1.4, solid=0.6)
    w.spot("큰길 주막", 41.4, 16).spot("멈춘 수레", 23, 13).spot("농막", 62, 15.4).spot("보리밭", 60, 10.6).spot("언덕 나무", 74, 21).spot("풀섶", 13, 8)

    w = road("향 사르는 길", "묘지", "북망산", "낙양", 56, 24, (2, -2)); w.grow(); pave(w); a = w.a
    a.stand("mound_small", 19, 16, 1.8, solid=1.1); a.stand("mound_small", 38, 16.4, 1.9, solid=1.1); a.stand("altar", 28.6, 14.6, 1.6, solid=0.6); a.stand("lamp", 26, 14.4, 2.4, solid=0.3); a.look("등불 26 2.1 14 9 7 7FC8FF")
    w.spot("노제 터", 28, 12.6).spot("낮은 봉분", 19.4, 14.6).spot("고목 아래", 42, 7).spot("안개 속", 12, 6)

    w = road("숭산 길", "절산", "낙양", "소림사", 72, 26, (-3, 3)); a = w.a
    a.path([(46, 26), (47, 14), (50, 0)], 3, "~"); w.grow(); pave(w)
    a.stand("stonebuddha", 28, 17, 2.8, solid=0.9); a.stand("teahut", 58, 17.4, 3.2, solid=1.3); a.stand("stele", 15, 13.4, 2, solid=0.4)
    w.spot("길가 부처", 28, 15.2).spot("고개 찻집", 57.4, 15.4).spot("다리 앞", 42, 13).spot("솔숲 빈터", 20, 21).spot("비탈", 64, 7)

    w = road("화산 가는 길", "들길", "화산", "낙양", 84, 28, (4, -2)); a = w.a
    a.path([(58, 28), (56, 16), (60, 0)], 3.4, "~"); w.grow(); pave(w)
    a.stand("plum_white", 18, 21, 4.8, solid=0.6, foot=1); a.stand("tent", 36, 18, 2.6, solid=1); a.stand("barricade", 46, 15.6, 1.8, solid=0.5); a.stand("cairn", 70, 14, 1.5, solid=0.5)
    w.spot("매화 한 그루", 19, 19).spot("상단 야영지", 36, 16).spot("길 막은 목책", 45, 13.4).spot("냇가", 62, 7).spot("돌무지", 71, 12.4).spot("오래된 성터", 27, 6)
    a.stand("ruinwall", 28, 8, 1.8, solid=0.5)

    w = road("위수 길", "자갈길", "난주", "화산", 90, 28, (3, 3)); a = w.a
    a.path([(0, 3), (30, 5), (60, 3), (90, 5)], 4, "~"); a.path([(0, 5.6), (30, 7.6), (60, 5.6), (90, 7.6)], 1.6, ":", "a"); w.grow(); pave(w)
    a.stand("teahut", 44, 19, 3.4, solid=1.4); a.stand("cargo", 25, 20, 1.8, solid=0.9); a.stand("brokencart", 62, 14, 1.9, solid=0.7); a.stand("ruinwall", 74, 19.6, 2, solid=0.5); a.stand("ruinwall", 78, 19.6, 2, solid=0.5); a.stand("campfire", 28, 18.6, 1.4, solid=0.4)
    w.spot("상단 야영", 27, 17).spot("위수 주막", 43.4, 17).spot("엎어진 수레", 62.6, 12.6).spot("무너진 봉화대", 76, 18).spot("강기슭", 14, 8.6).spot("바위 그늘", 52, 22)

    w = road("서역 눈길", "설산", "천마신교", "난주", 90, 28, (-3, 4)); a = w.a
    w.grow(); pave(w)
    a.stand("snow_peak", 20, 24, 8, solid=1); a.stand("snow_peak", 58, 24.6, 9, solid=1); a.stand("cairnflag", 32, 17.4, 2.2, solid=0.5); a.stand("cave", 46, 20, 4.4, solid=1.4); a.stand("tent", 68, 15.4, 2.6, solid=1); a.stand("campfire", 71.4, 14.4, 1.4, solid=0.4)
    w.spot("오색 돌탑", 33, 15.6).spot("얼음굴", 46, 18.4).spot("순례자 천막", 69, 13).spot("늑대 길목", 56, 9).spot("눈구덩이", 14, 6).spot("고개 끝", 81, 17)
    w.stone("푸른 천 돌등", 37.6, 20).stone("붉은 천 돌등", 52, 20).stone("누런 천 돌등", 42, 10).stone("흰 천 돌등", 50, 10.4).stone("검은 천 돌등", 55.4, 16.8).stone("눈 덮인 비석", 41.4, 21, "stele", 1.9).secret("얼음 석실", 46, 19.3)

    return [w.done() for w in made]
