"""싸움의 소리를 층으로 쌓아 만든다. 원본과 읽는 법은 cut_sounds.py 와 같다.

  python -I cut_battle.py <wav 원본 폴더> <결과 폴더> [이름 ...]

한 소리는 다섯 층이다 — 첫 날(5000Hz 위의 짧은 끊김) · 몸통(400~1500) · 저음(30~120, 20~40ms 뒤에 따라온다)
· 버팀(눌러서 200ms 넘게 꽉 차 있는 구간) · 흩어지는 꼬리(좌우로 벌어진다).
앞의 셋은 가운데에 두고 꼬리만 좌우로 벌린다. 크기는 최고점이 아니라 가장 큰 100ms 의 평균으로 맞춘다 — 귀는 그것을 듣는다.
여기 있는 이름은 cut_sounds.py 의 같은 이름보다 이것이 먼저다. 고친 뒤 measure.py 로 잰다.
"""
import os
import sys
import wave

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from scipy.signal import butter, sosfilt, sosfiltfilt

import cut_sounds as base

RATE = base.RATE
base.SOURCE = {
    "swing_hit": "SWSH_SWING IMPACTS Quick Heavy Weapon Swing To Thud", "metal_hit": "METLImpt_METAL SWING HIT Weapon Swing To Metallic",
    "scrape": "METLFric_SWING SCRAPE Swift Melee Weapon", "whip": "WEAPWhip_WHIP Snap Crack 05", "whoosh": "Woosh Sweep Slide Infographics Basic",
    "sweep": "Impact Cut Sweep", "rush": "WINDDsgn_Wind, Rush, Whoosh, Long x5 01", "punch": "FGHTImpt_4 x Punch, Body 02",
    "smack": "FGHTImpt_Combat Punch Impact Light Hit", "sword": "WEAPSwrd_Sword Slide Cuts, Metallic, Impact CM4 2",
    "iron": "METLImpt_Metal Old File Impact Tap Against Tire Iron", "low_ring": "DSGNImpt_Metal Hit Thud Thump Low Ring Geofon 1",
    "bangs": "METLImpt_Metal Bangs, Metal Hits", "slice": "DSGNStngr_Action Deploy Units Sword Slice", "wood": "WOODImpt_Wooden Hit, Dark, Heavy Hit",
    "drop_a": "DSGNBass_Bass Drop & Downer Fast 16", "drop_b": "DSGNBass_Bass Drop & Downer Medium 04", "jump": "DSGNBass_Jump Start Drop 3",
    "boom_a": "EffectiveTrailer_Booms_Vol2_011", "boom_b": "EffectiveTrailer_Booms_Vol2_075", "boom_c": "EffectiveTrailer_Booms_Vol2_214",
    "blast": "EXPLDsgn_Explosion Small Blast", "burst": "13 Fireworks_powerful explosions", "cracker": "OBJMisc_CrackerPull_WithBang_Effected_03",
    "fire_whoosh": "FIREWhsh_Whoosh Fire Deep Growl", "flames": "FIREBurn_Loop Elements Fire", "campfire": "24 Campfire, Dropping Fresh Pine Branches",
    "douse": "42 Campfire, Putting Out Fire", "freeze": "ICEBrk_Skill Freeze Whoosh Break", "ice_snap": "ice, crack, ice block snapping-001",
    "ice_crush": "ice, block of ice crushed, heavy-015", "ice_split": "ice, surface cracking, fissure, fast, hard-003", "glass": "GLASMvmt_Whoosh Glass",
    "clap": "STORM_Texas Rain Thunder Initial Crash", "rumble": "THUN_Interior Thunder Rumble", "spark": "ELECMisc_Impact Electric Tonal Deep",
    "liquid": "WATRMisc_Water, Liquid Impact", "submerge": "WATRImpt_Impact Water Deep", "bubbles": "Cartoon Bubbles Short", "gore": "GORESplt_Gore Designed Transient",
    "blood": "WOODImpt_Hit Blood Spill Splat", "arrow": "Arrow Hit Rattle", "evil": "magic, action gesture, evil presence", "astral": "magic, energy flow, astral travel-015",
    "energy": "magic, energy flow, astonishment-001", "light": "MAGAngl_Magic Light Spell", "shimmer": "MAGShim_Shimmer Loop", "create": "GAMEMisc_Magic Creation 23",
    "noise_box": "DSGNErie_NoiseBoxHit_36", "slow_metal": "METLMisc_Metal, Slow Whoosh", "kalimba": "UIMisc_Kalimba 3 Up", "gusts": "WINDTonl_Wind Strong Gusts",
}


