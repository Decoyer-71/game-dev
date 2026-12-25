"""녹음 소리 묶음(Sonniss GDC 2026)에서 효과음을 잘라 만든다.

  python -I cut_sounds.py <wav 원본 폴더> <결과 폴더> [이름 ...]

원본은 커밋하지 않는다(refs/sound/gdc2026). 상업 사용 가능 · 출처 표기 불필요 · 소리 파일 자체의 재배포 금지.
이름이 곧 파일 이름이고, 뒤에 _2 _3 이 붙은 것은 같은 소리의 다른 벌이다.
⚠ 이 폴더의 make_sounds.py(수식 합성)를 다시 돌리면 같은 이름을 덮어쓴다.
⚠ 싸움 소리(hit · clang · finisher …)는 cut_battle.py 가 층으로 쌓아 다시 만든다. 이것을 통째로 다시 돌렸으면 그것도 다시 돌린다.
⚠ 고를 때 귀로 듣지 않았다. 파일 이름과 파형·스펙트럼만 보고 골랐다.
"""
import os
import re
import subprocess
import sys
import wave

import numpy as np
from scipy.signal import butter, fftconvolve, sosfilt

FFMPEG = "D:/Tools/ffmpeg/bin/ffmpeg.exe"
RATE = 44100

# ── 원본 ─────────────────────────────────────────────── 줄임말 → 파일 이름의 일부(묶음 안에서 하나뿐이어야 한다)
SOURCE = {
    "swing_hit": "SWSH_SWING IMPACTS Quick Heavy Weapon Swing To Thud",
    "metal_hit": "METLImpt_METAL SWING HIT Weapon Swing To Metallic",
    "scrape": "METLFric_SWING SCRAPE Swift Melee Weapon",
    "whip": "WEAPWhip_WHIP Snap Crack 05",
    "whoosh": "Woosh Sweep Slide Infographics Basic",
    "sweep": "Impact Cut Sweep",
    "rush": "WINDDsgn_Wind, Rush, Whoosh, Long x5 01",
    "punch": "FGHTImpt_4 x Punch, Body 02",
    "pat": "FOLYClth_SinglePats04",
    "sword": "WEAPSwrd_Sword Slide Cuts, Metallic, Impact CM4 2",
    "iron": "METLImpt_Metal Old File Impact Tap Against Tire Iron",
    "low_ring": "DSGNImpt_Metal Hit Thud Thump Low Ring Geofon 1",
    "downer": "DSGNBass_Bass Drop & Downer Slow 07",
    "fire_whoosh": "FIREWhsh_Whoosh Fire Deep Growl",
    "boom": "EffectiveTrailer_Booms_Vol2_075",
    "blast": "EXPLDsgn_Explosion Small Blast",
    "cloth_a": "FOLYClth_ClothMovement29",
    "cloth_b": "FOLYClth_ClothMovement24",
    "bag": "CLOTHFlp_Action Inventory Open Flip Cloth",
    "basket_pat": "FOLYMisc_WashingBasket_Pats&Movement43",
    "basket": "FOLYMisc_WashingBasket_Pats&Movement12",
    "books_fall": "PAPRMisc_Pile Of Antique Books Falling Over 8",
    "wood_heavy": "WOODImpt_Wooden Hit, Dark, Heavy Hit",
    "energy": "magic, energy flow, astonishment-001",
    "bells": "MAGMisc_Magic Christmas Bells 2",
    "tower": "04 Church Bells, Near Distance, In Church Tower",
    "kalimba": "UIMisc_Kalimba 3 Up",
    "coin": "Foley Coin Flip Single Fast",
    "keys": "VEHMech_Kawasaki Ninja ZX 10R Keys In Out 01",
    "pages": "PAPRMisc_Antique Books Flicking Through Pages 11",
    "slow_page": "PAPRMisc_Antique Books Slow Page Turns 6",
    "a4": "A4 Printing Paper Rattle Page Turn Tail",
    "piece": "GAMEBoard_Game Play Piece Action Organic Connect Dots",
    "stick": "WEAPBlnt_Spear And Stick Impact, Wooden MKH 2",
    "gravel": "FFG002",
    "pub_scouse": "CRWDWalla_Pub Walla Atmos, Restaurant, Liverpool",
    "pub_bar": "CRWDWalla_Pub Walla, Crowd, Bar",
    "bar_e": "SBbra_Bar E 001",
    "rummage": "Newspaper Static Foley Rummage",
    "lock": "OBJLug_Suitcase Being Locked, Antique Suitcase 1",
    "suitcase": "OBJLug_Suitcase Opening and Closing, Antique",
    "creak": "FOLYProp_Sitting Down, Creaky Seat, Squeaks 3",
    "meadow": "AMBSwmp_Meadow Pipits calling many Insects",
    "cricket": "AMBSubn_Ambience, Forest Crickets, Birds, Connecticut",
    "campfire": "24 Campfire, Dropping Fresh Pine Branches",
    "rain_heavy": "RAINInt_Heavy Rain on Window",
    "rain_square": "SBsna_City Block Square Storm 003",
    "crowd_spain": "CRWDWalla_Crowd, Walla, Dense Immersive Group",
    "crowd_nigeria": "NIG065",
    "crowd_ship": "AMBPubl_Cruise Ship Walla Distant",
    "lake": "WATRLap_Small Waves sloshing onto Rock Slabs",
    "shore": "WATRWave_Soft Waves Cliffs",
    "storm_eye": "WINDDsgn_EXT, Eye Of The Storm",
    "chimney": "WINDInt_ChimneyWind05",
    "slow_metal": "METLMisc_Metal, Slow Whoosh",
    "glass": "GLASMvmt_Whoosh Glass",
    "liquid": "WATRMisc_Water, Liquid Impact",
    "submerge": "WATRImpt_Impact Water Deep",
    "drag": "METLFric_Large Metal Box, Drag, Geofon",
    "moan": "DSGNTonl_Metal Scrape Low Tonal LFE 4",
}


