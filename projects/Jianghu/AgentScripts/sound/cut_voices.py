"""세 주인공의 기합을 잘라 만든다.

  python cut_voices.py        원본은 ArtDrafts/raw/voice (higgsfield 로 만든 것 · 커밋하지 않는다)

성품이 소리로 갈린다 — 강운은 맑고 곧게 터뜨리고, 도경은 킥킥거리다 더 크게 웃어젖히고, 위지헌은 외치지 않고 「흣」 하고 끊는다(2026-12-24 사용자).
이름: <주인공 그림 이름>_<breath 숨 · laugh 웃음 · short 짧은 기합 · shout 큰 기합 · after 마무리 숨>. 없는 것은 부르는 쪽이 건너뛴다.
"""
import os
import subprocess
import wave

import numpy as np
from scipy.signal import butter, fftconvolve, sosfilt

FFMPEG, RATE = 'D:/Tools/ffmpeg/bin/ffmpeg.exe', 44100
SOURCE, TARGET = 'ArtDrafts/raw/voice/', 'Assets/Resources/Sound/Voice/'

# 이름 → (원본, 시작, 길이, 끝을 줄이는 시간, 최고 dBFS)
# 시작은 소리가 **터지는 순간**이다. 큰 기합은 원본에서 0.3~0.7초에 걸쳐 커지는데, 그대로 두면 입이 벌어진 한참 뒤에 들린다(2026-12-24 사용자).
CUTS = {
    '주인공_short': ('kangwoon', 2.88, 0.36, 0.12, -7), '주인공_shout': ('kangwoon', 5.32, 1.42, 0.16, -3), '주인공_after': ('kangwoon', 8.25, 0.60, 0.20, -20),
    '사파주인공_laugh': ('dokyung', 0.24, 0.98, 0.15, -9), '사파주인공_short': ('dokyung', 2.74, 0.60, 0.15, -7), '사파주인공_after': ('dokyung', 7.62, 1.10, 0.30, -14),
    '마교주인공_breath': ('wiji', 0.28, 0.44, 0.12, -13), '마교주인공_short': ('wiji', 2.24, 0.36, 0.12, -9), '마교주인공_shout': ('wiji', 2.24, 0.32, 0.16, -5),
}

# 도경의 큰 웃음 — 「하! 하하하하하」. 원본에는 이 사이로 킥킥대는 웃음뿐이라, 입을 크게 벌린 기합과 포효에서 「하」를 떼어 잇는다.
# ⛔ 킥킥대는 웃음을 느리게 돌려 키웠더니 높이가 처지고 목소리가 딴사람이 됐다(2026-12-24 사용자). 빠르기를 건드리지 않는다.
# 포효는 뒤로 갈수록 높이가 330에서 250Hz 로 내려가므로, 뒤쪽을 차례로 떼면 웃음이 저절로 내려앉는다. (떼는 자리, 길이, 세기, 다음 「하」까지)
FIRST_HA = (2.69, 0.50, 0.62)
HA = [(5.50, 0.150, 1.0, 0.205), (5.66, 0.145, 0.97, 0.20), (5.80, 0.140, 0.90, 0.20), (5.93, 0.140, 0.80, 0.21), (6.05, 0.170, 0.62, 0.24)]
BREATH = (2.69, 0.085)          # 「ㅎ」


def big_laugh():
    source, out = read('dokyung'), np.zeros(int(3 * RATE))
    cut = lambda start, length: source[int(start * RATE):int((start + length) * RATE)].copy()
    first = cut(FIRST_HA[0], FIRST_HA[1])
    first *= 1 / np.abs(first).max()
    first[-int(0.16 * RATE):] *= np.linspace(1, 0, int(0.16 * RATE)) ** 1.4
    out[:len(first)] += first
    at = int(FIRST_HA[2] * RATE)
    for start, length, gain, step in HA:
        breath, vowel = cut(*BREATH), cut(start, length)
        breath *= np.sin(np.linspace(0, np.pi, len(breath))) * 0.30 * gain / np.abs(breath).max()
        rise = int(0.022 * RATE)
        shape = np.ones(len(vowel))
        shape[:rise] = np.linspace(0, 1, rise) ** 0.7
        shape[rise:] = np.cos(np.linspace(0, np.pi / 2, len(vowel) - rise)) ** 0.8
        vowel *= shape * gain / np.abs(vowel).max()
        out[at:at + len(breath)] += breath
        on = at + int(0.055 * RATE)
        out[on:on + len(vowel)] += vowel
        at += int(step * RATE)
    return np.tanh(out[:at + int(0.05 * RATE)] * 1.25)


def read(name):
    raw = subprocess.run([FFMPEG, '-v', 'error', '-i', SOURCE + name + '.wav', '-ac', '1', '-ar', str(RATE), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(float)


def main():
    os.makedirs(TARGET, exist_ok=True)
    rng = np.random.default_rng(3)
    t = np.arange(int(RATE * 0.5)) / RATE
    room = sosfilt(butter(2, [250, 4200], 'band', fs=RATE, output='sos'), rng.standard_normal(len(t))) * np.exp(-t * 11)      # 짧은 울림 — 마른 녹음이 무대에 붙는다
    room /= np.sqrt((room ** 2).sum())
    for name, (source, start, length, fade, peak) in list(CUTS.items()) + [('사파주인공_shout', (None, 0, 0, 0.25, -3))]:
        x = big_laugh() if source is None else read(source)[int(start * RATE):int((start + length) * RATE)]
        x = sosfilt(butter(2, 90, 'high', fs=RATE, output='sos'), x)
        if name == '주인공_shout':          # 뒤로 갈수록 커지는 목소리를 처음부터 고르게 편다
            loud = np.sqrt(np.maximum(sosfilt(butter(1, 6, 'low', fs=RATE, output='sos'), x ** 2), 0)) + 1e-4
            loud[:int(0.06 * RATE)] = loud[int(0.06 * RATE)]
            x = x * np.clip(np.max(loud) / loud, 1, 3.2) ** 0.75
        rise, fall = int(0.006 * RATE), int(fade * RATE)
        x[:rise] *= np.linspace(0, 1, rise)
        x[-fall:] *= np.linspace(1, 0, fall) ** 1.5
        x = np.concatenate([x, np.zeros(len(room))])
        x = x + 0.22 * fftconvolve(x, room)[:len(x)]
        x *= 10 ** (peak / 20) / np.abs(x).max()
        with wave.open(TARGET + name + '.wav', 'wb') as out:
            out.setnchannels(1); out.setsampwidth(2); out.setframerate(RATE)
            out.writeframes((x * 32767).astype('<i2').tobytes())
        print(name, round(len(x) / RATE, 2))


if __name__ == '__main__':
    main()