def cut(source, start, length, gain=0, at=0.0, speed=1.0, low=0, high=0, fade=0.03, rise=0.001, hard=0, wide=0.0, pan=0.0, back=False):
    """cut_sounds 의 cut 에 좌우를 더했다. wide 는 벌어진 정도(0~1), pan 은 왼쪽 -1 · 오른쪽 1, back 은 거꾸로 튼다."""
    return dict(locals())


def crack(n):
    """때릴 때마다 다른 첫 날 — 채찍 끝 · 주먹의 찰싹 · 폭죽의 딱."""
    return [cut("whip", 0.462, 0.09, gain=-3, low=1800, fade=0.06), cut("smack", 0.040, 0.10, gain=-3, low=1500, fade=0.07), cut("cracker", 0.083, 0.07, gain=-4, low=1800, fade=0.05)][n]


SWINGS = [(42.200, 0.26), (33.184, 0.26), (36.172, 0.26), (30.186, 0.55), (39.205, 0.50), (45.188, 0.55)]


def hit(n, tone):
    start, length = SWINGS[n]
    return [crack(n), cut("swing_hit", start, length, gain=0, speed=tone, low=250, fade=0.14, hard=6), cut("smack", 0.055, 0.22, gain=-6, speed=0.8 * tone, low=300, high=3000, hard=6, fade=0.12),
            cut("punch", [0.278, 2.280, 3.278][n], 0.28, gain=-1, at=0.012, speed=0.9 * tone, low=45, high=500, fade=0.16),
            cut("arrow", 0.450, 0.24, gain=-15, at=0.05, speed=1.1 * tone, low=1200, fade=0.18, wide=1.0)]


def heavy(n, tone):
    start, length = SWINGS[3 + n]
    return [crack((n + 1) % 3), cut("cracker", 0.083, 0.10, gain=-5, speed=0.7, low=900, fade=0.06), cut("swing_hit", start, length, speed=0.92 * tone, low=200, hard=8, fade=0.35),
            cut("wood", [2.27, 20.87, 37.51][n], 0.34, gain=-3, at=0.006, speed=1.1 * tone, low=150, high=2500, hard=6, fade=0.2),
            cut("boom_c", 0.262, 0.60, gain=-1, at=0.022, speed=1.25 * tone, low=38, high=260, fade=0.35),
            cut("blast", 0.02, 0.55, gain=-7, at=0.02, speed=0.95 * tone, low=400, high=6000, hard=5, fade=0.35, wide=0.7),
            cut("arrow", 0.450, 0.30, gain=-13, at=0.09, speed=0.8 * tone, low=1000, fade=0.22, wide=1.0)]


def true(n, tone):
    start, length = SWINGS[[3, 5][n]]
    return [cut("cracker", 0.083, 0.10, gain=-1, low=1200, fade=0.06), cut("iron", 0.129, 0.26, gain=-5, speed=1.7 * tone, low=900, fade=0.18), cut("slice", 0.360, 0.34, gain=-3, speed=1.1 * tone, low=350, hard=6, fade=0.2),
            cut("swing_hit", start, length, gain=-1, speed=0.9 * tone, low=180, hard=8, fade=0.3), cut("boom_b", 0.262, 0.75, gain=0, at=0.024, speed=1.15 * tone, low=34, high=280, fade=0.45),
            cut("metal_hit", 0.357, 1.0, gain=-10, at=0.01, speed=1.5 * tone, low=700, fade=0.7, wide=0.6),
            cut("glass", 1.1, 0.75, gain=-11, at=0.07, speed=1.3 * tone, low=1800, fade=0.5, wide=1.0)]