def cut(source, start, length, gain=0, at=0.0, speed=1.0, low=0, high=0, fade=0.03, rise=0.001, hard=0):
    """원본 한 조각. 시각·길이는 원본의 초, gain 은 조각을 고르게 키운 뒤의 dB, at 은 놓을 자리(초).
    speed 1 보다 작으면 느리고 낮아진다. low/high 는 남길 주파수의 아래/위 끝, hard 는 튀는 알갱이를 누르는 dB."""
    return dict(locals())


# ── 짧은 소리 ─────────────────────────────────────────── 이름 → (최고 dBFS, 앞을 자르는 문턱 dB, 조각들)
SHOTS = {
    # 절초. 사람 목소리는 쓰지 않는다 — 칼이 울고, 숨이 멎고, 우레가 떨어진다
    "blade_song":    (-4, -34, [cut("sword", 4.335, 0.60, gain=-6, speed=1.25, hard=4, low=700, fade=0.3), cut("scrape", 0.52, 1.75, at=0.02, speed=0.95, low=1100, fade=1.1, rise=0.02),
                                cut("low_ring", 0.0, 1.8, gain=-9, speed=1.2, low=70, fade=1.0)]),
    "thunder":       (-1, -26, [cut("blast", 0.02, 1.2, speed=0.7, low=50, fade=0.6), cut("boom", 0.262, 2.6, gain=-1, low=40, fade=1.5),
                                cut("swing_hit", 30.186, 0.55, gain=-2, speed=0.7, low=50, fade=0.3), cut("low_ring", 0.0, 2.4, gain=-7, low=50, fade=1.4),
                                cut("rush", 0.60, 0.42, gain=-9, at=0.05, speed=0.45, low=100, fade=0.6, rise=0.02)]),
    # 결마다 다른 절초. 무거운 칼은 점점 커지며 다가와 땅을 부수고, 물길은 감기고, 거짓 칼은 유리처럼 깨지고, 빠른 칼은 칼집에 꽂힌 뒤에 벤다
    "heft":          (-5, -40, [cut("slow_metal", 0.0, 0.42, speed=0.62, low=60, fade=0.05, rise=0.25), cut("fire_whoosh", 0.35, 0.55, gain=-8, speed=0.8, low=60, high=2500, fade=0.05, rise=0.45)]),
    "quake":         (-1, -26, [cut("boom", 0.262, 2.0, low=35, fade=1.2), cut("swing_hit", 30.186, 0.55, gain=-1, speed=0.62, low=45, fade=0.3),
                                cut("punch", 0.278, 0.32, gain=-2, speed=0.75, low=60, fade=0.15), cut("books_fall", 0.886, 0.6, gain=-7, at=0.06, speed=0.7, low=60, fade=0.3)]),
    "stream":        (-5, -32, [cut("liquid", 0.05, 0.75, low=150, fade=0.4), cut("whoosh", 0.01, 0.20, gain=-6, speed=0.55, low=200, fade=0.1)]),
    "stream_2":      (-5, -32, [cut("liquid", 0.05, 0.75, speed=1.25, low=150, fade=0.35), cut("whip", 0.13, 0.31, gain=-8, speed=0.6, low=200, fade=0.15)]),
    "surge":         (-3, -32, [cut("submerge", 0.0, 1.9, low=60, fade=1.2), cut("liquid", 0.05, 0.9, gain=-2, speed=0.7, low=90, fade=0.5)]),
    "mirage":        (-7, -30, [cut("glass", 1.1, 1.1, low=500, fade=0.6, rise=0.05)]),
    "sheath":        (-5, -30, [cut("iron", 0.129, 0.18, speed=1.5, low=500, fade=0.08), cut("sword", 4.335, 0.5, gain=-9, speed=1.6, hard=4, low=1200, fade=0.35)]),
    # 휘두름. 때리는 소리가 붙은 녹음에서 맞기 직전까지만 쓴다
    "swish":         (-6, -30, [cut("metal_hit", 0.04, 0.312, speed=1.1, low=120, fade=0.07)]),
    "swish_2":       (-6, -30, [cut("whip", 0.13, 0.31, speed=0.95, low=120, fade=0.08)]),
    "swish_3":       (-6, -30, [cut("scrape", 0.0, 0.42, low=150, fade=0.16)]),
    "swish_quick":   (-7, -30, [cut("whoosh", 0.01, 0.20, low=150, fade=0.06)]),
    "swish_quick_2": (-7, -30, [cut("whip", 0.23, 0.205, speed=1.15, low=150, fade=0.06)]),
    "swish_quick_3": (-7, -30, [cut("scrape", 0.0, 0.30, speed=1.4, low=200, fade=0.10)]),
    "swish_heavy":   (-5, -30, [cut("metal_hit", 0.04, 0.312, speed=0.72, low=160, fade=0.09),
                                cut("rush", 0.60, 0.36, gain=-9, at=0.03, speed=0.9, fade=0.12, rise=0.05)]),
    "swish_heavy_2": (-5, -30, [cut("sweep", 0.45, 0.385, low=70, fade=0.07),
                                cut("whip", 0.13, 0.31, gain=-5, speed=0.72, low=80, fade=0.10)]),
    "swish_heavy_3": (-5, -30, [cut("scrape", 0.0, 0.42, speed=0.85, low=90, fade=0.18),
                                cut("swing_hit", 30.02, 0.165, gain=-5, speed=0.5, low=70, fade=0.06)]),
    # 맞음
    "hit":           (-3, -26, [cut("swing_hit", 42.200, 0.26, low=60, fade=0.12), cut("pat", 0.105, 0.12, gain=-9, low=200)]),
    "hit_2":         (-3, -26, [cut("swing_hit", 33.184, 0.26, low=60, fade=0.12), cut("pat", 0.105, 0.12, gain=-9, speed=1.12, low=200)]),
    "hit_3":         (-3, -26, [cut("swing_hit", 36.172, 0.26, low=60, fade=0.12), cut("pat", 0.105, 0.12, gain=-9, speed=0.9, low=200)]),
    "hit_heavy":     (-2, -26, [cut("punch", 0.278, 0.32, low=90, fade=0.15), cut("pat", 0.105, 0.14, gain=-5, speed=0.8, low=200, fade=0.06), cut("swing_hit", 30.186, 0.55, gain=-1, low=70, fade=0.3)]),
    "hit_heavy_2":   (-2, -26, [cut("punch", 2.280, 0.32, low=90, fade=0.15), cut("pat", 0.105, 0.14, gain=-5, speed=0.8, low=200, fade=0.06), cut("swing_hit", 39.205, 0.50, gain=-1, low=70, fade=0.3)]),
    "hit_heavy_3":   (-2, -26, [cut("punch", 3.278, 0.34, low=90, fade=0.15), cut("pat", 0.105, 0.14, gain=-5, speed=0.8, low=200, fade=0.06), cut("swing_hit", 45.188, 0.55, gain=-1, low=70, fade=0.3)]),
    # 쇠
    "clang":         (-3, -26, [cut("sword", 0.150, 0.75, hard=6, fade=0.3), cut("iron", 0.129, 0.30, gain=-5, fade=0.1),
                                cut("metal_hit", 0.357, 0.80, gain=-8, low=250, fade=0.5)]),
    "clang_2":       (-3, -26, [cut("sword", 4.335, 0.75, hard=6, fade=0.3), cut("iron", 0.129, 0.30, gain=-5, speed=1.12, fade=0.1),
                                cut("metal_hit", 0.357, 0.80, gain=-8, speed=1.1, low=250, fade=0.5)]),
    "clang_3":       (-3, -26, [cut("sword", 10.815, 0.80, hard=6, fade=0.3), cut("iron", 0.129, 0.30, gain=-5, speed=0.9, fade=0.1),
                                cut("metal_hit", 0.357, 0.80, gain=-8, speed=0.93, low=250, fade=0.5)]),
    # 받아치기 = 맑은 첫 부딪침 + 쇠의 몸 + 칼날이 길게 우는 꼬리(긁는 녹음의 끝자락을 키운 것)
    "parry":         (-2, -26, [cut("iron", 0.129, 0.32, speed=1.2, fade=0.12), cut("sword", 4.335, 0.60, gain=-3, speed=1.1, hard=4, fade=0.3),
                                cut("metal_hit", 0.357, 1.50, gain=-5, speed=1.15, low=180, fade=0.9),
                                cut("scrape", 0.52, 1.75, gain=-7, at=0.01, speed=1.3, low=900, fade=0.8, rise=0.004)]),
    # 노린 자세에 제 초식이 맞은 순간 = 살을 가르는 첫 타격 + 맑게 튀는 쇠 + 잘게 부서지는 유리빛
    "hit_true":      (-1, -26, [cut("swing_hit", 42.200, 0.26, low=70, fade=0.12), cut("iron", 0.129, 0.30, gain=-2, speed=1.7, low=900, fade=0.12),
                                cut("metal_hit", 0.357, 0.90, gain=-5, speed=1.55, low=700, fade=0.6), cut("glass", 1.1, 0.7, gain=-9, at=0.03, speed=1.25, low=1500, fade=0.45)]),
    "hit_true_2":    (-1, -26, [cut("swing_hit", 42.200, 0.26, speed=1.1, low=70, fade=0.12), cut("iron", 0.129, 0.30, gain=-2, speed=1.9, low=900, fade=0.12),
                                cut("metal_hit", 0.357, 0.90, gain=-5, speed=1.74, low=700, fade=0.6), cut("glass", 1.1, 0.7, gain=-9, at=0.03, speed=1.4, low=1500, fade=0.45)]),
    "crisis":        (-4, -30, [cut("downer", 0.0, 2.05, low=110, speed=1.15, fade=0.8),
                                cut("low_ring", 0.0, 2.6, gain=-4, speed=1.4, low=120, fade=1.2)]),
    "finisher":      (-1, -26, [cut("boom", 0.262, 1.7, gain=-3, low=60, fade=0.9), cut("blast", 0.02, 1.2, low=100, fade=0.6),
                                cut("fire_whoosh", 0.55, 1.4, low=250, fade=0.6, rise=0.02),
                                cut("rush", 0.60, 0.42, gain=-6, speed=0.6, fade=0.4, rise=0.01)]),
    # 몸놀림
    "dash":          (-5, -28, [cut("pat", 0.103, 0.14, low=90, fade=0.06), cut("gravel", 24.645, 0.16, gain=-5, high=7000, hard=10, fade=0.08),
                                cut("whip", 0.235, 0.20, gain=-6, at=0.02, low=200, fade=0.08)]),
    "dash_2":        (-5, -28, [cut("pat", 0.103, 0.14, speed=0.9, low=90, fade=0.06), cut("gravel", 26.125, 0.17, gain=-5, high=7000, hard=10, fade=0.08),
                                cut("whoosh", 0.02, 0.20, gain=-6, at=0.02, speed=0.9, low=200, fade=0.08)]),
    "dodge":         (-7, -26, [cut("cloth_a", 0.86, 0.38, low=120, high=9000, hard=6, fade=0.12), cut("whoosh", 0.01, 0.20, gain=-8, at=0.05, low=200, fade=0.08)]),
    "dodge_2":       (-7, -26, [cut("cloth_b", 1.43, 0.42, low=120, hard=10, fade=0.15), cut("whip", 0.23, 0.205, gain=-8, at=0.05, low=200, fade=0.08)]),
    "dodge_3":       (-7, -26, [cut("bag", 0.07, 0.36, low=120, hard=6, fade=0.1)]),
    "down":          (-3, -26, [cut("books_fall", 0.886, 0.24, gain=-4, low=50, fade=0.1), cut("basket_pat", 1.12, 0.40, at=0.13, hard=5, low=60, fade=0.15),
                                cut("swing_hit", 39.205, 0.50, gain=-2, at=0.16, low=45, high=1500, fade=0.3)]),
    "step":          (-9, -24, [cut("gravel", 22.750, 0.17, low=100, high=5000, hard=10, fade=0.08), cut("pat", 0.105, 0.12, gain=-6, low=70, high=900, fade=0.06)]),
    "step_2":        (-9, -24, [cut("gravel", 26.120, 0.17, low=100, high=5000, hard=12, fade=0.08), cut("pat", 0.105, 0.12, gain=-6, speed=1.1, low=70, high=900, fade=0.06)]),
    "step_3":        (-9, -24, [cut("gravel", 27.700, 0.17, low=100, high=5000, hard=12, fade=0.08), cut("pat", 0.105, 0.12, gain=-6, speed=0.92, low=70, high=900, fade=0.06)]),
    # 큰 돌 대전을 걷는 굽 소리. 마른 소리만 여기서 만들고 울림은 HALL 이 입힌다
    "step_hall":     (-4, -26, [cut("stick", 2.575, 0.16, speed=0.62, low=90, high=3200, fade=0.10), cut("pat", 0.105, 0.14, gain=-3, speed=0.50, low=45, high=500, fade=0.08),
                                cut("stick", 3.460, 0.13, gain=-11, at=0.105, speed=0.68, low=200, high=2600, fade=0.08)]),
    "step_hall_2":   (-4, -26, [cut("stick", 3.460, 0.16, speed=0.58, low=90, high=3200, fade=0.10), cut("pat", 0.105, 0.14, gain=-3, speed=0.46, low=45, high=500, fade=0.08),
                                cut("stick", 2.575, 0.13, gain=-11, at=0.105, speed=0.64, low=200, high=2600, fade=0.08)]),
    "step_hall_3":   (-4, -26, [cut("stick", 2.575, 0.16, speed=0.66, low=90, high=3200, fade=0.10), cut("pat", 0.105, 0.14, gain=-3, speed=0.53, low=45, high=500, fade=0.08),
                                cut("stick", 6.475, 0.13, gain=-11, at=0.105, speed=0.73, low=200, high=2600, fade=0.08)]),
    # 산만 한 돌문이 힘겹게 열린다 — 덜컥 물려 있다가, 한 번 밀리다 걸리고, 다시 밀려 끝까지 갈리며 열린 뒤 쿵 선다
    "stone_gate":    (-2, -36, [cut("swing_hit", 30.186, 0.5, gain=-5, speed=0.55, low=40, high=1500, fade=0.3),
                                cut("drag", 12.0, 0.80, gain=-3, at=0.10, speed=0.8, low=45, high=1400, hard=8, fade=0.10, rise=0.25),
                                cut("gravel", 22.70, 0.60, gain=-9, at=0.12, speed=0.55, low=220, high=2600, hard=14, fade=0.12, rise=0.2),
                                cut("swing_hit", 39.205, 0.4, gain=-9, at=1.12, speed=0.5, low=40, high=1200, fade=0.3),
                                cut("drag", 30.0, 1.75, gain=0, at=1.32, speed=0.72, low=45, high=1600, hard=8, fade=0.25, rise=0.35),
                                cut("gravel", 24.60, 1.25, gain=-6, at=1.36, speed=0.52, low=200, high=2800, hard=14, fade=0.3, rise=0.3),
                                cut("moan", 0.8, 1.9, gain=-5, at=1.30, speed=0.75, low=50, high=900, fade=0.5, rise=0.4),
                                cut("boom", 0.262, 1.5, gain=-3, at=3.62, low=38, fade=1.0)]),
    # 기운과 알림
    "heal":          (-7, -30, [cut("bells", 7.10, 1.7, gain=-7, high=9000, fade=0.9), cut("energy", 3.0, 1.9, low=250, fade=1.0, rise=0.25)]),
    "notice":        (-9, -26, [cut("kalimba", 0.0, 0.54, fade=0.15), cut("bells", 10.44, 1.1, gain=-13, at=0.12, high=11000, fade=0.7)]),
    "coin":          (-8, -26, [cut("coin", 0.05, 0.42, low=300, hard=5, fade=0.12), cut("coin", 0.17, 0.30, gain=-4, at=0.09, speed=1.18, low=300, hard=5, fade=0.12)]),
    "coin_2":        (-8, -26, [cut("keys", 0.0, 0.35, low=400, hard=6, fade=0.10), cut("coin", 0.15, 0.32, gain=-3, at=0.06, low=300, hard=5, fade=0.12)]),
    # 단추와 물건
    "page":          (-12, -24, [cut("pages", 0.30, 0.25, low=150, hard=8, fade=0.08)]),
    "page_2":        (-12, -24, [cut("a4", 0.08, 0.30, low=150, hard=8, fade=0.12)]),
    "page_3":        (-12, -24, [cut("slow_page", 0.75, 0.36, low=180, hard=8, fade=0.12)]),
    "cursor":        (-15, -26, [cut("piece", 0.004, 0.055, high=6000, fade=0.03)]),
    "confirm":       (-11, -26, [cut("stick", 2.575, 0.13, high=7000, fade=0.06), cut("stick", 3.460, 0.13, gain=-2, at=0.085, speed=1.12, high=7000, fade=0.06)]),
    "cancel":        (-13, -26, [cut("stick", 6.475, 0.17, speed=0.72, low=80, high=2500, fade=0.09)]),
    "pick":          (-9, -24, [cut("basket", 1.52, 0.36, low=250, high=9000, fade=0.12, rise=0.004), cut("rummage", 1.36, 0.22, gain=-3, at=0.05, low=300, high=7000, hard=8, fade=0.1)]),
    "pick_2":        (-9, -24, [cut("basket", 2.30, 0.17, low=250, high=9000, fade=0.06, rise=0.004), cut("rummage", 1.95, 0.35, gain=-1, at=0.08, low=300, high=7000, hard=8, fade=0.12)]),
    # 빗장이 풀리고, 경첩이 울고, 뚜껑이 젖혀진다
    "chest":         (-6, -26, [cut("lock", 0.300, 0.22, gain=-2, low=80, hard=5, fade=0.08), cut("creak", 2.09, 0.56, gain=-9, at=0.20, speed=0.8, low=200, high=5000, fade=0.12, rise=0.03),
                                cut("suitcase", 1.39, 0.42, gain=0, at=0.68, low=60, hard=4, fade=0.18)]),
}


