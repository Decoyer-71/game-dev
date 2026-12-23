"""이기고 진 순간의 소리를 만든다. 원본 녹음을 쓰지 않는 합성음이라 저작권이 걸리지 않는다.

  python -I make_results.py <결과 폴더>        → win.wav · lose.wav

이김: 북이 둥 - 둥 - 쿵, 마지막 북(STAMP 초)에 징과 가야금 같은 뜯는 줄이 오음계로 치솟는다.
짐:   낮은 징 하나, 드문 북 둘, 오음계를 내려오는 줄 세 음.
"""
import os
import sys
import wave

import numpy as np
from scipy.signal import butter, fftconvolve, sosfilt

RATE = 44100
STAMP = 0.72                       # BattleScreen.StampAt 과 같아야 한다
rng = np.random.default_rng(7)


def low(x, hz):
    return sosfilt(butter(2, hz, "low", fs=RATE, output="sos"), x)


def drum(seconds, start, end, weight=1.0):
    """큰북 - 가죽이 처지며 음이 내려가고, 채가 닿는 순간의 탁음이 앞에 붙는다."""
    t = np.arange(int(seconds * RATE)) / RATE
    pitch = end + (start - end) * np.exp(-t * 16)
    skin = np.sin(2 * np.pi * np.cumsum(pitch) / RATE) * np.exp(-t * 5.2)
    over = 0.35 * np.sin(2 * np.pi * np.cumsum(pitch * 1.59) / RATE) * np.exp(-t * 11)
    stick = low(rng.standard_normal(len(t)), 1900) * np.exp(-t * 70) * 0.9
    return np.tanh((skin + over + stick) * 1.5 * weight)


def gong(seconds, base, bright, fade):
    """징 - 배음이 어긋나 있고 높은 배음은 조금 늦게 피었다가 먼저 진다."""
    t = np.arange(int(seconds * RATE)) / RATE
    out = np.zeros(len(t))
    for i, ratio in enumerate((1.0, 1.483, 1.932, 2.546, 2.630, 3.418, 4.215, 5.02, 6.37)):
        swell = 1 - np.exp(-t * (30 / (1 + i * 0.8)))
        out += bright ** i * swell * np.sin(2 * np.pi * base * ratio * t * (1 + 0.0006 * np.sin(2 * np.pi * 3.1 * t)) + i) * np.exp(-t * fade * (1 + i * 0.32))
    return out / np.abs(out).max()


def pluck(hz, seconds, damp=0.9965):
    """뜯는 줄(Karplus-Strong). 끝을 살짝 눌러 떤다."""
    n = int(seconds * RATE)
    size = int(RATE / hz)
    ring = low(rng.uniform(-1, 1, size), 5200)
    out = np.empty(n)
    for i in range(n):
        out[i] = ring[i % size]
        ring[i % size] = damp * 0.5 * (ring[i % size] + ring[(i + 1) % size])
    t = np.arange(n) / RATE
    bend = np.interp(t + 0.0007 * np.sin(2 * np.pi * 5.5 * t) * np.clip(t * 3, 0, 1), t, out)
    return bend / np.abs(bend).max()


def put(track, sound, at, gain):
    start = int(at * RATE)
    end = min(len(track), start + len(sound))
    track[start:end] += sound[:end - start] * gain


def hall(x, seconds, amount):
    t = np.arange(int(seconds * RATE)) / RATE
    tail = low(rng.standard_normal(len(t)), 3400) * np.exp(-t * 5.0 / seconds)
    wet = fftconvolve(x, tail)[:len(x)]
    return x + amount * wet / np.abs(wet).max() * np.abs(x).max()


def save(folder, name, x):
    fade = int(0.35 * RATE)
    x[-fade:] *= np.linspace(1, 0, fade)
    x = np.tanh(x / np.abs(x).max() * 1.25)
    data = (x / np.abs(x).max() * 0.92 * 32767).astype("<i2")
    with wave.open(os.path.join(folder, name + ".wav"), "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(data.tobytes())
    print(name, round(len(x) / RATE, 2))


def note(step, root=293.66):       # 라(D)에서 시작하는 오음계 - 궁상각치우
    return root * 2 ** ((step // 5) + (0, 2, 4, 7, 9)[step % 5] / 12)


def main(folder):
    win = np.zeros(int(4.2 * RATE))
    put(win, drum(0.7, 120, 74, 0.8), 0.0, 0.62)
    put(win, drum(0.7, 126, 78, 0.8), 0.36, 0.74)
    put(win, drum(1.6, 112, 52, 1.3), STAMP, 1.25)
    put(win, gong(3.2, 196.0, 0.74, 1.25), STAMP, 0.42)
    for i, step in enumerate((0, 1, 2, 3, 4, 5, 7)):                 # 치솟는 줄
        put(win, pluck(note(step), 1.6), STAMP + 0.10 + i * 0.062, 0.36 + i * 0.03)
    for at, steps in ((STAMP + 0.72, (5, 8)), (STAMP + 1.02, (7, 10))):   # 마침음
        for step in steps:
            put(win, pluck(note(step), 2.2, 0.9978), at, 0.5)
    put(win, drum(1.0, 118, 60, 1.0), STAMP + 1.02, 0.6)
    save(folder, "win", hall(win, 1.3, 0.34))

    lose = np.zeros(int(5.2 * RATE))
    put(lose, gong(5.0, 82.4, 0.62, 0.62), 0.0, 0.95)
    put(lose, drum(1.6, 84, 42, 1.0), 0.0, 0.9)
    put(lose, drum(1.4, 78, 40, 0.9), 1.55, 0.5)
    for at, step in ((0.95, 3), (1.65, 2), (2.55, 0)):
        put(lose, pluck(note(step, 146.83), 2.4, 0.9972), at, 0.5)
    save(folder, "lose", hall(lose, 2.2, 0.5))


main(sys.argv[1])