def clang(n, tone):
    return [cut("sword", [0.150, 4.335, 10.815][n], 0.60, gain=-2, speed=tone, hard=8, low=500, fade=0.35), cut("iron", 0.129, 0.30, gain=-2, speed=1.05 * tone, low=300, hard=4, fade=0.15),
            cut("bangs", [8.20, 14.09, 16.90][n], 0.28, gain=-3, at=0.004, speed=1.25 * tone, low=90, high=2200, hard=6, fade=0.18), cut("punch", 1.268, 0.18, gain=-5, at=0.012, low=60, high=400, fade=0.1),
            cut("metal_hit", 0.357, 0.80, gain=-8, speed=tone, low=300, fade=0.55, wide=0.8)]


# 이름 → (가장 큰 100ms 의 크기 dBFS, 버티게 누르는 정도 0~1, 앞을 자르는 문턱 dB, 층들)
SHOTS = {
    "hit": (-14.0, 0.55, -26, hit(0, 1.0)), "hit_2": (-14.0, 0.55, -26, hit(1, 1.06)), "hit_3": (-14.0, 0.55, -26, hit(2, 0.95)),
    "hit_heavy": (-11.8, 0.65, -26, heavy(0, 1.0)), "hit_heavy_2": (-11.8, 0.65, -26, heavy(1, 1.07)), "hit_heavy_3": (-11.8, 0.65, -26, heavy(2, 0.94)),
    "hit_true": (-10.6, 0.65, -26, true(0, 1.0)), "hit_true_2": (-10.6, 0.65, -26, true(1, 1.09)),
    "clang": (-13.5, 0.5, -26, clang(0, 1.0)), "clang_2": (-13.5, 0.5, -26, clang(1, 1.08)), "clang_3": (-13.5, 0.5, -26, clang(2, 0.93)),
    "parry": (-12.5, 0.55, -26, [cut("iron", 0.129, 0.32, speed=1.2, hard=4, fade=0.15), cut("sword", 4.335, 0.60, gain=-2, speed=1.1, hard=6, low=500, fade=0.35),
                                 cut("bangs", 16.90, 0.29, gain=-5, speed=1.4, low=100, high=2500, hard=6, fade=0.18), cut("boom_b", 0.262, 0.35, gain=-5, at=0.015, speed=1.4, low=45, high=300, fade=0.2),
                                 cut("metal_hit", 0.357, 1.50, gain=-7, speed=1.15, low=250, fade=1.0, wide=0.7), cut("scrape", 0.52, 1.75, gain=-10, at=0.03, speed=1.3, low=900, fade=0.9, rise=0.01, wide=1.0)]),
    # 절초의 마지막 한 칼 — 찢는 첫 날, 무너지는 몸통, 아래로 꺼지는 저음, 2초 넘게 굴러가는 꼬리
    "finisher": (-8.8, 0.7, -26, [cut("cracker", 0.083, 0.12, gain=-1, speed=0.8, low=900, fade=0.08), cut("clap", 3.330, 0.55, gain=-3, low=300, hard=8, fade=0.35, wide=0.5), cut("swing_hit", 30.186, 0.55, gain=-1, speed=0.75, low=120, hard=8, fade=0.3),
                                  cut("boom_c", 0.262, 3.4, gain=1, at=0.015, low=30, high=900, fade=2.2), cut("drop_b", 0.30, 1.8, gain=-3, at=0.05, low=28, high=180, fade=1.0), cut("blast", 0.02, 1.2, gain=-3, speed=0.8, low=250, hard=5, fade=0.7, wide=0.6),
                                  cut("fire_whoosh", 0.77, 1.5, gain=-6, at=0.03, low=300, fade=0.9, wide=0.8), cut("rumble", 6.31, 2.6, gain=-6, at=0.35, speed=1.0, low=40, high=2500, fade=1.6, rise=0.25, wide=0.9),
                                  cut("glass", 1.1, 0.9, gain=-15, at=0.12, speed=0.9, low=1500, fade=0.6, wide=1.0)]),
    # 모으는 소리 — 거꾸로 튼 터짐과 기운이 차오르다 뚝 끊긴다. 끊긴 뒤의 고요가 다음 한 방을 키운다
    "gather": (-15.0, 0.4, -46, [cut("boom_c", 0.262, 1.05, back=True, low=45, high=700, fade=0.012, rise=0.5), cut("glass", 1.1, 0.95, gain=-9, at=0.10, back=True, low=1500, fade=0.012, rise=0.6, wide=1.0),
                                 cut("astral", 28.2, 1.05, gain=-5, speed=1.0, low=200, high=5000, fade=0.012, rise=0.7, wide=0.7), cut("rush", 0.10, 0.80, gain=-7, at=0.25, low=300, fade=0.012, rise=0.55, wide=0.5)]),
    # 때려 붓기 전에 칼이 다가오는 소리. 길이 0.61초는 BattleScreen 이 맞는 순간에 맞춰 늘이는 값이라 바꾸지 않는다
    "heft": (-14.5, 0.5, -60, [cut("slow_metal", 0.0, 0.378, speed=0.62, low=60, hard=4, fade=0.02, rise=0.25), cut("fire_whoosh", 0.35, 0.488, gain=-6, speed=0.8, low=60, high=3500, hard=4, fade=0.02, rise=0.45),
                               cut("rush", 0.10, 0.60, gain=-9, at=0.0, low=900, fade=0.02, rise=0.5, wide=1.0)]),
    "blade_song": (-13.0, 0.4, -34, [cut("sword", 4.335, 0.60, gain=-4, speed=1.25, hard=6, low=700, fade=0.3), cut("scrape", 0.52, 1.75, at=0.02, gain=-1, speed=0.95, low=1100, high=11000, fade=1.1, rise=0.02, wide=0.8),
                                     cut("low_ring", 0.0, 1.8, gain=-5, speed=1.2, low=70, fade=1.0), cut("metal_hit", 0.357, 1.4, gain=-6, speed=0.8, low=250, high=4000, fade=0.9, wide=0.5)]),
    "surge": (-11.5, 0.6, -32, [cut("submerge", 0.0, 1.9, low=60, hard=5, fade=1.2), cut("liquid", 0.05, 0.9, gain=-2, speed=0.7, low=90, hard=4, fade=0.5), cut("jump", 0.06, 1.3, gain=-6, at=0.02, low=32, high=200, fade=0.8),
                                cut("rush", 0.09, 0.86, gain=-9, speed=0.6, low=700, fade=0.8, rise=0.05, wide=1.0)]),
    "quake": (-9.4, 0.65, -26, [cut("boom_b", 0.262, 2.0, low=32, fade=1.2), cut("swing_hit", 30.186, 0.55, gain=0, speed=0.62, low=90, hard=8, fade=0.3), cut("wood", 13.30, 0.38, gain=-2, speed=0.8, low=120, hard=6, fade=0.2),
                                cut("ice_split", 0.32, 1.1, gain=-5, at=0.05, speed=0.55, low=250, high=5000, hard=5, fade=0.9, wide=0.9), cut("blast", 0.02, 0.8, gain=-6, speed=0.7, low=300, high=5000, hard=4, fade=0.5, wide=0.5)]),
    "thunder": (-9.6, 0.65, -26, [cut("clap", 3.330, 0.60, low=200, hard=8, fade=0.35, wide=0.4), cut("cracker", 0.083, 0.10, gain=-2, speed=0.75, low=900, fade=0.06), cut("boom_b", 0.262, 2.6, gain=0, at=0.02, low=34, fade=1.5),
                                  cut("swing_hit", 30.186, 0.55, gain=-3, speed=0.7, low=150, hard=6, fade=0.3), cut("clap", 4.20, 1.9, gain=-6, at=0.35, low=90, high=5000, fade=1.2, rise=0.12, wide=1.0)]),
    # 휘두름 — 칼이 가른 바람이 좌우로 스친다
    "swish": (-17.0, 0.4, -30, [cut("metal_hit", 0.04, 0.312, speed=1.1, low=180, fade=0.07), cut("whip", 0.13, 0.30, gain=-8, speed=1.2, low=1500, fade=0.08, wide=1.0)]),
    "swish_2": (-17.0, 0.4, -30, [cut("whip", 0.13, 0.31, speed=0.95, low=150, hard=3, fade=0.08), cut("scrape", 0.0, 0.36, gain=-9, speed=1.2, low=1800, fade=0.12, wide=1.0)]),
    "swish_3": (-17.0, 0.4, -30, [cut("scrape", 0.0, 0.42, low=200, fade=0.16), cut("sweep", 0.55, 0.285, gain=-8, speed=1.2, low=900, fade=0.07, wide=1.0)]),
    "swish_quick": (-18.0, 0.4, -30, [cut("whoosh", 0.01, 0.20, low=200, hard=4, fade=0.06), cut("whip", 0.23, 0.18, gain=-8, speed=1.3, low=1800, fade=0.06, wide=1.0)]),
    "swish_quick_2": (-18.0, 0.4, -30, [cut("whip", 0.23, 0.205, speed=1.15, low=200, hard=4, fade=0.06), cut("scrape", 0.10, 0.22, gain=-9, speed=1.5, low=2000, fade=0.06, wide=1.0)]),
    "swish_quick_3": (-18.0, 0.4, -30, [cut("scrape", 0.0, 0.30, speed=1.4, low=250, hard=3, fade=0.10), cut("whoosh", 0.02, 0.18, gain=-9, speed=1.2, low=1500, fade=0.06, wide=1.0)]),
    "swish_heavy": (-14.5, 0.45, -30, [cut("metal_hit", 0.04, 0.312, speed=0.72, low=110, fade=0.09), cut("rush", 0.60, 0.36, gain=-7, at=0.03, speed=0.9, low=500, fade=0.12, rise=0.05, wide=1.0)]),
    "swish_heavy_2": (-14.5, 0.45, -30, [cut("sweep", 0.45, 0.385, low=70, fade=0.07), cut("whip", 0.13, 0.31, gain=-5, speed=0.72, low=80, fade=0.10), cut("rush", 0.50, 0.40, gain=-11, low=900, fade=0.12, rise=0.08, wide=1.0)]),
    "swish_heavy_3": (-14.5, 0.45, -30, [cut("scrape", 0.0, 0.42, speed=0.85, low=90, fade=0.18), cut("swing_hit", 30.02, 0.165, gain=-5, speed=0.5, low=70, fade=0.06), cut("rush", 0.40, 0.45, gain=-11, low=900, fade=0.15, rise=0.08, wide=1.0)]),
    # 기운마다의 맞는 소리 — 때리는 소리 위에 0.6~0.8 로 겹친다. 저음은 비워 둔다
    "element_fire": (-14.0, 0.5, -28, [cut("burst", 6.610, 0.16, gain=-4, low=400, hard=4, fade=0.1), cut("fire_whoosh", 0.77, 1.3, low=110, hard=5, fade=0.8), cut("flames", 3.0, 1.1, gain=-5, at=0.06, low=1200, hard=10, fade=0.8, rise=0.03, wide=1.0),
                                       cut("campfire", 42.56, 0.6, gain=-14, at=0.10, low=800, hard=8, fade=0.6, wide=1.0)]),
    "element_ice": (-14.0, 0.5, -28, [cut("ice_snap", 0.605, 0.25, low=350, hard=5, fade=0.12), cut("freeze", 0.110, 0.95, gain=-2, low=250, hard=4, fade=0.5), cut("ice_crush", 0.440, 0.8, gain=-6, at=0.05, speed=1.15, low=1200, hard=5, fade=0.6, wide=1.0),
                                      cut("glass", 1.1, 0.9, gain=-6, at=0.10, speed=1.45, low=1800, fade=0.6, wide=1.0)]),
    # 유리처럼 굳은 몸에 금이 간다 · 한꺼번에 깨진다(단목비의 절초)
    "glass_crack": (-14.0, 0.5, -30, [cut("ice_snap", 0.605, 0.25, gain=0, speed=1.25, low=500, hard=6, fade=0.12), cut("ice_split", 0.32, 0.7, gain=-3, at=0.02, speed=1.35, low=900, hard=5, fade=0.45, wide=0.7),
                                      cut("glass", 1.1, 0.5, gain=-10, at=0.03, speed=1.7, low=2200, fade=0.35, wide=1.0)]),
    "glass_burst": (-9.4, 0.65, -26, [cut("cracker", 0.083, 0.12, gain=-1, low=1000, fade=0.08), cut("ice_crush", 0.440, 0.8, gain=0, low=700, hard=6, fade=0.5, wide=0.5), cut("boom_b", 0.262, 1.9, gain=0, at=0.01, low=34, fade=1.2),
                                      cut("blast", 0.02, 0.8, gain=-4, at=0.01, speed=0.9, low=250, hard=5, fade=0.5, wide=0.5), cut("glass", 1.1, 1.0, gain=-1, at=0.03, speed=1.15, low=1500, fade=0.7, wide=1.0), cut("glass", 1.1, 0.9, gain=-7, at=0.22, speed=1.6, low=2200, fade=0.7, wide=1.0)]),
    "element_thunder": (-13.5, 0.5, -28, [cut("cracker", 0.083, 0.12, low=1200, fade=0.08), cut("clap", 3.330, 0.45, gain=0, speed=1.15, low=400, hard=8, fade=0.3, wide=0.4), cut("spark", 0.030, 1.1, gain=-2, speed=1.2, low=500, hard=6, fade=0.7, wide=0.7),
                                          cut("clap", 3.740, 0.5, gain=-8, at=0.16, speed=1.3, low=700, hard=6, fade=0.4, wide=1.0)]),
    "element_poison": (-15.0, 0.5, -30, [cut("liquid", 0.140, 0.6, speed=0.75, low=130, hard=4, fade=0.35), cut("bubbles", 0.0, 0.85, gain=-4, at=0.08, speed=0.62, low=150, high=3500, fade=0.3, wide=0.7),
                                         cut("douse", 0.45, 1.3, gain=-4, at=0.04, low=1500, hard=6, fade=0.9, rise=0.05, wide=1.0)]),
    "element_blood": (-13.8, 0.55, -28, [cut("gore", 0.010, 0.5, low=150, hard=5, fade=0.3), cut("blood", 0.0, 0.30, gain=-2, speed=0.85, low=200, hard=4, fade=0.12), cut("liquid", 0.140, 0.5, gain=-5, at=0.05, speed=0.9, low=250, high=5000, fade=0.35, wide=0.8),
                                         cut("gore", 0.05, 0.5, gain=-9, at=0.12, speed=1.3, low=1200, fade=0.35, wide=1.0)]),
    "element_wind": (-15.0, 0.45, -30, [cut("whip", 0.462, 0.10, gain=-4, low=1200, fade=0.07), cut("sweep", 0.60, 0.235, speed=0.9, low=200, fade=0.1), cut("rush", 0.10, 0.85, low=250, hard=4, fade=0.5, wide=0.6),
                                        cut("gusts", 20.0, 1.0, gain=-6, at=0.08, speed=1.5, low=900, fade=0.7, rise=0.05, wide=1.0)]),
    "element_water": (-14.5, 0.5, -30, [cut("submerge", 0.040, 0.6, low=150, hard=5, fade=0.35), cut("liquid", 0.140, 0.55, gain=-1, speed=1.1, low=200, hard=4, fade=0.35), cut("douse", 0.37, 0.8, gain=-7, at=0.04, speed=0.9, low=1200, hard=5, fade=0.6, wide=1.0)]),
    "element_dark": (-14.0, 0.5, -30, [cut("noise_box", 0.060, 0.8, speed=0.8, low=80, hard=4, fade=0.5), cut("evil", 12.0, 1.3, gain=-2, at=0.02, low=150, hard=3, fade=0.9, rise=0.02, wide=0.8), cut("glass", 1.1, 0.8, gain=-13, back=True, speed=0.6, low=900, fade=0.1, rise=0.5, wide=1.0)]),
    # 상태이상이 들러붙는다 — 낮은 것이 조여들고, 탁한 울림이 남는다
    "ailment": (-16.0, 0.45, -32, [cut("noise_box", 0.060, 0.5, low=120, high=3000, hard=3, fade=0.3), cut("drop_a", 0.16, 0.9, gain=-3, speed=1.4, low=70, high=900, fade=0.5), cut("evil", 16.0, 0.95, gain=-5, at=0.03, speed=1.2, low=350, high=6000, fade=0.6, rise=0.04, wide=0.9),
                                   cut("scrape", 0.9, 0.7, gain=-14, at=0.05, speed=0.6, low=700, high=6000, fade=0.6, wide=1.0)]),
    # 옥빛 기운이 몸을 돈다 — 맑은 종알갱이가 좌우로 번지고 아래에서 따뜻한 것이 차오른다
    "jade_flow": (-17.0, 0.35, -40, [cut("energy", 3.0, 1.9, low=180, high=6000, fade=0.9, rise=0.3, wide=0.6), cut("light", 0.020, 1.9, gain=-6, speed=0.85, low=500, high=9000, fade=1.2, rise=0.02, wide=1.0),
                                     cut("shimmer", 6.0, 1.8, gain=-12, speed=0.7, low=1500, high=9000, fade=1.0, rise=0.35, wide=1.0), cut("kalimba", 0.0, 0.54, gain=-9, at=0.10, speed=0.5, fade=0.5, wide=0.4)]),
}


