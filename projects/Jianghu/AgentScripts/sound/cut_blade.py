"""장검의 한 칼(은휴의 절초)이 내는 소리. 층을 쌓는 법은 cut_battle.py 와 같고, 여기서는 바람에 「지나감」을 더한다.

  python -I cut_blade.py <wav 원본 폴더> <결과 폴더> [이름 ...]

칼바람은 칼끝이 빠를수록 높고 크다. 그래서 바람 층마다 높이의 길(Hz)과 크기의 길을 적는다 — 느리게 시작해 가장 빠른 곳에서 솟고, 멎으면 가라앉는다.
이 연출은 조용한 가운데 소리 하나씩만 들린다(2026-12-25 사용자: 핵심은 소리). 그래서 앞을 때려 세우지 않고 작은 소리는 작게 둔다.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np

import cut_battle as battle
import cut_sounds as base

RATE = base.RATE
base.SOURCE.update({"latch": "MECHLtch_Click Deep Mechanism Latch", "stick": "WEAPBlnt_Spear And Stick Impact", "lock": "METLMvmt_  Tinkering Antique Lock"})
cut = battle.cut


def path(points, n):
    """[(초의 몫 0~1, 값) ...] 을 부드럽게 잇는다."""
    at, value = zip(*points)
    return np.interp(np.linspace(0, 1, n), at, value)


def glide(x, seconds, tone, loud, width=0.75, seed=0):
    """바람 x 를 seconds 로 늘여 깔고, 높이가 tone 을 · 크기가 loud 를 따라가게 한다. width 는 소리 띠의 너비(옥타브)."""
    n, size, hop = int(seconds * RATE), 1024, 128
    rng = np.random.default_rng(seed)
    x = x / (np.sqrt(np.mean(x ** 2)) + 1e-9)
    total, weight, window = np.zeros(n + size), np.zeros(n + size), np.hanning(size)
    freq = np.fft.rfftfreq(size, 1 / RATE)
    steps = range(0, n, hop)
    heights, louds = path(tone, len(steps)), path(loud, len(steps))
    for i, at in enumerate(steps):
        take = rng.integers(0, len(x) - size)                         # 녹음의 아무 자리나 겹쳐 깔아 길이를 만든다. 결은 녹음의 것이다
        far = np.log2(np.maximum(freq, 20) / heights[i])
        band = np.exp(-0.5 * (far / np.where(far > 0, width * 1.3, width)) ** 2)
        total[at:at + size] += np.fft.irfft(np.fft.rfft(x[take:take + size] * window) * band) * window * louds[i]
        weight[at:at + size] += window ** 2
    return (total / np.maximum(weight, 0.3))[:n]


def air(files, source, start, length, seconds, tone, loud, gain=0, at=0.0, width=0.75, pan=(0, 0), seed=0):
    x = glide(base.read(files[source], start, length, 1), seconds, tone, loud, width, seed)
    x = x / np.abs(x).max() * base.level(gain)
    side = path([(0, pan[0]), (1, pan[1])], len(x)) * 0.55              # 왼쪽 -1 에서 오른쪽 1 로 지나간다
    return int(at * RATE), np.stack([x * (1 - side), x * (1 + side)], 1)


def shot(files, layers):
    return [battle.shape(c, files) for c in layers]


def draw(f):
    """발검 — 쇠가 칼집 입을 스치며 밝아지는 짧은 스릉."""
    return shot(f, [cut("latch", 0.010, 0.05, gain=-9, speed=1.3, low=500, fade=0.03),
                    cut("scrape", 0.02, 0.145, gain=-1, at=0.01, speed=0.72, low=1500, fade=0.03, rise=0.09, wide=0.4),
                    cut("sword", 4.42, 0.24, gain=-6, at=0.03, speed=1.35, low=1200, fade=0.10, rise=0.04)])


def sweep(f):
    """크게 베어 올림 — 낮게 시작해 적을 지날 때 가장 높고 크고, 머리 위에서 멎으며 가라앉는다. 멎은 날이 가늘게 운다."""
    return [air(f, "rush", 0.08, 0.90, 0.62, [(0, 260), (0.22, 1500), (0.36, 2100), (0.55, 900), (1, 260)], [(0, 0.0), (0.12, 0.45), (0.28, 1.0), (0.42, 0.62), (0.7, 0.16), (1, 0)], pan=(0.7, -0.6), seed=1),
            air(f, "whoosh", 0.05, 0.40, 0.44, [(0, 160), (0.3, 520), (1, 140)], [(0, 0), (0.3, 1.0), (0.6, 0.4), (1, 0)], gain=-2, seed=2),
            air(f, "rush", 0.55, 0.45, 0.30, [(0, 2500), (0.45, 6200), (1, 3000)], [(0, 0), (0.45, 1.0), (1, 0)], gain=-11, at=0.05, width=0.5, pan=(0.6, -0.5), seed=3)] + \
        shot(f, [cut("scrape", 0.55, 1.5, gain=-22, at=0.20, low=1800, high=9000, fade=1.2, rise=0.12, wide=0.8)])


def lower(f):
    """힘을 뺀 칼이 내려온다 — 숨 한 번."""
    return [air(f, "rush", 0.10, 0.85, 0.78, [(0, 260), (0.45, 620), (1, 240)], [(0, 0), (0.4, 1.0), (0.7, 0.5), (1, 0)], width=0.9, pan=(-0.4, 0.4), seed=4)]


def whirl(f):
    """칼을 휙 돌려 쥔다 — 짧고 가볍고 높다."""
    return [air(f, "rush", 0.08, 0.90, 0.24, [(0, 700), (0.4, 2900), (1, 900)], [(0, 0), (0.38, 1.0), (0.65, 0.35), (1, 0)], width=0.6, pan=(0.5, -0.6), seed=5),
            air(f, "whoosh", 0.05, 0.40, 0.20, [(0, 300), (0.4, 900), (1, 300)], [(0, 0), (0.4, 1.0), (1, 0)], gain=-7, seed=6)]


def slide(f, tone=1.18, ring=-2, rasp=-7, length=0.60):
    """스르릉 — 실제 칼이 미끄러진 녹음을 자르지 않고 한 번에 쓴다. 스(쇠의 결) · 르(잘게 떠는 결) · 릉(날의 맑은 울림).
    ⛔ 녹음을 잘게 갈아 길게 늘이지 않는다. 「쮜아악」 하고 긁는 소리가 된다(2026-12-25 사용자가 돌려보냈다)."""
    n = int(length * RATE)
    t = np.arange(n) / RATE
    layers = []
    grain = battle.shape(cut("sword", 4.440, 0.26, speed=0.26 / length * 1.15, low=700, high=5200, fade=0.06, rise=0.03), files=f)[1].mean(1)[:n]
    grain = np.pad(grain, (0, n - len(grain)))
    roll = 1 - 0.55 * np.clip(1 - np.abs(t / length - 0.42) / 0.38, 0, 1) * (0.5 + 0.5 * np.cos(2 * np.pi * 21 * t))      # 가운데에서만 떤다
    layers.append(grain / np.abs(grain).max() * roll * path([(0, 0), (0.12, 0.7), (0.5, 1), (0.8, 0.55), (1, 0.2)], n) * base.level(rasp))
    bell = battle.shape(cut("scrape", 0.60, 1.5, speed=tone, low=1000, high=8000, fade=0.4, rise=0.002), files=f)[1].mean(1)[:n]
    flat = np.sqrt(np.convolve(bell ** 2, np.ones(2400) / 2400, "same")) + 1e-6
    bell = bell / flat                                                                                                      # 사그라지는 것을 펴서, 들어갈수록 차오르게 다시 그린다
    layers.append(bell / np.abs(bell).max() * path([(0, 0), (0.25, 0.15), (0.72, 1), (0.93, 0.8), (1, 0)], n) * base.level(ring))
    x = sum(layers)
    side = path([(0, 0.3), (1, -0.1)], n) * 0.5
    return [(0, np.stack([x * (1 - side), x * (1 + side)], 1))]


def sheathe():
    """사용자가 고른 납검(higgsfield mirelo_text_to_sfx_2, 2026-12-25, 네 벌 가운데 3번). 한 번에 길게 들어가고 끝에 착까지 난다.
    조금 느리게 틀고(0.85) 밑에 깔린 웅 소리를 걷는다. (소리, 미끄러짐의 시작 · 끝, 코등이가 닿는 순간)"""
    speed = 0.85
    x = base.band(base.read(os.path.join(os.path.dirname(os.path.abspath(__file__)), "made", "sheathe.wav"), 0, 2.5, 1), 180, 0)
    x = base.band(x, 180, 0)
    n = int(len(x) / speed)
    return np.interp(np.arange(n) * speed, np.arange(len(x)), x), 0.52 / speed, 1.42 / speed, 1.541 / speed


def slide_long(f):
    """길게 넣는 소리. ⛔ 짧은 녹음 여럿을 겹쳐 잇지 않는다 — 같은 음이 떨려 기계처럼 들린다(2026-12-25 사용자가 돌려보냈다)."""
    x, start, end, shut = sheathe()
    t = np.arange(len(x)) / RATE
    body = x[int(start * RATE):int(end * RATE)]
    loud = base.level(-25) / np.sqrt(np.mean(body ** 2))
    x = x * np.interp(t, [start - 0.05, start + 0.08, end - 0.05, shut - 0.05, shut - 0.01], [0, loud, loud, loud * 0.35, 0])
    x = x[int((start - 0.06) * RATE):int(shut * RATE)]
    return [(0, np.stack([x, x], 1))]


def click(f, wood=0, steel=-4, tail=-17, tone=1.0):
    """착 — 코등이가 칼집 입에 앉는다. 나무의 짧은 몸통과 쇠의 짧은 끝이 거의 한꺼번에 나고 바로 죽는다."""
    x, _, _, shut = sheathe()
    x = x[int((shut - 0.012) * RATE):int((shut + 0.35) * RATE)]
    x = x / np.abs(x).max() * path([(0, 0), (0.03, 1), (0.5, 0.8), (1, 0)], len(x)) * base.level(-7)          # 고른 납검에 딸린 착을 옅게 겹친다
    return [(0, np.stack([x, x], 1))] + shot(f, [cut("stick", 2.000, 0.07, gain=wood, speed=0.92 * tone, low=220, high=4500, fade=0.05), cut("lock", 3.312, 0.05, gain=steel, at=0.002, speed=1.15 * tone, low=900, fade=0.035),
                    cut("iron", 0.129, 0.05, gain=steel - 3, at=0.006, speed=1.5 * tone, low=2500, fade=0.04), cut("scrape", 0.75, 0.5, gain=tail, at=0.004, speed=tone, low=1200, high=8000, fade=0.4)])


# 이름 → (가장 큰 100ms 의 크기 dBFS, 층). 한 칼이 가장 크고, 딸깍은 작아도 또렷하고, 내리는 숨이 가장 작다
SHOTS = {"blade_draw": (-18.0, draw), "blade_sweep": (-12.0, sweep), "blade_lower": (-27.0, lower), "blade_whirl": (-20.5, whirl), "blade_slide": (-20.0, slide), "blade_slide_long": (-21.8, slide_long), "blade_click": (-17.0, click)}


def main():
    folder, target, wanted = sys.argv[1], sys.argv[2], sys.argv[3:]
    files = base.find_sources(folder)
    for name, (loud, build) in SHOTS.items():
        if wanted and name not in wanted:
            continue
        parts = build(files)
        total = np.zeros((max(at + len(x) for at, x in parts), 2))
        for at, x in parts:
            total[at:at + len(x)] += x
        total[-220:] *= np.linspace(1, 0, 220)[:, None]
        base.write(os.path.join(target, name + ".wav"), battle.limit(total, loud))


if __name__ == "__main__":
    main()
