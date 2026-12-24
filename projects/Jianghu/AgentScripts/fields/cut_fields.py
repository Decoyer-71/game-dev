"""GPT 가 그린 마을 재료를 게임이 읽는 낱장으로 자른다 → Resources/Stage/Fields · Stage/Tiles

  python cut_fields.py [원본 이름…]     이름을 적으면 그것만 (예: field_village/b1)

높이(m)는 게임에 세우는 키다. 모든 그림을 1m = 48도트로 맞춰 도트의 굵기가 고르다.
"""
import importlib.util
import os
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(sys.argv[0]))
ROOT = os.path.join(HERE, "..", "..")
RAW, OUT = os.path.join(ROOT, "ArtDrafts", "raw"), os.path.join(ROOT, "Assets", "Resources", "Stage")
DOTS = 48

spec = importlib.util.spec_from_file_location("pack_dots", os.path.join(HERE, "..", "dots", "pack_dots.py"))
pack = importlib.util.module_from_spec(spec)
spec.loader.exec_module(pack)

SHEETS = {
    "field_common/n1": [("tree_oak", 4.8), ("tree_cherry", 4.4), ("bamboo", 4.6), ("pine", 5.2)],
    "field_common/n2": [("bush", 1.1), ("flowerbush", 1.1), ("rock", 1.0), ("stones", 0.8), ("grass_tall", 0.8), ("flowers", 0.6), ("stump", 0.7)],
    "field_common/t1": [("herb", 0.8), ("ginseng", 0.8), ("mushroom", 0.6), ("chest", 0.9), ("chest_open", 1.2), ("dugsoil", 0.6)],
    "field_common/t2": [("board", 2.3), ("campfire", 1.5), ("fishing", 1.6), ("dummy", 1.9), ("jars", 1.2), ("smallshrine", 1.9)],
    "field_common/a1": [("hen", 0.6), ("dog", 0.75), ("cat", 0.55), ("buffalo", 1.5), ("horse", 1.9), ("rabbit", 0.45), ("deer", 1.6), ("crow", 0.5)],
    "field_village/b1": [("inn", 7.4), ("smithy", 4.8)], "field_village/b2": [("tilehouse", 4.8), ("thatch", 4.4), ("smalltile", 4.4)],
    "field_village/b3": [("shrine", 5.6), ("greenshop", 2.9), ("redshop", 2.8)], "field_village/b4": [("wall", 2.4), ("fence", 1.1), ("veg", 2.2), ("laundry", 1.9)],
    "field_ferry/b1": [("tavern", 5.0), ("fisher", 4.4)], "field_ferry/b2": [("pavilion", 4.6), ("warehouse", 4.8), ("cargo", 1.6)],
    "field_ferry/b3": [("boat1", 3.4), ("boat2", 2.6), ("boat3", 1.6)], "field_ferry/b4": [("reeds_big", 1.8), ("reeds_small", 1.4), ("shorerock", 0.9), ("lotus", 0.7)],
    "field_mountain/b1": [("fortgate", 6.0), ("chiefhouse", 6.4)], "field_mountain/b2": [("palisade", 3.4), ("watchtower", 7.0), ("dugout", 2.9), ("logbridge", 5.0)],
    "field_mountain/b3": [("cliff", 5.0), ("cave", 5.0)], "field_mountain/b4": [("pine_big", 5.8), ("pine_small", 4.6), ("logs", 1.2), ("boulder", 1.4)],
    "field_luoyang/b1": [("citygate", 9.4)], "field_luoyang/b2": [("restaurant", 9.4), ("armory", 4.9)], "field_luoyang/b3": [("hqgate", 8.0), ("silkshop", 5.0)],
    "field_luoyang/b4": [("citywall", 5.6), ("paifang", 5.4), ("house", 4.8)], "field_luoyang/b5": [("arena", 3.0), ("railing", 1.1), ("pond", 2.6)],
    "field_beimang/b1": [("tombgate", 6.4), ("hut", 4.2)], "field_beimang/b2": [("mound_big", 2.8), ("mound_small", 2.0), ("steles", 1.8), ("turtle", 2.4)],
    "field_beimang/b3": [("deadtree", 4.6), ("crowtree", 4.6), ("stonehorse", 2.4), ("stonegeneral", 2.4)], "field_beimang/b4": [("stonewall", 1.6), ("altar", 1.8), ("thornbush", 1.0), ("censer", 1.4)],
    "field_temple/b1": [("mainhall", 9.6)], "field_temple/b2": [("belltower", 7.4), ("templegate", 5.6), ("pagoda", 9.6)],
    "field_temple/b3": [("dorm", 4.6), ("nunnery", 5.6)], "field_temple/b4": [("templewall", 2.6), ("strawhut", 3.9), ("stonebuddha", 3.0), ("well", 1.7)],
    "field_huashan/b1": [("taohall", 9.4)], "field_huashan/b2": [("taopavilion", 5.6), ("taogate", 5.4), ("taohouse", 5.0)],
    "field_huashan/b3": [("cliffwall", 6.0), ("rockpeak", 9.0)], "field_huashan/b4": [("plum_white", 5.4), ("plum_pink", 4.8), ("chainrail", 1.1), ("swordmound", 2.4)],
    "field_road/r1": [("signpost", 2.0), ("brokencart", 1.8), ("tent", 2.6), ("cairnflag", 1.4), ("barricade", 2.4)],
    "field_road/r2": [("teahut", 4.0), ("ruinwall", 1.9), ("watermill", 5.4), ("bridgerail", 1.1)],
    "field_cult/c1": [("brazier", 2.4), ("cultbanner", 3.4), ("serpent", 3.6), ("snow_rock", 1.3), ("snow_wall", 1.4)],
    "field_cult/c2": [("snow_spruce", 5.2), ("snow_pine", 2.8), ("snow_peak", 9.0)],
}
# 거리 무대에 이미 있는 소품을 마을에서도 쓴다: 무대/그림 → (이름, 높이)
BORROWED = {"나루/lamp": "lamp", "산길/cairn": "cairn", "암자/firewood": "firewood", "암자/pagoda": "stupa", "산채/totem": "totem", "낙양/lion": "lion",
            "낙양/cauldron": "cauldron", "화산/stele": "stele", "화산/goban": "goban"}