# 때리는 소리가 10dB 내려앉기까지의 초. 참고한 싸움은 보통 0.22~0.44, 큰 것 0.7~0.8, 마지막 하나만 1.27 이었다
HOLDS = {"hit": 1.0, "hit_heavy": 1.0, "hit_true": 1.2, "clang": 1.6, "parry": 1.8, "finisher": 2.3, "quake": 1.7, "thunder": 1.9, "surge": 1.5,
         "element_fire": 1.2, "element_ice": 0.9, "element_thunder": 0.95, "element_poison": 1.0, "element_blood": 0.9, "element_wind": 1.0, "element_water": 0.95, "element_dark": 1.0}


def shape(c, files):
    lead = min(0.02, c["start"])
    x = base.read(files[c["source"]], c["start"] - lead, c["length"] + lead, 1)
    x = base.band(x, c["low"], c["high"])[int(lead * RATE):]
    x = base.squash(x, c["hard"])
    if c["speed"] != 1:
        if c["speed"] > 1:
            x = sosfilt(butter(4, 0.45 * RATE / c["speed"], "low", fs=RATE, output="sos"), x)
        x = np.interp(np.arange(0, len(x) - 1, c["speed"]), np.arange(len(x)), x)
    if c["back"]:
        x = x[::-1].copy()
    x = base.ramp(x, c["rise"], c["fade"])
    x = x / np.abs(x).max() * base.level(c["gain"])
    room = int(0.03 * RATE)
    mid = np.concatenate([x, np.zeros(room)])
    # 벌림은 가운데 소리를 조금 늦춰 한쪽에 더하고 다른 쪽에서 뺀 것이다. 한 갈래로 합치면 본디 소리로 돌아온다
    side = np.zeros(len(mid))
    for late, much in ((0.0113, 0.6), (0.0191, -0.5)):
        at = int(late * RATE)
        side[at:at + len(x)] += x * much
    side = sosfiltfilt(butter(2, 300, "high", fs=RATE, output="sos"), side) * c["wide"] + mid * c["pan"] * 0.6
    return int(c["at"] * RATE), np.stack([mid + side, mid - side], 1)


