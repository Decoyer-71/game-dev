"""동료 스물두 사람의 걸음과 살림을 굽는다. 다시 돌려도 같은 결과다.

  python AgentScripts/dots/bake_mates.py [모습…]      (projects/Jianghu 에서. 안 적으면 원본이 있는 사람 모두)

원본은 ArtDrafts/raw/crew/<모습>/ — GPT 가 초록 바탕에 그린 네 장이다. train.png 만 세 줄이고 나머지는 두 줄이다.
  way.png   앞으로 걸어옴 여섯 · 뒤로 걸어감 여섯                → Dots/Way/<모습>.png
  dash.png  옆으로 달림 여섯 · 이야기 몸짓 여섯                  → Dots/Run/<모습>.png(첫 줄) · Dots/Talk/<모습>.png(이미 있으면 그대로 둔다)
  train.png 앞으로 달려옴 여섯 · 뒤로 달려감 여섯 · 가부좌 둘     → Dots/Run/<모습>.png(둘째 · 셋째 줄) · Dots/Lotus/<모습>.png(두 손을 아랫배에 모은 첫 장만)
  rest.png  누워 잠 두 장 · 앉아 먹음 네 장                      → Rest/nap_<모습>.png · Dots/Eat/<모습>.png

키는 싸움 시트의 선 몸(창끝을 뺀)에서 잰다. 한 그림의 두 줄은 같은 크기로 그려져 있으므로 선 사람 하나로 잰 배율을 함께 쓴다.
"""
import glob
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bake_crew as bc
import bake_people as bp
import pack_dots as pd

NAP_WIDE, NAP_TALL, BED_WIDE = 172, 84, 208
OWN_TALK = ("하연", "원정", "청류", "서리", "곰치", "여울")          # 이야기 몸짓을 먼저 그려 둔 사람

LOUD = ("단목비",)          # 붉은 우산이 평균을 붉게 만든다. 우산을 내려놓은 그림은 우산을 든 몸과 견주지 않는다


def halves(picture):
    """두 줄 사이의 빈 띠에서 가른다."""
    empty = ~(picture[..., 3] > 127).any(1)
    middle = picture.shape[0] // 2
    rows = np.where(empty)[0]
    cut = rows[np.argmin(abs(rows - middle))]
    if abs(cut - middle) > middle * 0.4:
        raise SystemExit("두 줄 사이가 붙었다")
    return picture[:cut], picture[cut:]


def thirds(picture):
    """세 줄. 가장 빈 두 자리에서 가른다."""
    filled = (picture[..., 3] > 127).any(1)
    edges = np.flatnonzero(np.diff(np.pad(filled.astype(np.int8), 1)))
    lines = [(a, b) for a, b in zip(edges[::2], edges[1::2]) if b - a > picture.shape[0] * 0.08]
    if len(lines) != 3:
        raise SystemExit("세 줄로 갈리지 않는다: %d" % len(lines))
    return [picture[max(0, a - 2):b + 2] for a, b in lines]


def standing(look):
    cell = pd.load(bp.DOTS + look + ".png")[5 * pd.CELL_H:6 * pd.CELL_H, :pd.CELL_W]
    return bc.body(cell, 98)


def average(sheet):
    """외곽선과 흰 칸을 뺀 몸의 평균 색."""
    body = sheet[sheet[..., 3] > 127][:, :3].astype(float)
    light = body.mean(1)
    return body[(light > 45) & (light < 225)].mean(0)


def lit(sheet, gain):
    out = sheet.copy()
    out[..., :3] = np.clip(sheet[..., :3] * gain, 0, 255).round().astype("uint8")
    return out


def light_of(sheet, look):
    """그림마다 조금씩 노랗게 · 푸르게 나온 빛을 싸움 시트의 빛에 맞춘다. 맞추지 않으면 돌아설 때 옷 색이 바뀐다."""
    stand = pd.load(bp.DOTS + look + ".png")[5 * pd.CELL_H:7 * pd.CELL_H]
    return np.clip(average(stand) / average(sheet), 0.78, 1.28)


def toned(sheet, look):
    return lit(sheet, light_of(sheet, look))


def fit(picture, count, ruler, want):
    """ruler 번째 사람의 몸이 want 도트가 되는 배율."""
    return want / float(bc.body(pd.split(picture, count, 0.1)[ruler], want))