# ── 울림을 입히는 소리 ──────────────────────────────── 이름 → (마른 소리에 견준 울림 dB, 잦아드는 데 걸리는 초)
HALL = {"stone_gate": (-6, 1.8), "step_hall": (-1, 2.6), "step_hall_2": (-1, 2.6), "step_hall_3": (-1, 2.6)}

def bed(source, start, gain=0, low=0, high=0, far=0.0, hard=0):
    """바탕 소리 한 겹. far 는 먼 데서 들리듯 울려 번지게 하는 비율(0~1)."""
    return dict(locals())


# ── 되풀이되는 바탕 소리 ──────────────────────────────── 이름 → (평균 LUFS, 길이 초, 겹들)
BEDS = {
    "wind":  (-30, 26, [bed("meadow", 24, low=90)]),
    "night": (-31, 26, [bed("cricket", 14, high=8000), bed("campfire", 44, gain=-3, low=130, hard=10)]),
    "rain":  (-28, 25, [bed("rain_heavy", 1.5, high=9000, hard=10), bed("rain_square", 88, gain=-3, low=700, hard=10)]),
    "town":  (-32, 28, [bed("crowd_ship", 20, low=200, high=1800, far=0.4), bed("crowd_spain", 33, gain=-3, low=200, high=1500, far=0.75),
                        bed("crowd_nigeria", 55, gain=-5, low=200, high=1300, far=0.85)]),
    "inn":   (-31, 28, [bed("pub_scouse", 30, low=160, high=950, far=0.55), bed("pub_bar", 40, gain=-3, low=160, high=800, far=0.75),
                        bed("bar_e", 120, gain=-9, low=1400, high=5200, far=0.35)]),          # 말소리는 알아들을 수 없게 웅성거림만, 그릇 부딪는 소리는 위쪽만 얹는다
    "river": (-31, 28, [bed("lake", 24, low=120, hard=14), bed("shore", 88, gain=-5, low=250)]),
    "crow":  (-30, 28, [bed("storm_eye", 40, low=80, high=2500), bed("chimney", 22, gain=-3, low=70)]),
}
CROSS = 3.5  # 바탕 소리의 앞뒤를 겹쳐 섞는 길이(초)