def loudest(x):
    n = int(RATE * 0.1)
    return 10 * np.log10(np.convolve((x ** 2).mean(1), np.ones(n) / n, "same").max() + 1e-12)


def press(x, much):
    """큰 순간을 눌러 뒤의 몸통을 끌어올린다. 톡 튀고 마는 소리가 꽉 찬 소리가 된다."""
    n = int(RATE * 0.012)
    env = np.sqrt(np.convolve((x ** 2).mean(1), np.ones(n) / n, "same"))
    env = np.maximum(env, env.max() * 0.03)                       # 바닥의 잡음까지 끌어올리지는 않는다
    return x * ((env / env.max()) ** (-much))[:, None]


def strike(x, hold):
    """때린 순간을 세우고 뒤를 가라앉힌다. 첫 30ms 는 5dB 높고 hold 초에 10dB 내려온다. 누르기만 하면 벽처럼 들린다."""
    t = np.arange(len(x)) / RATE
    return x * base.level(5 * np.exp(-t / 0.03) - 10 * (t / hold) ** 0.85)[:, None]


def limit(x, target, roof=0.89):
    """최고점은 천장 아래에 두고 크기를 목표에 맞춘다. 넘치는 봉우리만 둥글게 눕힌다."""
    gain = 1.0
    for _ in range(14):
        y = x * gain
        y = np.where(np.abs(y) > roof * 0.6, np.sign(y) * roof * (0.6 + 0.4 * np.tanh((np.abs(y) / roof - 0.6) / 0.4)), y)
        off = target - loudest(y)
        if abs(off) < 0.05:
            break
        gain *= base.level(off)
    return y


