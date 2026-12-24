"""효과음을 같은 눈금으로 잰다. 고치기 앞뒤를 나란히 놓고 볼 때 쓴다.

  python measure.py <폴더 또는 wav> [이름 ...]           이름을 안 주면 폴더의 전부
  python measure.py <긴 녹음.wav> @0.72:1.44 @3.76:4.50   긴 녹음에서 그 사이(초)만

크기   — 가장 큰 순간의 100ms 평균(dBFS). 귀가 느끼는 크기에 가깝다
뾰족   — 최고점과 그 평균의 차이(dB). 크면 톡 튀고 말며, 작으면 꽉 찬 소리다
버팀   — 가장 클 때보다 10dB 안쪽에 머무는 시간(ms)
꼬리   — 30dB 떨어질 때까지(ms)
대역   — 그 소리 전체에서 차지하는 몫(dB). 저 30~120 · 몸 120~400 · 가운데 400~1500 · 날 1500~5000 · 바람 5000~14000
벌어짐 — 좌우가 다른 몫(dB). 한 갈래 소리는 -
튐     — 이웃한 두 표본의 가장 큰 차이(0~2). 0.7 을 넘으면 찢어지는지 눈으로 본다. 잘린 표본 수가 뒤에 붙는다
"""
import glob
import os
import sys

import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfiltfilt

BANDS = [(30, 120), (120, 400), (400, 1500), (1500, 5000), (5000, 14000)]


def load(path):
    rate, x = wavfile.read(path)
    x = x.astype(float) / (32768 if x.dtype == np.int16 else 1)
    return rate, x if x.ndim > 1 else x[:, None]


def db(v):
    return 20 * np.log10(max(v, 1e-7))


def measure(rate, x):
    m = x.mean(1)
    hop, win = int(rate * 0.01), int(rate * 0.02)
    power = np.convolve(m ** 2, np.ones(win) / win, "same")[::hop]
    env = 10 * np.log10(power + 1e-14)
    ten = np.convolve(m ** 2, np.ones(int(rate * 0.1)) / int(rate * 0.1), "same")
    loud = 10 * np.log10(ten.max() + 1e-14)
    top = env.max()
    whole = np.sqrt((m ** 2).mean())
    pad = np.pad(m, rate // 4)
    share = [db(np.sqrt((sosfiltfilt(butter(3, b, "band", fs=rate, output="sos"), pad) ** 2).sum() / max((m ** 2).sum(), 1e-12))) for b in BANDS]
    side = db(np.sqrt((((x[:, 0] - x[:, 1]) / 2) ** 2).mean()) / whole) if x.shape[1] > 1 else None
    last = np.nonzero(env > top - 30)[0]
    return dict(length=len(m) / rate, peak=db(np.abs(x).max()), loud=loud, crest=db(np.abs(m).max()) - loud, hold=(env > top - 10).sum() * 10,
                rise=int(np.argmax(env > top - 3)) * 10, tail=(last[-1] - np.argmax(env > top - 10)) * 10, share=share, side=side,
                step=np.abs(np.diff(m)).max(), cut=int((np.abs(x) > 0.9995).sum()))


HEAD = "%-18s %6s %6s %6s %5s %5s %5s %5s | %5s %5s %5s %5s %5s | %5s %5s" % ("이름", "길이", "최고", "크기", "뾰족", "차오름", "버팀", "꼬리", "저", "몸", "가운데", "날", "바람", "벌어짐", "튐")


def row(name, r):
    return "%-18s %6.2f %6.1f %6.1f %5.1f %5d %5d %5d | %s | %5s %5.2f%s" % (
        name, r["length"], r["peak"], r["loud"], r["crest"], r["rise"], r["hold"], r["tail"], " ".join("%5.0f" % s for s in r["share"]),
        "-" if r["side"] is None else "%.0f" % r["side"], r["step"], " 잘림 %d" % r["cut"] if r["cut"] else "")


def main():
    target, names = sys.argv[1], sys.argv[2:]
    print(HEAD)
    if os.path.isdir(target):
        for path in sorted(glob.glob(os.path.join(target, "*.wav"))):
            name = os.path.basename(path)[:-4]
            if not names or name.rstrip("_23456789") in names or name in names:
                print(row(name, measure(*load(path))))
        return
    rate, x = load(target)
    for part in names or ["@0:%f" % (len(x) / rate)]:
        a, b = map(float, part[1:].split(":"))
        print(row(part, measure(rate, x[int(a * rate):int(b * rate)])))


if __name__ == "__main__":
    main()