def find_sources(folder):
    files = [os.path.join(d, f) for d, _, names in os.walk(folder) for f in names if f.lower().endswith(".wav")]
    found = {}
    for key, part in SOURCE.items():
        hits = [f for f in files if part in os.path.basename(f)]
        if len(hits) != 1:
            sys.exit("원본이 하나로 정해지지 않는다: %s (%d개)" % (part, len(hits)))
        found[key] = hits[0]
    return found


def read(path, start, length, channels):
    done = subprocess.run([FFMPEG, "-v", "error", "-ss", "%.5f" % start, "-t", "%.5f" % length, "-i", path,
                           "-af", "aresample=%d" % RATE] + (["-ac", "1"] if channels == 1 else []) + ["-f", "wav", "-c:a", "pcm_f32le", "-"],
                          capture_output=True, check=True)
    raw = done.stdout
    count = int.from_bytes(raw[22:24], "little")
    data = np.frombuffer(raw[raw.index(b"data") + 8:], dtype="<f4")
    data = data[:len(data) // count * count].reshape(-1, count).astype(float)
    if channels == 1:
        return data[:, 0]
    # 네 갈래(서라운드) 녹음은 앞의 두 갈래만 쓴다
    return data[:, :2] if count > 1 else np.repeat(data, 2, axis=1)


def band(x, low, high):
    if low:
        x = sosfilt(butter(2, low, "high", fs=RATE, output="sos"), x, axis=0)
    if high:
        x = sosfilt(butter(2, high, "low", fs=RATE, output="sos"), x, axis=0)
    return x


def level(db):
    return 10 ** (db / 20)


def squash(x, db):
    """튀는 알갱이만 눌러 나머지를 끌어올린다."""
    x = x / np.abs(x).max()
    return np.tanh(x * level(db)) if db else x


def ramp(x, rise, fade):
    a, b = min(len(x), max(2, int(rise * RATE))), min(len(x), max(2, int(fade * RATE)))
    x[:a] *= 0.5 - 0.5 * np.cos(np.linspace(0, np.pi, a))
    x[-b:] *= 0.5 + 0.5 * np.cos(np.linspace(0, np.pi, b))
    return x


def make_shot(files, peak, gate, layers):
    parts = []
    for c in layers:
        lead = 0.02 if c["start"] >= 0.02 else c["start"]  # 거르개의 첫 튐이 소리에 들지 않게 조금 앞부터 읽는다
        x = band(read(files[c["source"]], c["start"] - lead, c["length"] + lead, 1), c["low"], c["high"])[int(lead * RATE):]
        x = squash(x, c["hard"])
        if c["speed"] != 1:
            spots = np.arange(0, len(x) - 1, c["speed"])
            if c["speed"] > 1:
                x = sosfilt(butter(4, 0.45 * RATE / c["speed"], "low", fs=RATE, output="sos"), x)
            x = np.interp(spots, np.arange(len(x)), x)
        x = ramp(x, c["rise"], c["fade"])
        parts.append((int(c["at"] * RATE), x / np.abs(x).max() * level(c["gain"])))
    total = np.zeros(max(at + len(x) for at, x in parts))
    for at, x in parts:
        total[at:at + len(x)] += x
    total /= np.abs(total).max()
    first = np.argmax(np.abs(total) > level(gate))
    total = total[max(0, first - int(0.002 * RATE)):]
    last = len(total) - np.argmax(np.abs(total[::-1]) > level(-56))
    total = ramp(total[:last].copy(), 0.001, 0.015)
    return total / np.abs(total).max() * level(peak)


def in_hall(x, wet, long):
    """높은 돌 천장의 울림을 입힌다. 벽과 천장에서 되돌아오는 메아리 몇 번이 먼저 오고, 높은 소리부터 먼저 잦아든다."""
    rng = np.random.default_rng(11)
    t = np.arange(int(long * 1.15 * RATE)) / RATE
    room = np.zeros(len(t))
    for low, high, life in ((90, 500, 1.0), (500, 1600, 0.8), (1600, 5000, 0.42)):
        room += band(rng.standard_normal(len(t)), low, high) * np.exp(-6.9 * t / (long * life))
    room *= np.clip((t - 0.028) / 0.05, 0, 1)
    room /= np.sqrt((room ** 2).sum())
    for at, much in ((0.031, 0.30), (0.047, 0.22), (0.073, 0.24), (0.108, 0.15), (0.151, 0.11)):
        room[int(at * RATE)] += much
    tail = fftconvolve(x, room)
    dry = np.zeros(len(tail))
    dry[:len(x)] = x
    peak = np.abs(x).max()
    total = dry + tail / np.abs(tail).max() * peak * level(wet - 3)
    return ramp(total / np.abs(total).max() * peak, 0.001, 0.3)

def make_bed(files, seconds, layers, target):
    size, over = int(seconds * RATE), int(CROSS * RATE)
    rng = np.random.default_rng(3)
    total = np.zeros((size + over, 2))
    for c in layers:
        lead = 1.0  # 울림이 고르게 차오른 뒤부터 쓴다
        x = band(read(files[c["source"]], c["start"] - lead, seconds + CROSS + lead + 0.1, 2), c["low"], c["high"])
        if c["far"]:
            t = np.arange(int(1.1 * RATE)) / RATE
            wet = np.stack([fftconvolve(x[:, i], rng.standard_normal(len(t)) * np.exp(-t * 4.5))[:len(x)] for i in (0, 1)], 1)
            x = x * (1 - c["far"]) / x.std() + wet * c["far"] / wet.std()
        x = x[int(lead * RATE):][:size + over]
        if len(x) < size + over:
            sys.exit("원본이 짧다: " + c["source"])
        if c["hard"]:
            top = np.percentile(np.abs(x), 99.5) * level(12 - c["hard"])
            x = np.tanh(x / top) * top
        total += x / x.std() * level(c["gain"])
    # 끝 뒤에 이어지는 부분을 머리에 겹친다. 마지막 표본 다음이 첫 표본이 되므로 이음매가 없다
    mix = np.linspace(0, np.pi / 2, over)[:, None]
    looped = total[:size].copy()
    looped[:over] = total[:over] * np.sin(mix) + total[size:] * np.cos(mix)
    looped *= 0.05 / looped.std()
    looped *= level(target - loudness(looped))
    room = level(-3)
    return np.where(np.abs(looped) > room * 0.7, np.sign(looped) * (room * 0.7 + room * 0.3 * np.tanh((np.abs(looped) - room * 0.7) / (room * 0.3))), looped)


def loudness(x):
    done = subprocess.run([FFMPEG, "-hide_banner", "-f", "f32le", "-ar", str(RATE), "-ac", "2", "-i", "-", "-af", "ebur128", "-f", "null", "-"],
                          input=x.astype("<f4").tobytes(), capture_output=True)
    return float(re.findall(r"I:\s+(-?[\d.]+) LUFS", done.stderr.decode("utf-8", "replace"))[-1])


def write(path, x):
    with wave.open(path, "wb") as out:
        out.setnchannels(1 if x.ndim == 1 else 2)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes((np.clip(x, -1, 1) * 32767).round().astype("<i2").tobytes())


def main():
    folder, target, wanted = sys.argv[1], sys.argv[2], sys.argv[3:]
    files = find_sources(folder)
    for name, (peak, gate, layers) in SHOTS.items():
        if not wanted or name in wanted:
            shot = make_shot(files, peak, gate, layers)
            write(os.path.join(target, name + ".wav"), in_hall(shot, *HALL[name]) if name in HALL else shot)
    for name, (loud, seconds, layers) in BEDS.items():
        if not wanted or name in wanted:
            write(os.path.join(target, name + ".wav"), make_bed(files, seconds, layers, loud))


if __name__ == "__main__":
    main()
