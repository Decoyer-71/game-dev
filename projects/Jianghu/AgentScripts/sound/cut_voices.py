"""주인공과 동료의 기합을 잘라 만든다.

  python cut_voices.py [이름]   이름을 주면 그 사람 것만. 원본은 ArtDrafts/raw/voice (higgsfield 로 만든 것 · 커밋하지 않는다)

⛔ 토막을 이어 붙여 웃음을 지어내지 않는다 — 도경의 「하! 하하하하」를 외침에서 떼어 만들었더니 이상하게 들렸다. 없는 소리는 higgsfield 로 새로 뽑는다(2026-12-24 사용자).
성품이 소리로 갈린다 — 강운은 맑고 곧게 터뜨리고, 도경은 킥킥거리다 더 크게 웃어젖히고, 위지헌은 외치지 않고 「흣」 하고 끊는다(2026-12-24 사용자).
이름: <주인공 그림 이름>_<breath 숨 · laugh 웃음 · short 짧은 기합 · shout 큰 기합 · after 마무리 숨>. 없는 것은 부르는 쪽이 건너뛴다.
"""
import os
import subprocess
import sys
import wave

import numpy as np
from scipy.signal import butter, fftconvolve, sosfilt

FFMPEG, RATE = 'D:/Tools/ffmpeg/bin/ffmpeg.exe', 44100
SOURCE, TARGET = 'ArtDrafts/raw/voice/', 'Assets/Resources/Sound/Voice/'

# 이름 → (원본, 시작, 길이, 끝을 줄이는 시간, 최고 dBFS)
# 시작은 소리가 **터지는 순간**이다. 큰 기합은 원본에서 0.3~0.7초에 걸쳐 커지는데, 그대로 두면 입이 벌어진 한참 뒤에 들린다(2026-12-24 사용자).
CUTS = {
    '주인공_short': ('kangwoon', 2.88, 0.36, 0.12, -7), '주인공_shout': ('kangwoon', 5.32, 1.42, 0.16, -3), '주인공_after': ('kangwoon', 8.25, 0.60, 0.20, -20),
    '사파주인공_laugh': ('dokyung2', 0.78, 0.95, 0.12, -9), '사파주인공_short': ('dokyung2', 2.95, 0.56, 0.12, -6), '사파주인공_shout': ('dokyung2', 4.78, 2.77, 0.25, -3), '사파주인공_after': ('dokyung2', 8.47, 0.95, 0.30, -14),          # 크크큭 · 하앗 · 하! 하하하하 · 하아. 오프닝의 목소리를 본으로 다시 뽑았다(2026-12-26)
    '마교주인공_breath': ('wiji', 0.28, 0.44, 0.12, -13), '마교주인공_short': ('wiji', 2.24, 0.36, 0.12, -9), '마교주인공_shout': ('wiji', 2.24, 0.32, 0.16, -5),
    '하연_short': ('hayeon', 0.76, 0.40, 0.08, -7), '하연_shout': ('hayeon', 3.63, 1.00, 0.30, -6), '하연_after': ('hayeon', 8.97, 1.15, 0.20, -8),          # 핫 · 하아앗 · …나갔다!
    '단목비_breath': ('danmokbi', 1.50, 1.08, 0.12, -13), '단목비_short': ('danmokbi', 4.80, 0.32, 0.08, -9), '단목비_again': ('danmokbi', 7.60, 0.38, 0.10, -7), '단목비_shout': ('danmokbi', 10.20, 0.92, 0.20, -5),          # 내 뒤에 서시오 · 핫 · 핫 · 하앗
    '열아홉_short': ('yeolahop2', 0.56, 0.40, 0.10, -9), '열아홉_after': ('yeolahop2', 3.70, 3.62, 0.15, -12),          # 훗 · 들었나. 내 발소리다
    '독고한_short': ('dokgohan', 2.18, 0.46, 0.14, -10), '독고한_after': ('dokgohan', 5.84, 3.20, 0.15, -12),          # 흐읍 · 손이 시리거든, 이리 대게
    '여울_breath': ('yeoul', 0.93, 1.24, 0.12, -10), '여울_shout': ('yeoul', 5.66, 1.22, 0.35, -5), '여울_after': ('yeoul', 9.98, 1.16, 0.12, -9),          # 먼저 간다 · 하아앗 · 따라와
    '서리_breath': ('서리', 1.93, 1.02, 0.15, -12), '서리_short': ('서리', 4.64, 0.48, 0.16, -13), '서리_after': ('서리', 6.71, 2.76, 0.15, -12),          # 부르셨습니까 · 흡 · 일곱째는, 아껴 두겠습니다
}