def make(files, target, much, gate, layers, hold=None):
    parts = [shape(c, files) for c in layers]
    total = np.zeros((max(at + len(x) for at, x in parts), 2))
    for at, x in parts:
        total[at:at + len(x)] += x
    total = press(total, much)
    total /= np.abs(total).max()
    first = np.argmax(np.abs(total).max(1) > base.level(gate))
    total = total[max(0, first - int(0.002 * RATE)):]
    if hold:
        total = strike(total, hold)
    last = len(total) - np.argmax(np.abs(total[::-1]).max(1) > base.level(-50))
    total = total[:last].copy()
    edge, end = int(0.001 * RATE), min(len(total) // 4, int(0.05 * RATE))
    total[:edge] *= np.linspace(0, 1, edge)[:, None]
    total[-end:] *= (0.5 + 0.5 * np.cos(np.linspace(0, np.pi, end)))[:, None]
    return limit(total, target)


def main():
    folder, target, wanted = sys.argv[1], sys.argv[2], sys.argv[3:]
    files = base.find_sources(folder)
    for name, (loud, much, gate, layers) in SHOTS.items():
        if wanted and name not in wanted:
            continue
        x = make(files, loud, much, gate, layers, HOLDS.get(name.rstrip("_23")))
        if name in ("gather", "heft"):                              # 뚝 끊겨야 다음 한 방이 산다
            x = x[:len(x) - int(0.03 * RATE)] if name == "gather" else x[:int(0.61 * RATE)]
            x[-220:] *= np.linspace(1, 0, 220)[:, None]
        base.write(os.path.join(target, name + ".wav"), x)


if __name__ == "__main__":
    main()
