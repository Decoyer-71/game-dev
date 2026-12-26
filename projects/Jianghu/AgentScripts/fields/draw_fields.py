"""걸어 다니는 마을 지도를 짓는다 → Assets/Resources/Story/field/<장소>.txt (문법은 Core/Journey/Field.cs)

  python draw_fields.py            모두 다시 쓴다. 고을의 구역과 고을 사이의 길은 draw_wilds.py 에 있다
  python draw_fields.py 청하진 난주     적은 땅만 다시 쓴다. 한 고을을 고칠 때는 이렇게 한다
  python draw_fields.py 청하진 미리보기.png   위에서 본 그림도 한 장 낸다

낙양 · 낙수나루 · 난주는 towns/ 에 한 파일씩 있다.

왼쪽 아래(남서)가 (0, 0), x 는 동쪽, z 는 북쪽, 단위는 m. 지도를 고칠 때는 txt 가 아니라 여기를 고친다.
카메라는 남쪽에서 북쪽을 내려다본다. 키 큰 건물은 뒤(북쪽)를 가리므로 길의 남쪽에 세우지 않는다.
"""
import io
import math
import os
import random
import sys

from PIL import Image, ImageDraw

from towns import ferry, luoyang

HERE = os.path.dirname(os.path.abspath(sys.argv[0]))
ROOT = os.path.join(HERE, "..", "..", "Assets", "Resources")

# 글자 → (땅, 세울 그림, 높이, 막는가)
LEGEND = {
    "A": ("대로",), "W": ("선창돌",), "Y": ("모래돌길",), "x": ("돌길",), ".": ("풀",), ",": ("흙",), "~": ("물", None, 0, True), "f": ("숲",), "#": ("밭",), ":": ("모래",), ";": ("마른풀",), "%": ("이끼",),
    "o": ("포석",), "h": ("절돌",), "w": ("흰돌",), "=": ("널",), "@": ("구름", None, 0, True),
    "T": ("풀", "tree_oak|tree_oak|tree_cherry", 4.8, True), "C": ("풀", "tree_cherry", 4.4, True), "P": ("숲", "pine_big|pine_small|pine_big", 5.6, True),
    "p": ("풀", "pine", 5.2, True), "B": ("풀", "bamboo", 4.6, True), "K": ("마른풀", "deadtree|deadtree|crowtree", 4.4, True),
    "b": ("풀", "bush|flowerbush", 1.1, True), "g": ("풀", "grass_tall", 0.7), "*": ("풀", "flowers", 0.55), "r": ("풀", "rock|stones", 0.9, True),
    "R": ("물", "reeds_big|reeds_small", 1.8, True), "L": ("물", "lotus", 0.7, True), "G": ("숲", "grass_tall|bush", 0.8), "Q": ("숲", "boulder|rock", 1.3, True),
    "d": ("마른풀", "thornbush|grass_tall", 0.8), "D": ("마른풀", "thornbush", 1.0, True), "M": ("흰돌", "plum_white|plum_pink|plum_white", 4.6, True),
    "m": ("이끼", "bamboo", 4.6, True), "n": ("이끼", "stones", 0.6), "V": ("구름", "rockpeak", 8.0, True), "j": ("이끼", "pine", 5.4, True),
    # 눈 덮인 서쪽 땅
    "s": ("눈",), "k": ("검은돌",), "a": ("자갈",), "S": ("눈", "snow_spruce|snow_pine|snow_spruce", 5.4, True), "u": ("눈", "snow_rock", 1.2, True), "N": ("눈", "snow_peak", 8.0, True),
    "l": ("자갈", "rock|stones", 0.9, True), "t": ("자갈", "deadtree", 4.4, True), "q": ("숲", "tree_oak|pine", 5.0, True), "c": ("마른풀", "rock|stones", 0.9, True),
}

# 그림의 너비 ÷ 높이. 그림이 있으면 그것을 잰다
GUESS = {"citygate": 1.5, "citywall": 1.4, "hqgate": 1.3, "cliff": 1.4, "cliffwall": 1.3, "palisade": 1.4, "templewall": 1.6, "chainrail": 1.8, "dorm": 1.9,
         "culthall": 1.45, "culthouse": 1.55, "cultgate": 1.03, "cultwall": 1.44, "culttower": 0.55}


def aspect(name):
    path = os.path.join(ROOT, "Stage", "Fields", name + ".png")
    if os.path.exists(path):
        im = Image.open(path)
        return im.width / float(im.height)
    return GUESS.get(name, 1.05)