# 기합이 아니라 말. 알아들어야 하므로 크기를 고르게 펴고 자음을 세운다(2026-12-26 사용자 — "중얼거려서 잘 모르겠다").
# 이름: 말 사이의 쉼을 줄일 자리 [(그 토막 안의 시작, 끝, 남길 길이)]
SPOKEN = {'단목비_breath': [], '하연_after': [], '열아홉_after': [(0.62, 2.50, 0.46)], '독고한_after': [(1.27, 2.40, 0.42)], '여울_breath': [], '여울_after': [], '서리_breath': [], '서리_after': [(0.68, 1.70, 0.80)]}          # 서리는 「일곱째는」 뒤에 한 박자를 쉰다(2026-12-26 사용자)
# 말은 CUTS 의 크기를 쓰지 않고 모두 -1.5 로 맞춘다. 나직해야 하는 사람만 여기에 적는다(2026-12-26 사용자).
QUIET = {'열아홉_after': -7, '서리_breath': -7, '서리_after': -8}
# 말의 빠르기. 높이는 그대로 두고 이만큼 당긴다(2026-12-26 사용자 — 「부르셨습니까」를 살짝 빠르게).
TEMPO = {'서리_breath': 1.18}
# 귀엣말. 목청의 울림을 숨소리로 바꾼 것을 이만큼 섞는다 — 말의 높이와 빠르기는 그대로다.
WHISPER = {'열아홉_after': 0.7}


def whisper(x, amount):
    size, hop = 768, 192          # 17ms. 이보다 길면 받침이 뭉개진다
    rng, window = np.random.default_rng(5), np.hanning(768)
    padded, air = np.concatenate([np.zeros(size), x, np.zeros(size)]), np.zeros(len(x) + 2 * size)
    for i in range(0, len(padded) - size, hop):
        seen = np.fft.rfft(padded[i:i + size] * window)
        air[i:i + size] += np.fft.irfft(np.abs(seen) * np.exp(2j * np.pi * rng.random(len(seen))), size) * window
    air = sosfilt(butter(2, 480, 'high', fs=RATE, output='sos'), air[size:-size])
    thin = sosfilt(butter(1, 260, 'high', fs=RATE, output='sos'), x)
    return amount * air / np.sqrt((air ** 2).mean()) + (1 - amount) * thin / np.sqrt((thin ** 2).mean())


def clear(x, pauses, even=0.55, grit=2.6):
    for start, end, left in reversed(pauses):
        a, b = int(start * RATE), int(end * RATE)
        k, half = int(0.02 * RATE), int(left * RATE) // 2
        head, tail = x[:a + half].copy(), x[b - half:].copy()
        head[-k:] *= np.linspace(1, 0, k)
        tail[:k] *= np.linspace(0, 1, k)
        x = np.concatenate([head, tail])
    x = sosfilt(butter(2, 130, 'high', fs=RATE, output='sos'), x)
    x = x + 0.9 * sosfilt(butter(2, [2000, 5500], 'band', fs=RATE, output='sos'), x)
    loud = np.sqrt(np.maximum(sosfilt(butter(1, 9, 'low', fs=RATE, output='sos'), x ** 2), 0))
    floor = loud.max() * 0.05          # 숨소리와 바닥 소음까지 끌어올리지 않는다
    x = x * np.where(loud > floor, (loud.max() / np.maximum(loud, floor)) ** even, (loud.max() / floor) ** even * loud / floor)
    x = x / np.abs(x).max()
    return np.tanh(x * grit) / np.tanh(grit)


