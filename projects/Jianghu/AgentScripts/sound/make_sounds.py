"""효과음을 수식으로 만든다. 내려받은 소리가 하나도 없어 저작권도 비용도 없다.

  python make_sounds.py <결과 폴더>

소리 하나 = 함수 하나. 이름이 곧 파일 이름이고 게임은 Sound.Play("이름") 으로 부른다.
"""
import sys
import wave

import numpy as np

RATE = 32000
rng = np.random.default_rng(7)
SOUNDS = {}


def sound(f):
    SOUNDS[f.__name__] = f
    return f


def time(seconds):
    return np.arange(int(RATE * seconds)) / RATE


def noise(seconds):
    return rng.standard_normal(int(RATE * seconds))


def band(x, low, high):
    """주파수 띠만 남긴다. low·high 는 수이거나 (처음, 끝) 이면 시간에 따라 옮겨 간다."""
    if not isinstance(low, tuple):
        s = np.fft.rfft(x)
        f = np.fft.rfftfreq(len(x), 1 / RATE)
        gain = 1 / (1 + (low / np.maximum(f, 1)) ** 4) / (1 + (f / high) ** 4)
        return np.fft.irfft(s * gain, len(x))
    parts = 12          # 띠 열둘을 겹쳐 이어 붙인다
    out = np.zeros(len(x))
    at = np.linspace(0, 1, len(x))
    for i in range(parts):
        p = i / (parts - 1)
        weight = np.clip(1 - np.abs(at - p) * (parts - 1), 0, 1)
        out += band(x, low[0] * (low[1] / low[0]) ** p, high[0] * (high[1] / high[0]) ** p) * weight
    return out


def decay(seconds, speed, attack=0.002):
    t = time(seconds)
    return np.minimum(t / attack, 1) * np.exp(-t * speed) * np.minimum(1, (seconds - t) / 0.01)


def swell(seconds, peak):
    t = np.linspace(0, 1, int(RATE * seconds))
    return np.where(t < peak, (t / peak) ** 2, ((1 - t) / (1 - peak)) ** 1.6)


def tone(seconds, freq, to=None, speed=30.0):
    t = time(seconds)
    f = freq if to is None else to + (freq - to) * np.exp(-t * speed)
    return np.sin(2 * np.pi * np.cumsum(np.broadcast_to(f, t.shape)) / RATE)


def metal(seconds, base, speeds, ratios=(1, 2.76, 5.4, 8.93, 11.34)):
    out = np.zeros(int(RATE * seconds))
    for i, r in enumerate(ratios):
        if base * r < RATE * 0.45:
            out += tone(seconds, base * r) * decay(seconds, speeds * (1 + i * 0.5)) / (1 + i * 0.6)
    return out


def pluck(seconds, freq, bright=0.5, damp=0.996):
    """줄을 뜯는 소리(카플러스-스트롱)."""
    n = int(RATE / freq)
    line = rng.uniform(-1, 1, n)
    line = bright * line + (1 - bright) * np.roll(line, 1)
    out = np.zeros(int(RATE * seconds))
    for i in range(0, len(out), n):
        k = min(n, len(out) - i)
        out[i:i + k] = line[:k]
        line = damp * 0.5 * (line + np.roll(line, 1))
    return out * np.minimum(1, (seconds - time(seconds)) / 0.05)


def mix(*layers):
    """(시작 시각, 크기, 소리) 를 겹친다."""
    out = np.zeros(max(int(RATE * at) + len(x) for at, _, x in layers))
    for at, gain, x in layers:
        i = int(RATE * at)
        out[i:i + len(x)] += x * gain
    return out


def room(x, seconds=0.5, wet=0.25):
    tail = noise(seconds) * np.exp(-time(seconds) * 9)
    echo = np.convolve(x, band(tail, 300, 5000))
    return np.pad(x, (0, len(echo) - len(x))) + echo * wet / (np.abs(echo).max() + 1e-9) * np.abs(x).max()


# ─────────────── 싸움 ───────────────