def nap(picture, look, gain):
    cuts = [pd.trim(cut) for cut in pd.split(picture, 2)]
    scale = (NAP_WIDE - 4) / float(max(cut.shape[1] for cut in cuts))
    out = np.zeros((NAP_TALL, NAP_WIDE * 2, 4), "uint8")
    for i, cut in enumerate(cuts):
        piece = pd.regrid(cut, scale, 40)[-NAP_TALL:]
        out[NAP_TALL - piece.shape[0]:, i * NAP_WIDE + 2:i * NAP_WIDE + 2 + piece.shape[1]] = piece
    bp.keep(lit(out, gain), "Assets/Resources/Rest/nap_" + look + ".png", False)


def bake(look):
    folder, stand = bc.CREW + look + "/", standing(look)
    if os.path.exists(folder + "way.png"):
        front, back = halves(bp.drawn(folder + "way.png"))
        lines = [bp.row(line, 6, lambda _: fit(line, 6, 1, stand)) for line in (front, back)]
        bp.keep(toned(np.concatenate(lines), look), bp.DOTS + "Way/" + look + ".png")
    if os.path.exists(folder + "dash.png"):
        dash, talk = halves(bp.drawn(folder + "dash.png"))
        scale = fit(talk, 6, 2, stand)
        lines = [toned(bp.row(dash, 6, lambda _: scale), look)]
        if os.path.exists(folder + "train.png"):
            front, back, lotus = thirds(bp.drawn(folder + "train.png"))
            ran = [bp.row(line, 6, lambda _: fit(line, 6, 0, stand * 0.98)) for line in (front, back)]          # 디딘 첫 장이 자다. 뜬 장은 그만큼 바닥에서 떨어진다
            lines += [toned(line, look) for line in ran]
            much = fit(front, 6, 0, stand * 0.98)
            sat = bp.row(lotus, 2, lambda _: much)[:, :pd.CELL_W]
            bp.keep(lit(sat, 1.0 if look in LOUD else light_of(sat, look)), bp.DOTS + "Lotus/" + look + ".png", False)
        bp.keep(np.concatenate(lines), bp.DOTS + "Run/" + look + ".png")
        if look not in OWN_TALK:
            told = bp.row(talk, 6, lambda _: scale)
            bp.keep(told if look in LOUD else toned(told, look), bp.DOTS + "Talk/" + look + ".png")
    if os.path.exists(folder + "rest.png"):
        lying, eating = halves(bp.drawn(folder + "rest.png"))
        seated = bc.body(pd.load(bp.DOTS + "Talk/" + look + ".png")[:, :pd.CELL_W], stand * 0.85)
        meal = bp.row(eating, 4, lambda _: fit(eating, 4, 0, seated))
        gain = 1.0 if look in LOUD else light_of(meal, look)
        bp.keep(lit(meal, gain), bp.DOTS + "Eat/" + look + ".png")
        nap(lying, look, gain)          # 이불은 옷 색이 아니므로 같은 그림의 먹는 몸에서 잰 빛을 쓴다


def bedding():
    """잠자는 화면의 앞쪽 바닥에 까는 자리 — 위가 객잔의 솜 요, 아래가 노숙의 짚자리."""
    path = bc.CREW + "bedding.png"
    if os.path.exists(path):
        sheet = np.array(Image.open(path).convert("RGBA"))
        red, green, blue = (sheet[..., i].astype(int) for i in range(3))
        sheet[(np.minimum(red, blue) - green > 70)] = 0          # 자홍 바탕
        for name, line in zip(("room", "camp"), halves(sheet)):
            piece = pd.trim(line)
            piece = pd.regrid(piece, BED_WIDE / float(piece.shape[1]), 40)
            if name == "room":          # 초록이 너무 짙다. 바랜 무명으로 죽인다
                grey = piece[..., :3].mean(2, keepdims=True) * np.array([1.0, 0.96, 0.86])
                piece[..., :3] = (piece[..., :3] * 0.35 + grey * 0.65).astype("uint8")
            bp.keep(piece, "Assets/Resources/Rest/bed_" + name + ".png", False)


if __name__ == "__main__":
    for each in sys.argv[1:] or sorted(os.path.basename(os.path.dirname(p)) for p in glob.glob(bc.CREW + "*/way.png")):
        bake(each)
        print("구움", each)
    bedding()