# 타일: 원본 → (이름, 한 변 도트). 1m = 32도트
TILES = {"grass": 192, "dirt": 192, "water": 192, "forest": 192, "field": 128, "sand": 192, "drygrass": 192, "moss": 192, "snow": 192, "blackstone": 128, "gravel": 192}
GAIN = {"blackstone": 2.1}         # 그린 대로 두면 길이 아니라 구덩이로 보이고, 검은 옷을 입은 사람이 묻힌다
FLOORS = {"낙양": ("paving", 128), "소림사": ("temple", 128), "화산": ("white", 128), "나루": ("deck", 96)}


def tile(source, name, size):
    im = Image.open(source).convert("RGB")
    if name in GAIN: im = im.point(lambda v: min(255, int(v * GAIN[name] + 14)))
    im.resize((size, size), Image.Resampling.BOX).quantize(48, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB").save("%s/Tiles/%s.png" % (OUT, name))


if __name__ == "__main__":
    os.makedirs(OUT + "/Fields", exist_ok=True)
    os.makedirs(OUT + "/Tiles", exist_ok=True)
    wanted = sys.argv[1:]
    for sheet, items in SHEETS.items():
        path = "%s/%s.png" % (RAW, sheet)
        if (wanted and sheet not in wanted) or not os.path.exists(path):
            continue
        a = pack.load(path)
        try:
            cuts = pack.split(a, len(items), 0.02) if len(items) > 1 else [a]
        except SystemExit as problem:
            print(sheet, problem)
            continue
        for (name, height), cut in zip(items, cuts):
            cut = pack.trim(cut)
            while height * DOTS > cut.shape[0] * 0.8:        # 원본이 작으면 칸 사이가 빈다
                cut = cut.repeat(2, 0).repeat(2, 1)
            small = pack.regrid(cut, height * DOTS / cut.shape[0], 64)
            Image.fromarray(small).save("%s/Fields/%s.png" % (OUT, name))
            print(sheet, name, small.shape[1], small.shape[0])
    if not wanted:
        for source, name in BORROWED.items():
            Image.open("%s/Sets/%s.png" % (OUT, source)).save("%s/Fields/%s.png" % (OUT, name))
        for name, size in TILES.items():
            if os.path.exists("%s/field_tiles/%s.png" % (RAW, name)):
                tile("%s/field_tiles/%s.png" % (RAW, name), name, size)
        for stage, (name, size) in FLOORS.items():
            tile("%s/Sets/%s/floor.png" % (OUT, stage), name, size)
        # 벼랑 아래의 구름 — 흰 안개에 옅은 결
        rng = np.random.RandomState(3)
        far = np.hypot(np.fft.fftfreq(192)[:, None] * 2.2, np.fft.fftfreq(192)[None, :])        # 옆으로 누운 결, 이음매 없음
        soft = np.fft.ifft2(np.fft.fft2(rng.rand(192, 192)) * np.exp(-(far * 38) ** 2) * (far > 0)).real
        soft = (soft - soft.min()) / (soft.max() - soft.min())
        steps = np.round(soft * 5) / 5
        Image.fromarray(np.stack([206 + steps * 34, 216 + steps * 28, 232 + steps * 18], -1).astype("uint8")).save(OUT + "/Tiles/cloud.png")