@sound
def swish_quick():
    return band(noise(0.17), (1800, 5200), (4200, 10000)) * swell(0.17, 0.4)


@sound
def swish():
    return band(noise(0.27), (900, 3000), (2600, 7000)) * swell(0.27, 0.5)


@sound
def swish_heavy():
    return mix((0, 1, band(noise(0.46), (220, 900), (800, 2600)) * swell(0.46, 0.62)), (0.05, 0.35, tone(0.4, 70, 120, 6) * swell(0.4, 0.6)))


@sound
def hit():
    return mix((0, 1, tone(0.2, 210, 70, 40) * decay(0.2, 22)), (0, 0.55, band(noise(0.12), 700, 5000) * decay(0.12, 46)))


@sound
def hit_heavy():
    return room(mix((0, 1.2, tone(0.42, 170, 42, 22) * decay(0.42, 9)), (0, 0.6, band(noise(0.22), 250, 3200) * decay(0.22, 22)),
                    (0, 0.3, metal(0.4, 420, 14))), 0.5, 0.2)


@sound
def clang():
    return room(mix((0, 0.8, metal(0.8, 1130, 6)), (0, 0.4, metal(0.6, 1490, 9)), (0, 0.5, band(noise(0.05), 2500, 12000) * decay(0.05, 80))), 0.6, 0.2)


@sound
def parry():
    return room(mix((0, 1, metal(1.1, 860, 4)), (0, 0.7, tone(0.35, 150, 48, 25) * decay(0.35, 11)), (0, 0.6, band(noise(0.09), 1500, 12000) * decay(0.09, 50))), 0.9, 0.3)


@sound
def dodge():
    return band(noise(0.24), (3000, 700), (6500, 2000)) * swell(0.24, 0.2)


@sound
def dash():
    return mix((0, 1, band(noise(0.2), (400, 1300), (1400, 3800)) * swell(0.2, 0.35)), (0, 0.5, tone(0.09, 120, 60, 40) * decay(0.09, 40)))


@sound
def crisis():
    beat = tone(0.3, 92, 40, 20) * decay(0.3, 12)
    return room(mix((0, 0.9, metal(1.6, 118, 2.2, (1, 1.48, 2.1, 2.9, 3.8))), (0, 0.4, band(noise(0.5), (4000, 500), (9000, 1800)) * swell(0.5, 0.85)),
                    (0.5, 1, beat), (0.72, 0.7, beat)), 0.9, 0.3)


@sound
def finisher():
    rise = band(noise(0.7), (300, 3800), (900, 9000)) * swell(0.7, 0.93)
    return room(mix((0, 0.7, rise), (0, 0.5, tone(0.7, 110, 440, 3) * swell(0.7, 0.9)), (0.66, 0.9, metal(1.3, 523, 3, (1, 2, 3, 4.2)))), 1.0, 0.35)


@sound
def heal():
    return room(mix(*[(i * 0.09, 0.8 - i * 0.08, tone(0.9, f) * decay(0.9, 5, 0.02)) for i, f in enumerate((523, 659, 784, 1047, 1319))]), 1.0, 0.4)


@sound
def down():
    return mix((0, 0.7, tone(0.3, 130, 40, 18) * decay(0.3, 12)), (0.04, 0.5, band(noise(0.35), 150, 1400) * decay(0.35, 13)), (0.2, 0.5, tone(0.2, 90, 40, 20) * decay(0.2, 18)))


# ─────────────── 화면 ───────────────

@sound
def cursor():
    return tone(0.05, 1250) * decay(0.05, 90) * 0.5


@sound
def confirm():
    return mix((0, 0.8, pluck(0.5, 587, 0.6, 0.985)), (0.06, 0.7, pluck(0.6, 880, 0.6, 0.985)))


@sound
def cancel():
    return mix((0, 0.8, pluck(0.4, 440, 0.5, 0.98)), (0.06, 0.7, pluck(0.5, 330, 0.5, 0.98)))


@sound
def page():
    return band(noise(0.16), (1500, 4000), (5000, 9000)) * swell(0.16, 0.3) * 0.6