class Land:
    def __init__(self, name, wide, deep, ground):
        self.name, self.wide, self.deep, self.ground = name, wide, deep, ground
        self.cell = [[ground] * wide for _ in range(deep)]
        self.lines, self.looks, self.spots, self.boxes, self.names = [], [], [], [], []
        self.dice = random.Random(name)

    def put(self, x, z, ch, only=None):
        x, z = int(math.floor(x)), int(math.floor(z))
        if 0 <= x < self.wide and 0 <= z < self.deep and (only is None or self.cell[z][x] in only):
            self.cell[z][x] = ch

    def rect(self, x0, z0, x1, z1, ch, only=None):
        for z in range(int(z0), int(z1)):
            for x in range(int(x0), int(x1)):
                self.put(x, z, ch, only)

    def blob(self, cx, cz, rx, rz, ch, only=None):
        for z in range(self.deep):
            for x in range(self.wide):
                far = math.hypot((x + 0.5 - cx) / rx, (z + 0.5 - cz) / rz) + self.dice.uniform(-0.08, 0.08)
                if far < 1:
                    self.put(x, z, ch, only)

    def path(self, points, width, ch, only=None):
        for (ax, az), (bx, bz) in zip(points, points[1:]):
            n = int(max(abs(bx - ax), abs(bz - az)) * 4) + 1
            for i in range(n + 1):
                cx, cz = ax + (bx - ax) * i / n, az + (bz - az) * i / n
                for z in range(int(cz - width), int(cz + width) + 1):
                    for x in range(int(cx - width), int(cx + width) + 1):
                        if max(abs(x + 0.5 - cx), abs(z + 0.5 - cz)) <= width / 2.0:
                            self.put(x, z, ch, only)

    def scatter(self, chars, count, only, area=None):
        """빈 땅에 흩뿌린다. area 는 (x0, z0, x1, z1)."""
        x0, z0, x1, z1 = area or (0, 0, self.wide, self.deep)
        for _ in range(count):
            self.put(self.dice.uniform(x0, x1), self.dice.uniform(z0, z1), self.dice.choice(chars), only)

    def rim(self, ch, sides, depth, only, chance=0.75):
        """가장자리를 숲으로 두른다. 길이 지나간 칸은 그대로다."""
        for z in range(self.deep):
            for x in range(self.wide):
                gap = min([x if "서" in sides else 99, self.wide - 1 - x if "동" in sides else 99, self.deep - 1 - z if "북" in sides else 99, z if "남" in sides else 99])
                if gap < depth + self.dice.uniform(-1, 1) and self.dice.random() < chance:
                    self.put(x, z, ch, only)

    def stand(self, name, x, z, height, *words, **more):
        """세운다. 건물은 발판으로 막는다(solid=깊이, 0 이면 지나간다)."""
        solid = more.get("solid", None)
        wide = height * aspect(name)
        line = "세움 %s %g %g %g" % (name, x, z, height)
        if solid:
            foot = more.get("foot", wide * 0.88)
            line += " 발판 %.2f %g" % (foot, solid)
            gap = more.get("gap", 0)        # 문 가운데의 지나다니는 틈
            if gap:
                line += " 틈 %g" % gap
                self.boxes.append((x - foot / 2, z, x - gap / 2, z + solid)); self.boxes.append((x + gap / 2, z, x + foot / 2, z + solid))
            else:
                self.boxes.append((x - foot / 2, z, x + foot / 2, z + solid))
        self.lines.append(" ".join([line] + list(words)))
        self.boxes.append((x - wide / 2, z, x + wide / 2, z + 0.2))
        for cz in range(int(z) - 1, int(z + (solid or 0)) + 1):        # 건물 자리의 나무는 벤다
            for cx in range(int(x - wide / 2), int(x + wide / 2) + 1):
                if more.get("clear", True) and 0 <= cx < self.wide and 0 <= cz < self.deep and len(LEGEND[self.cell[cz][cx]]) > 1 and LEGEND[self.cell[cz][cx]][1]:
                    self.cell[cz][cx] = {"풀": ".", "숲": "f", "마른풀": ";", "이끼": "%", "흰돌": "w", "물": "~", "구름": "@", "눈": "s", "자갈": "a"}.get(LEGEND[self.cell[cz][cx]][0], self.ground)

    def row(self, name, x0, x1, z, height, solid=0.8, skip=()):
        """이어지는 도막을 늘어놓는다. skip 은 비워 둘 (시작, 끝)."""
        wide = height * aspect(name)
        x = x0 + wide / 2
        while x + wide / 2 < x1 + wide * 0.45:
            if not any(a < x + wide / 2 - 0.2 and x - wide / 2 + 0.2 < b for a, b in skip):
                self.stand(name, x, z, height, solid=solid, foot=wide)
            x += wide * 0.98

    def put_down(self, name, height, *spots):
        """작은 살림을 늘어놓는다. spots 는 (x, z) 나 (x, z, 발판 너비, 발판 깊이). 발판이 없으면 지나다닌다."""
        for x, z, *foot in spots:
            self.lines.append("세움 %s %g %g %g" % (name, x, z, height) + (" 발판 %g %g" % tuple(foot) if foot else ""))

    def fringe(self, stone, names, chance):
        """돌길 가장자리와 돌 틈에 풀포기를 심는다. names 는 (그림, 낮은 키, 높은 키)."""
        for z in range(1, self.deep - 1):
            for x in range(1, self.wide - 1):
                if self.cell[z][x] != stone:
                    continue
                edge = any(self.cell[z + dz][x + dx] != stone for dx, dz in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                if self.dice.random() < (chance if edge else chance * 0.12):
                    name, low, high = self.dice.choice(names)
                    self.lines.append("세움 %s %.2f %.2f %.2f" % (name, x + self.dice.uniform(0.1, 0.9), z + self.dice.uniform(0.1, 0.9), self.dice.uniform(low, high)))

    def folk(self, look, x, z, *words):
        """말을 걸 수 없는 행인. 왼쪽 · 거닐기 r · 길 x z x z …"""
        self.lines.append(" ".join(["행인 %s %g %g" % (look, x, z)] + list(words)))

    def table(self, x, z, *who):
        """길가의 상 하나와 둘러앉은 사람들. who 는 (Patrons/seated 의 줄, 왼쪽인가)"""
        self.lines.append("세움 dining_table %g %g 0.95 발판 1.5 0.7" % (x, z))
        for row, left in who:
            self.lines.append("앉은이 %d %g %g%s" % (row, x + (-0.95 if left else 0.95), z + 0.05, "" if left else " 왼쪽"))

    def gate(self, to, x, z):
        self.lines.append("길목 %s %g %g" % (to, x, z))
        self.spots.append((to, x, z))

    def name_spot(self, word, x, z):
        """이야기 파일이 부를 자리에 이름을 붙인다."""
        self.lines.append("자리 %s %g %g" % (word, x, z))
        self.names.append((word, x, z))

    def look(self, line):
        self.looks.append(line)

    def clear(self, x, z, r, ch=None):
        """사람이 설 자리를 비운다."""
        for cz in range(int(z - r), int(z + r) + 1):
            for cx in range(int(x - r), int(x + r) + 1):
                if 0 <= cx < self.wide and 0 <= cz < self.deep:
                    tile = LEGEND[self.cell[cz][cx]]
                    if len(tile) > 3 and tile[3] and tile[0] not in ("물", "구름"):
                        self.cell[cz][cx] = ch or self.ground

    def save(self):
        used = sorted(set(c for r in self.cell for c in r))
        out = ["// draw_fields.py 가 지은 지도다. 고칠 때는 AgentScripts/fields/draw_fields.py 를 고치고 다시 돌린다.", ""]
        for c in used:
            t = LEGEND[c]
            line = "글자 %s %s" % (c, t[0])
            if len(t) > 1 and t[1]:
                line += " %s %g" % (t[1], t[2])
            if len(t) > 3 and t[3]:
                line += " 막힘"
            out.append(line)
        out += [""] + self.looks + [""] + self.lines + ["", "지도"]
        out += ["".join(r) for r in reversed(self.cell)]
        folder = os.path.join(ROOT, "Story", "field")
        os.makedirs(folder, exist_ok=True)
        io.open(os.path.join(folder, self.name + ".txt"), "w", encoding="utf-8", newline="\n").write("\n".join(out) + "\n")


COLORS = {"풀": (118, 160, 84), "흙": (196, 160, 104), "물": (84, 140, 176), "숲": (74, 96, 60), "밭": (140, 104, 70), "모래": (214, 200, 160), "마른풀": (136, 134, 106),
          "이끼": (128, 140, 116), "포석": (176, 170, 160), "절돌": (184, 168, 148), "흰돌": (208, 208, 210), "널": (150, 112, 74), "구름": (226, 232, 240), "눈": (238, 242, 250), "돌길": (186, 154, 122), "대로": (182, 184, 184), "선창돌": (132, 136, 138), "모래돌길": (212, 182, 138), "검은돌": (70, 72, 82), "자갈": (150, 142, 134)}


def preview(lands, target):
    k, sheets = 12, []
    for land in lands:
        im = Image.new("RGB", (land.wide * k, land.deep * k))
        d = ImageDraw.Draw(im)
        for z in range(land.deep):
            for x in range(land.wide):
                t = LEGEND[land.cell[z][x]]
                y = (land.deep - 1 - z) * k
                d.rectangle([x * k, y, x * k + k, y + k], fill=COLORS[t[0]])
                if len(t) > 1 and t[1]:
                    d.ellipse([x * k + 2, y + 2, x * k + k - 2, y + k - 2], fill=(30, 70, 30) if len(t) > 3 else (90, 180, 60))
        for a, b, c, e in land.boxes:
            d.rectangle([a * k, (land.deep - e) * k, c * k, (land.deep - b) * k], outline=(160, 20, 20), width=2)
        for _, x, z in land.spots:
            d.ellipse([x * k - 7, (land.deep - z) * k - 7, x * k + 7, (land.deep - z) * k + 7], fill=(250, 220, 0))
        for word, x, z in land.names:
            d.ellipse([x * k - 6, (land.deep - z) * k - 6, x * k + 6, (land.deep - z) * k + 6], fill=(230, 60, 200))
        sheets.append(im)
    wide, deep = max(s.width for s in sheets), max(s.height for s in sheets)
    across = 3 if len(sheets) < 10 else 6
    out = Image.new("RGB", (wide * across, deep * ((len(sheets) + across - 1) // across)), (20, 20, 20))
    for i, s in enumerate(sheets):
        out.paste(s, (i % across * wide, i // across * deep))
    out.save(target)


# ─────────────── 1장 ───────────────

def village():
    a = Land("청하진", 52, 36, ".")
    a.look("공기 낮 꽃잎"); a.look("해 1.7 42 -32 FFE8BE"); a.look("안개 26 70 D8DCC8"); a.look("노출 0.42"); a.look("소리 town"); a.look("둘레 tree_oak|tree_cherry|pine 5")
    a.look("시야 39"); a.look("잎그늘 0.72")
    # 강과 나루터
    a.path([(0, 2), (18, 2.5), (34, 1.5), (52, 3)], 6, "~")
    a.path([(0, 5.8), (18, 6.3), (34, 5.3), (52, 6.8)], 2, ":", ".")
    a.rect(33, 2, 36, 7, "=")
    a.scatter("R", 26, "~", (0, 0, 32, 5)); a.scatter("R", 14, "~", (38, 0, 52, 6)); a.scatter("L", 12, "~", (6, 0, 50, 4))
    # 길 — 돌을 깐 장터를 가운데 두고 서 · 북 · 동으로 난다. 고을 끝으로 갈수록 흙길이 된다
    a.path([(0, 24), (8, 21), (15, 17.5), (26, 16), (38, 15), (52, 14.5)], 3.4, ",")
    a.path([(27, 17), (34, 23), (36, 30), (36, 36)], 2.8, ",")
    a.path([(9, 21), (7, 26), (7, 29)], 2, ",")
    a.path([(10, 19.8), (15, 17.5), (26, 16.2), (38, 15.6), (47, 15.2)], 4.6, "x")
    a.blob(24, 14.6, 9.5, 5.4, "x"); a.blob(27, 9.4, 5.2, 3, "x"); a.blob(11.6, 12.4, 4.2, 2.6, "x")
    a.path([(27, 17), (34, 23), (35, 26)], 3, "x")
    a.path([(34.5, 7), (34, 11), (31, 15)], 3, "x")
    a.rect(12, 18, 36, 20, "x")
    a.rect(37, 17, 49, 19, "x")
    # 밭
    a.rect(39, 9, 47, 12, "#")
    # 숲
    a.rim("T", "서북", 3, "."); a.rim("T", "동", 2, ".", 0.6)
    a.scatter("TbC", 24, ".", (10, 29, 33, 35)); a.scatter("Tp", 14, ".", (39, 27, 51, 35)); a.scatter("bgg**", 90, "."); a.scatter("r", 7, ".")
    a.blob(47, 31, 2.6, 2, ".", "TpCbr")
    a.path([(37, 27), (42, 29), (47, 31)], 2, ".", "TpCbr")
    # 거리의 북쪽 — 집과 가게가 어깨를 맞댄다
    a.stand("inn", 16.5, 20, 7.4, solid=3.4)
    a.stand("greenshop", 23.6, 20, 2.9, solid=1.2)
    a.stand("smithy", 30.5, 20.5, 4.8, solid=2.2)
    a.stand("tilehouse", 40.2, 19.3, 4.8, solid=2.4)
    a.stand("tavern", 46, 19.6, 5, solid=2.4)
    # 둘째 줄 — 골목 안의 살림집
    a.stand("strawhut", 5.2, 17.4, 3.9, solid=2)
    a.stand("smalltile", 22.6, 25, 4.4, solid=2.2)
    a.stand("thatch", 29, 26, 4.4, solid=2.2)
    a.stand("hut", 41.6, 24.6, 4.2, solid=2)
    a.stand("thatch", 48, 25, 4.4, solid=2.2)
    a.stand("shrine", 7, 30, 5.6, solid=2.6)
    a.stand("grave_blank", 11.6, 27, 1.9, solid=1.1)
    # 거리의 남쪽 — 낮은 좌판
    a.stand("redshop", 20.8, 11.2, 2.8, solid=1.1)
    a.stand("teahut", 11.4, 12.4, 3.4, solid=1.4)
    a.stand("street_stall", 27.4, 9.7, 2, solid=0.8, foot=2.6)
    a.stand("well", 30.2, 12.6, 1.3, solid=0.8)
    a.table(25, 8.2, (0, True), (3, False)); a.table(28.6, 7.9, (5, True), (6, False))
    a.stand("veg", 41, 9.2, 2.2, "눕힘"); a.stand("veg", 45, 9.2, 2.2, "눕힘")
    a.row("fence", 38.5, 47.5, 12.2, 1.1, 0.3, skip=((42, 44.4),))
    a.stand("laundry", 49.6, 17.6, 1.9, solid=0.3)
    a.stand("boat3", 30, 3.2, 1.6); a.stand("boat3", 38.6, 2.6, 1.6)
    a.stand("board", 21.5, 18.9, 2.3, solid=0.4); a.stand("echostele", 24.9, 18.1, 1.9, solid=0.5)
    a.stand("dummy", 35.6, 19.6, 1.9, solid=0.5)
    a.stand("smallshrine", 38.8, 29.5, 1.9, solid=0.7)
    a.stand("tree_willow", 5.2, 7.6, 4.6, solid=0.5, foot=0.8); a.stand("tree_cherry", 38, 9.4, 4.4, solid=0.5, foot=0.8)
    # 강둑의 돌난간과 길의 등
    a.row("railing", 10.5, 24, 6.9, 1.1, 0.3); a.row("railing", 36.8, 44, 7.3, 1.1, 0.3)
    a.put_down("lamp", 2.4, (10.4, 16.2, 0.5, 0.4), (18.6, 12.4, 0.5, 0.4), (23.6, 10.4, 0.5, 0.4), (32.2, 12.8, 0.5, 0.4), (36.8, 17.4, 0.5, 0.4), (43.2, 18.4, 0.5, 0.4), (36.9, 8, 0.5, 0.4))
    # 문 앞의 살림
    a.put_down("jars", 1.2, (11.4, 19.6, 1.4, 0.6), (48.8, 19.5, 1.2, 0.5)); a.put_down("red_lamp_post", 2.2, (13.3, 19.4, 0.4, 0.3), (19.9, 19.4, 0.4, 0.3))
    a.put_down("baskets", 0.9, (26, 19.7, 1, 0.5), (18.9, 10.9, 1, 0.5)); a.put_down("rice_sacks", 0.9, (26.4, 20.6, 1, 0.5)); a.put_down("cloth_sacks", 0.8, (22.9, 11, 1, 0.5))
    a.put_down("firewood", 1.1, (34.6, 20.7, 1.2, 0.5), (24.6, 24.7, 1.2, 0.5)); a.put_down("charcoal_sack", 0.8, (26.9, 21.8, 0.8, 0.5)); a.put_down("water_buckets", 0.6, (31.7, 12.2), (34.5, 19.7))
    a.put_down("handcart", 1, (38.2, 17.7, 1.6, 0.6)); a.put_down("cabbage_cart", 1.3, (38.4, 13, 1.6, 0.6)); a.put_down("crate_seat", 0.55, (13.6, 11.9), (9.2, 12)); a.put_down("tea_stove", 1, (13.4, 12.8, 0.7, 0.4))
    a.put_down("cargo", 1.6, (31.6, 7, 1.8, 0.7)); a.put_down("fish_basket", 0.6, (32.7, 7.7), (37.6, 6.8)); a.put_down("net_rack", 1.6, (29.6, 6.4, 1.6, 0.4)); a.put_down("bales", 0.9, (39.6, 8, 1.2, 0.6))
    a.put_down("plum_pot", 0.9, (38, 19.2), (42.1, 19.2), (28.9, 25.8)); a.put_down("shoulder_pails", 0.9, (23.9, 24.8,)); a.put_down("broom", 1.2, (7.6, 17.2))
    a.gate("청하진 대숲", 1.2, 24); a.gate("청하진 뒷산", 36, 34.6); a.gate("청하진 들녘", 50.6, 14.6); a.gate("청하진 강변", 34.5, 3.2)
    for x, z in ((36, 33), (38.5, 28), (47, 31), (7, 28.6), (12, 25.8), (43, 14.5), (14, 9), (4, 10), (18.8, 30.8), (42.6, 27.4), (39.6, 25.6)):
        a.clear(x, z, 1.2)
    a.fringe("x", (("grass_tall", 0.42, 0.56), ("grass_tall", 0.44, 0.62), ("flowers", 0.32, 0.44)), 0.42)
    # 이름 없는 사람들
    a.folk("행인_수다", 27.9, 16.6); a.folk("행인_상인", 29, 16.8, "왼쪽")
    a.folk("행인_바구니", 22.6, 12.2, "왼쪽"); a.folk("행인_탕후루", 15.2, 14.9); a.folk("행인_아기업은", 16.3, 14.8, "왼쪽")
    a.folk("행인_국수장수", 27, 10.6); a.folk("행인_어부", 33.2, 9.2); a.folk("행인_상인", 34.2, 9.3, "왼쪽")
    a.folk("행인_비질", 44.4, 17.8, "거닐기 1.6"); a.folk("행인_빨래", 40.6, 6.3)
    a.folk("행인_아이", 24, 16.9, "길 24 16.9 31 15.4 26.5 12.6 20 15.4", "걸음 2.2"); a.folk("행인_짐꾼", 47, 15.6, "길 47 15.6 36 16.4 27 14.6 15 16.4 9 20.2")
    a.folk("행인_물동이", 30.8, 14.6, "길 30.8 13.9 28 15.4 20.4 17.2 12 18.6"); a.folk("행인_바구니", 34.4, 24, "길 34.4 24 30 18.4 38 16 45 16.6")
    return a


def hermitage():
    a = Land("운대암", 44, 34, ".")
    a.look("공기 노을 맑음"); a.look("해 1.2 36 -30 FFDCB0"); a.look("안개 20 52 F0C8A8"); a.look("노출 0.35"); a.look("둘레 bamboo|pine 5"); a.look("소리 wind")
    a.blob(21, 17, 11.5, 6.4, "%")
    a.path([(42, 4), (36, 5), (31, 8), (28, 12), (24, 15)], 2.6, ",")
    a.path([(12, 16), (6, 13), (5, 8)], 2, ",")
    a.path([(29, 18), (35, 20), (38, 25)], 2, ",")
    a.path([(17, 1.5), (18, 5), (13, 8), (6, 6), (0, 6.5)], 2, "~")
    a.rect(5, 5, 8, 9, "=", "~"); a.rect(4, 5, 7, 9, "=", "~")
    a.rim("B", "서북", 4, ".", 0.7); a.rim("p", "동", 2.4, ".", 0.6); a.rim("b", "남", 1.4, ".", 0.5)
    a.scatter("Bp", 26, ".", (2, 24, 42, 33)); a.scatter("gb*g", 60, "."); a.scatter("nn", 10, "%"); a.scatter("r", 8, ".")
    a.blob(38, 25.5, 2.4, 1.8, ".", "Bpbr"); a.blob(7, 25, 2.4, 2, ".", "Bpbr")
    a.path([(12, 20), (9, 23), (7, 25)], 1.8, ".", "Bpbr")
    a.stand("nunnery", 21, 22, 5.6, solid=2.6)
    a.stand("strawhut", 31, 21.5, 3.9, solid=2)
    a.stand("stonebuddha", 13.4, 20.6, 3, solid=1)
    a.stand("stupa", 26.8, 18.8, 1.6, solid=0.5)
    a.stand("well", 15.2, 13.2, 1.3, solid=0.8)
    a.stand("firewood", 29, 16.4, 1.2, solid=0.6)
    a.stand("cairn", 9.6, 17.6, 1.5, solid=0.6)
    a.stand("veg", 33.5, 12, 2.2, "눕힘")
    a.stand("board", 25.2, 13.6, 2.3, solid=0.4); a.stand("echostele", 22.8, 12.8, 1.9, solid=0.5)
    a.gate("청하진", 42.6, 4.2); a.gate("운대암 폭포", 21, 32.6)
    a.path([(17, 20), (16.6, 26), (21, 30), (21, 34)], 2.2, ",", ".Bpbrg*")
    for x, z in ((21, 17), (10.6, 16.4), (30, 14), (38, 25), (7, 25), (5, 10.5), (24, 6), (36, 14)):
        a.clear(x, z, 1.2)
    return a


def mountain():
    a = Land("흑풍산", 56, 40, "f")
    a.look("공기 노을 맑음"); a.look("해 1.4 30 -35 FFB878"); a.look("안개 20 56 C08468"); a.look("노출 0.45"); a.look("둘레 pine_big|pine_small 6"); a.look("소리 wind")
    a.path([(0, 9), (9, 10), (16, 14), (24, 14), (28, 19), (28, 26)], 3, ",")
    a.path([(24, 14), (34, 11), (44, 13), (56, 12)], 2.8, ",")
    a.path([(15, 14), (10, 20), (9, 27)], 2.2, ",")
    a.path([(28, 21), (38, 22), (47, 24), (49, 29)], 2, ",")
    a.blob(28, 23, 6, 3.4, ","); a.blob(16, 24, 3.4, 2.4, "."); a.blob(38, 16.5, 4, 2.2, ".")
    a.path([(38, 0), (36, 5), (40, 9), (39, 14), (44, 18), (56, 19)], 2.4, "~")
    a.rect(37, 8, 44, 14, ",", "~"); a.rect(37, 9, 43, 14, "=", ",")
    a.path([(34, 11), (36.5, 11.4)], 2.8, ","); a.path([(43, 13), (47, 13)], 2.8, ",")
    a.rim("P", "서북동남", 3, "f", 0.7)
    a.scatter("PPQGG", 170, "f"); a.scatter("g*", 14, "."); a.scatter("PQ", 40, "f", (2, 28, 16, 39))
    a.rect(13, 30, 45, 40, "f", "PQGg"); a.blob(29, 34, 10, 4, ",")
    a.scatter("PP", 26, "f", (13, 36, 45, 40))
    a.row("palisade", 14, 43.5, 28.4, 3.4, 0.7, skip=((24.2, 31.8),))
    a.stand("fortgate", 28, 28.2, 6, solid=1.2, foot=8, gap=2.6)
    a.stand("chiefhouse", 28, 34.5, 6.4, solid=2.4)
    a.stand("watchtower", 38.5, 30.2, 7, solid=1.4, foot=2.2)
    a.stand("dugout", 19, 32, 2.9, solid=1.4)
    a.stand("cave", 9, 30, 5, solid=1.6)
    a.stand("cliff", -0.6, 30.4, 4.6, solid=0.8)
    a.stand("logs", 20, 11.6, 1.2, solid=0.5); a.stand("campfire", 34.6, 24.4, 1.5, solid=0.5)
    a.stand("totem", 23, 25.4, 2.6, solid=0.4)
    a.stand("board", 32.4, 20.6, 2.3, solid=0.4); a.stand("echostele", 29, 19.8, 1.9, solid=0.5)
    a.gate("청하진", 1.2, 9); a.gate("낙수나루", 54.6, 12); a.gate("흑풍산 검은 솔숲", 26, 1.2); a.gate("흑풍산 봉우리", 48.5, 38.6)
    a.path([(25, 14), (26, 8), (26, 0)], 2.4, ",", "fPQG"); a.path([(49, 29), (48.5, 40)], 2.4, ",", "fPQG")
    for x, z in ((28, 26), (18, 16), (17, 24), (9, 28.4), (49, 28.6), (37, 17), (12, 12), (46, 14), (22, 12), (33, 7), (35, 23), (50, 8), (24, 20)):
        a.clear(x, z, 1.4)
    a.path([(34, 11), (33, 7)], 1.8, "f", "PQG"); a.path([(49, 12.5), (50, 8)], 1.8, "f", "PQG")
    return a


# ─────────────── 2장 ───────────────


def tombs():
    a = Land("북망산", 52, 36, ";")
    a.look("공기 밤 반딧불"); a.look("해 1.3 48 -30 88B4D8"); a.look("하늘빛 6A8C9C 343E46"); a.look("안개 14 46 16303C"); a.look("노출 1.35"); a.look("둘레 deadtree|crowtree 5"); a.look("소리 crow")
    a.path([(26, 0), (26, 24)], 3, "%"); a.blob(26, 23, 6, 3.4, "%")
    a.path([(26, 9), (15, 12), (11, 18)], 2.2, ","); a.path([(26, 13), (38, 15), (43, 22), (42, 28)], 2.2, ","); a.path([(15, 12), (6, 8)], 2, ",")
    a.rim("K", "서북동", 3, ";", 0.6); a.scatter("ddD", 90, ";"); a.scatter("K", 22, ";", (3, 24, 49, 35)); a.scatter("K", 10, ";", (3, 2, 20, 9)); a.scatter("n", 14, "%")
    a.stand("tombgate", 26, 28, 6.4, solid=2.4)
    a.stand("hut", 10.5, 20, 4.2, solid=2)
    a.stand("altar", 26, 22.6, 1.8, solid=0.8)
    for z in (6, 11.5, 17):
        a.stand("stonehorse" if z != 11.5 else "stonegeneral", 22.4, z, 2.4, solid=0.6); a.stand("stonehorse" if z != 11.5 else "stonegeneral", 29.6, z, 2.4, "뒤집기", solid=0.6)
    for x, z, h in ((36, 19.5, 2.8), (17, 24.6, 2.6), (44, 25, 2.2), (33, 7, 2.2), (45, 11, 2.6), (6, 13, 2), (16, 5, 2.2), (39, 9.4, 1.9)):
        a.stand("mound_big" if h > 2.3 else "mound_small", x, z, h, solid=h * 0.7)
    a.stand("steles", 32.5, 22, 1.8, solid=0.4); a.stand("steles", 41, 17.6, 1.7, solid=0.4); a.stand("turtle", 19, 19.4, 2.4, solid=0.8)
    a.stand("censer", 26, 20.4, 1.2, solid=0.5)
    a.row("stonewall", 1, 14, 24.4, 1.6, 0.5, skip=((8, 11),)); a.row("stonewall", 36, 50, 30, 1.6, 0.5, skip=((40.5, 43.5),))
    a.look("등불 10.5 1.8 19 10 7 7FC8FF"); a.look("등불 26 1.4 20 9 7 7FC8FF"); a.look("등불 42 1.2 28 5 5 7FC8FF")
    a.stand("board", 13.6, 16.6, 2.3, solid=0.4); a.stand("echostele", 16, 15.8, 1.9, solid=0.5)
    a.gate("낙양", 26, 1.2); a.gate("북망산 뒷비탈", 42.6, 34.6)
    a.path([(42, 31), (42.6, 36)], 2.2, "%", ";KDd")
    for x, z in ((42, 28), (42, 32), (6, 8), (9.5, 26.5), (48, 17), (36, 17.6), (11, 17.6), (20, 14)):
        a.clear(x, z, 1.4)
    a.path([(42, 28), (42, 32)], 1.8, ";", "KDd"); a.path([(10, 23), (9.5, 26.5)], 1.8, ";", "KDd"); a.path([(41, 18), (48, 17)], 1.8, ";", "KDd")
    return a


def temple():
    a = Land("소림사", 56, 42, ".")
    a.look("공기 노을 맑음"); a.look("해 1.25 34 -30 FFE4C0"); a.look("안개 26 70 F4DCC0"); a.look("노출 0.5"); a.look("둘레 pine|tree_oak 6"); a.look("소리 wind")
    a.path([(28, 0), (28, 12)], 3.4, "%"); a.rect(8, 13, 48, 30, "h"); a.rect(23, 28, 34, 33, "h")
    a.path([(28, 5), (14, 6), (6, 8)], 2, ","); a.path([(28, 6), (42, 6), (50, 9), (52, 18)], 2, ",")
    a.path([(8, 22), (3, 24)], 2, ",")
    a.rect(36, 14, 45, 18, "#")
    a.rim("p", "서북동", 3.4, ".", 0.65); a.rim("b", "남", 1.6, ".", 0.4); a.scatter("Tpb", 30, ".", (6, 31, 50, 41)); a.scatter("gb*g", 90, "."); a.scatter("r", 10, ".")
    a.stand("mainhall", 28.5, 31, 9.6, solid=3.6)
    a.stand("belltower", 14, 28.5, 7.4, solid=2.4)
    a.stand("pagoda", 43, 28.5, 9.6, solid=2)
    a.stand("dorm", 14.6, 21.4, 4.6, solid=2)
    a.stand("templegate", 28, 12, 5.6, solid=0.8, foot=0.1)
    w = 5.6 * aspect("templegate") / 2
    a.row("templewall", 8, 28 - w + 0.3, 12.4, 2.6, 0.5); a.row("templewall", 28 + w - 0.3, 48, 12.4, 2.6, 0.5)
    a.stand("well", 11.4, 16, 1.3, solid=0.8); a.stand("censer", 28.5, 22.6, 1.8, solid=0.7)
    a.stand("dummy", 38, 24.6, 1.9, solid=0.5); a.stand("dummy", 40.6, 24.2, 1.9, solid=0.5)
    a.stand("veg", 38.5, 14.4, 2.2, "눕힘"); a.stand("veg", 42.5, 14.4, 2.2, "눕힘")
    a.stand("stonebuddha", 51, 20, 2.8, solid=1); a.stand("steles", 6.6, 9.4, 1.8, solid=0.4)
    a.stand("board", 33, 9.6, 2.3, solid=0.4); a.stand("echostele", 36.4, 8.8, 1.9, solid=0.5)
    a.gate("낙양", 28, 1.2); a.gate("소림사 탑림", 1.2, 24); a.gate("소림사 뒷산", 34, 40.6)
    a.path([(5, 24), (0, 24)], 2.4, ",", ".pTbrg*"); a.path([(20, 36), (28, 37.4), (34, 38), (34, 42)], 2.2, ",", ".pTbrg*")
    for x, z in ((5, 7.4), (4, 24), (51, 18.4), (52, 30), (20, 36), (34, 4), (14, 4.6)):
        a.clear(x, z, 1.4)
    a.path([(51, 19), (53, 24), (52, 30)], 1.8, ".", "pTbr"); a.path([(9, 30.5), (12, 35), (20, 36)], 1.8, ".", "pTbr")
    a.rect(8, 29, 10, 32, ".", "pTbr")
    return a


def cliffs():
    a = Land("화산", 52, 38, ".")
    a.look("공기 낮 꽃잎"); a.look("해 1.25 40 -34 FFF0DC"); a.look("안개 24 60 E0E8F4"); a.look("노출 0.35"); a.look("둘레 rockpeak 9"); a.look("소리 wind")
    a.rect(0, 0, 52, 38, "@")
    a.blob(28, 18, 21, 12, "."); a.blob(27, 27, 15, 7, "."); a.path([(40, 12), (52, 9)], 5, ".")
    a.rect(14, 17, 37, 27, "w"); a.path([(52, 9), (42, 11), (32, 14), (26, 18)], 2.8, "w")
    a.path([(14, 20), (8, 22)], 2.4, "w"); a.path([(37, 22), (43, 24)], 2.2, "w"); a.path([(24, 17), (18, 11), (16, 8)], 2, ",")
    a.scatter("p", 26, "."); a.scatter("gb*g*", 90, "."); a.scatter("r", 14, "."); a.scatter("C", 8, ".")
    a.rect(18, 10, 39, 17, ".", "pC")       # 마당 앞의 키 큰 나무는 사람을 가린다
    a.blob(16, 7, 4, 2.6, ".", "@")
    a.scatter("V", 14, "@", (0, 26, 52, 38))
    a.stand("taohall", 25.5, 28, 9.4, solid=3.4)
    a.stand("taohouse", 38.6, 25.4, 5, solid=2.2)
    a.stand("taopavilion", 9.4, 21.6, 5.6, solid=1.4, foot=2.8)
    a.stand("taogate", 43.4, 9.4, 5.4, solid=0.6, foot=0.1)
    a.stand("plum_white", 17, 22.6, 5.4, solid=0.6, foot=1); a.stand("plum_pink", 34, 21.6, 4.8, solid=0.6, foot=1); a.stand("plum_white", 32, 27, 4.8, solid=0.6, foot=1); a.stand("plum_white", 13, 13.4, 4.6, solid=0.6, foot=1)
    a.stand("swordmound", 35.4, 11.6, 2.4, solid=1)
    a.stand("stele", 16, 7.4, 2.2, solid=0.5)
    a.stand("goban", 11.6, 19.6, 0.9, solid=0.5)
    a.stand("board", 40.4, 14.4, 2.3, solid=0.4); a.stand("echostele", 42.8, 14.8, 1.9, solid=0.5)
    a.gate("낙양", 50.6, 9); a.gate("화산 매화골", 28.4, 1.6); a.gate("화산 잔도", 7.6, 15)
    a.path([(28, 9), (28.4, 0)], 3, ".", "@"); a.path([(13, 16), (7.6, 15)], 3, ".", "@")
    for x, z in ((16, 6.4), (43.6, 23.6), (28, 8.4), (22, 9), (45, 14), (12, 25)):
        a.clear(x, z, 1.4)
    return a


LANDS = [village, hermitage, mountain, lambda: ferry.ferry(sys.modules[__name__]), lambda: luoyang.capital(sys.modules[__name__]), tombs, temple, cliffs]

if __name__ == "__main__":
    import draw_wilds
    made = [make() for make in LANDS] + draw_wilds.all_lands(sys.modules[__name__])
    picked = [word for word in sys.argv[1:] if not word.endswith(".png")]
    for land in made:
        if not picked or land.name in picked:
            land.save()
    for target in sys.argv[1:]:
        if target.endswith(".png"):
            preview([land for land in made if not picked or land.name in picked], target)