# 울림 없이 담백하게 두는 사람. 입 앞의 저음과 입술 소리만 던다.
# ⛔ 야외 울림과 메아리를 입혀 봤으나 "울림이 너무 커졌다"(2026-12-26 사용자). 녹음실 티는 목소리만 고요 속에 남아서 난 것이라,
#    목소리를 꾸미는 대신 곡 · 바탕 · 효과음을 줄여서 함께 들려준다(Sound.Voice · BattleScreen.MateFilm).
PLAIN = ('독고한', '여울', '서리')


def plain(x):
    x = sosfilt(butter(2, 170, 'high', fs=RATE, output='sos'), x)
    x = sosfilt(butter(1, 6500, 'low', fs=RATE, output='sos'), x)
    return np.concatenate([x, np.zeros(int(0.4 * RATE))])          # 부르는 쪽은 끝의 0.35초를 여운으로 보고 기다리지 않는다


def hurried(x, tempo):
    return np.frombuffer(subprocess.run([FFMPEG, '-v', 'error', '-f', 'f32le', '-ar', str(RATE), '-ac', '1', '-i', '-', '-af', f'atempo={tempo}', '-f', 'f32le', '-'],
                                        input=x.astype(np.float32).tobytes(), capture_output=True, check=True).stdout, np.float32).astype(float)


def read(name):
    raw = subprocess.run([FFMPEG, '-v', 'error', '-i', SOURCE + name + '.wav', '-ac', '1', '-ar', str(RATE), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(float)


def main():
    os.makedirs(TARGET, exist_ok=True)
    rng = np.random.default_rng(3)
    t = np.arange(int(RATE * 0.5)) / RATE
    room = sosfilt(butter(2, [250, 4200], 'band', fs=RATE, output='sos'), rng.standard_normal(len(t))) * np.exp(-t * 11)      # 짧은 울림 — 마른 녹음이 무대에 붙는다
    room /= np.sqrt((room ** 2).sum())
    for name, (source, start, length, fade, peak) in CUTS.items():
        if len(sys.argv) > 1 and not name.startswith(sys.argv[1]):
            continue
        dry = name.startswith(PLAIN)
        x = read(source)[int(start * RATE):int((start + length) * RATE)]
        x = sosfilt(butter(2, 90, 'high', fs=RATE, output='sos'), x)
        if name == '주인공_shout':          # 뒤로 갈수록 커지는 목소리를 처음부터 고르게 편다
            loud = np.sqrt(np.maximum(sosfilt(butter(1, 6, 'low', fs=RATE, output='sos'), x ** 2), 0)) + 1e-4
            loud[:int(0.06 * RATE)] = loud[int(0.06 * RATE)]
            x = x * np.clip(np.max(loud) / loud, 1, 3.2) ** 0.75
        if name in TEMPO:
            x = hurried(x, TEMPO[name])
        if name in SPOKEN:
            x, peak = clear(x, SPOKEN[name], *((0.25, 1.0) if name in QUIET else (0.4, 1.8)) if dry else ()), QUIET.get(name, -1.5)
        if name in WHISPER:
            x = whisper(x, WHISPER[name])
        rise, fall = int(0.006 * RATE), int(fade * RATE)
        x[:rise] *= np.linspace(0, 1, rise)
        x[-fall:] *= np.linspace(1, 0, fall) ** 1.5
        if dry:
            x = plain(x)
        else:
            x = np.concatenate([x, np.zeros(len(room))])
            x = x + (0.07 if name in SPOKEN else 0.22) * fftconvolve(x, room)[:len(x)]
        x *= 10 ** (peak / 20) / np.abs(x).max()
        with wave.open(TARGET + name + '.wav', 'wb') as out:
            out.setnchannels(1); out.setsampwidth(2); out.setframerate(RATE)
            out.writeframes((x * 32767).astype('<i2').tobytes())
        print(name, round(len(x) / RATE, 2))


if __name__ == '__main__':
    main()