@sound
def notice():
    return room(mix(*[(i * 0.08, 0.7, pluck(0.9, f, 0.6, 0.992)) for i, f in enumerate((440, 587, 659))]), 0.7, 0.3)


@sound
def coin():
    return mix((0, 0.8, metal(0.35, 2350, 12, (1, 1.52, 2.4))), (0.07, 0.8, metal(0.5, 2950, 9, (1, 1.52, 2.4))))


@sound
def step():
    return mix((0, 0.8, band(noise(0.07), 180, 1500) * decay(0.07, 60)), (0, 0.5, tone(0.06, 110, 60, 50) * decay(0.06, 55)))


@sound
def win():
    return room(mix(*[(at, 0.8, pluck(1.8, f, 0.6, 0.997)) for at, f in ((0, 294), (0.14, 440), (0.28, 587), (0.42, 659), (0.62, 880), (0.62, 294))]), 1.2, 0.35)


@sound
def lose():
    return room(mix(*[(at, 0.8, pluck(2.0, f, 0.4, 0.996)) for at, f in ((0, 440), (0.3, 349), (0.62, 294), (1.0, 220), (1.0, 147))]), 1.2, 0.35)


# ─────────────── 배경(되풀이) ───────────────

def loop(x, blend=1.0):
    """끝을 처음에 녹여 이음매를 없앤다."""
    k = int(RATE * blend)
    fade = np.linspace(0, 1, k)
    head = x[:k] * np.sqrt(fade) + x[-k:] * np.sqrt(1 - fade)
    return np.concatenate([head, x[k:-k]])


@sound
def rain():
    s = 9.0
    drops = np.zeros(int(RATE * s))
    for i in rng.integers(0, len(drops) - 900, 420):
        drops[i:i + 900] += tone(900 / RATE, rng.uniform(1200, 4200)) * decay(900 / RATE, 200) * rng.uniform(0.05, 0.3)
    return loop(band(noise(s), 500, 7000) * 0.35 + drops)


@sound
def wind():
    s = 12.0
    t = time(s)
    gust = 0.55 + 0.3 * np.sin(2 * np.pi * t / 5.5) + 0.15 * np.sin(2 * np.pi * t / 2.3 + 1)
    out = band(noise(s), 120, 700) * gust
    for at in (1.8, 2.2, 6.4, 6.7, 7.0, 9.6):         # 먼 새소리
        n = 0.12
        chirp = np.sin(2 * np.pi * np.cumsum(3100 + 700 * np.sin(np.linspace(0, 9, int(RATE * n)))) / RATE) * swell(n, 0.3)
        i = int(RATE * at)
        out[i:i + len(chirp)] += chirp * 0.12
    return loop(out)


@sound
def night():
    s = 10.0
    t = time(s)
    out = band(noise(s), 100, 450) * 0.35
    for f, rate, shift in ((4150, 2.0, 0.0), (4620, 1.4, 0.3)):   # 풀벌레
        on = np.clip(np.sin(2 * np.pi * (t * rate / 2 + shift)) * 4, 0, 1) * (0.5 + 0.5 * np.sin(2 * np.pi * 34 * t))
        out += np.sin(2 * np.pi * f * t) * on * 0.08
    return loop(out)


LOUD = {"cursor": 0.25, "page": 0.3, "step": 0.3, "rain": 0.35, "wind": 0.3, "night": 0.28, "dodge": 0.5, "dash": 0.5, "swish_quick": 0.55, "swish": 0.6, "coin": 0.45}

if __name__ == "__main__":
    for name, make in SOUNDS.items():
        x = make()
        x = x - x.mean()
        x = x / np.abs(x).max() * LOUD.get(name, 0.8)
        with wave.open("%s/%s.wav" % (sys.argv[1], name), "wb") as f:
            f.setnchannels(1)
            f.setsampwidth(2)
            f.setframerate(RATE)
            f.writeframes((x * 32767).astype("<i2").tobytes())
        print("%-12s %.2fs rms %.3f" % (name, len(x) / RATE, np.sqrt((x ** 2).mean())))
