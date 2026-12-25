# -*- coding: utf-8 -*-
"""이어 뽑은 두 컷을 한 숏으로 잇는다 — 앞의 고요를 늘이고, 터진 뒤의 붉은빛을 돋우고, 폭풍 소리를 끊기지 않게 깐다.

python AgentScripts/dots/join_shots.py <첫 컷.mp4> <둘째 컷.mp4> <옛 소리.ogg> <옛 소리가 터지는 초> <고요가 끝나는 장> <고요를 늘일 배> <둘째 컷에서 터지는 장> <나갈 mp4>

옛 소리 앞에 + 를 붙이면(+Assets/Resources/Sound/quake.wav) 터지는 순간에 그 소리를 얹기만 하고 불빛은 손대지 않는다(마신이 아닌 사람).
둘째 컷은 첫 컷의 마지막 장에서 시작해 뽑은 것이어야 한다. 그래서 그 첫 장은 겹치므로 버린다.
"""
import os
import subprocess
import sys
import tempfile

import numpy as np

FFMPEG = "D:/Tools/ffmpeg/bin/ffmpeg.exe"
W, H, FPS, RATE = 1920, 1080, 24, 48000
one, two, old, old_burst, still, slow, burst, out = sys.argv[1:9]
plain, old = old.startswith("+"), old.lstrip("+")
old_burst, still, slow, burst = float(old_burst), int(still), float(slow), int(burst)


def frames(path, extra=()):
    raw = subprocess.check_output([FFMPEG, "-v", "error", "-i", path, *extra, "-f", "rawvideo", "-pix_fmt", "rgb24", "-"])
    return np.frombuffer(raw, np.uint8).reshape(-1, H, W, 3)


def sound(path, *effect):
    raw = subprocess.check_output([FFMPEG, "-v", "error", "-i", path, *effect, "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-"])
    return np.frombuffer(raw, np.float32).reshape(-1, 2).copy()


def fade(clip, head, tail):
    a, b = int(head * RATE), int(tail * RATE)
    if a: clip[:a] *= np.linspace(0, 1, a)[:, None] ** 0.5
    if b: clip[-b:] *= np.linspace(1, 0, b)[:, None] ** 0.5
    return clip


quiet = frames(one, ("-t", "%.3f" % (still / FPS + 0.2), "-vf", "minterpolate=fps=96:mi_mode=mci:mc_mode=aobmc:me_mode=bidir"))
first, second = frames(one), frames(two)
held = round(still * slow)
steps = np.linspace(0, still * 4 - 4, held)          # 고요는 천천히 흐른다. 터지는 순간부터는 뽑힌 걸음 그대로다
length = (held + len(first) - still + len(second) - 1) / FPS
hit = held + len(first) - still + burst - 1

with tempfile.TemporaryDirectory() as folder:
    wav = os.path.join(folder, "mix.raw")
    total = int(length * RATE)
    mix = np.zeros((total + RATE * 4, 2), np.float32)

    def lay(clip, at, loud):
        a = int(at * RATE)
        mix[a:a + len(clip)] += clip[:len(mix) - a] * loud

    a, b = sound(one), sound(two)
    begin, gone = held / FPS, len(first) / FPS
    lay(fade(sound(one, "-af", "atrim=0:%.3f,atempo=%.4f" % (still / FPS, 1 / slow)), 0.05, 0.08), 0, 1.6)
    storm = a[int(still / FPS * RATE):]
    lay(fade(storm.copy(), 0.01, 0.35), begin, 1.0)
    join = begin + len(storm) / RATE
    bed = storm[int(0.6 * RATE):].copy()          # 둘째 컷은 바람이 꺼진 채 시작한다. 첫 컷의 바람을 그 밑에 이어 깐다
    lay(fade(bed.copy(), 0.35, 0.4), join - 0.35, 0.95)
    lay(fade(bed[::-1].copy(), 0.4, 0.5), join - 0.35 + len(bed) / RATE - 0.4, 0.8)
    lay(fade(b, 0.1, 0.3), join - 1 / FPS, 1.5)
    if plain:                                       # 닿기 직전에 숨을 죽였다가 한꺼번에 터뜨린다
        a = int((hit / FPS - 0.32) * RATE)
        hush = np.concatenate([np.linspace(1, 0.12, int(0.2 * RATE)), np.full(int(0.1 * RATE), 0.12)])[:, None]
        mix[a:a + len(hush)] *= hush
        lay(fade(sound(old)[max(0, int((old_burst - 0.02) * RATE)):].copy(), 0.005, 0.2), hit / FPS - 0.02, 2.2)
    else: lay(fade(sound(old)[int((old_burst - 0.15) * RATE):].copy(), 0.03, 0.4), hit / FPS - 0.15, 0.9)
    mix = mix[:total]
    mix[-int(0.25 * RATE):] *= np.linspace(1, 0, int(0.25 * RATE))[:, None]
    np.tanh(mix * 1.1).astype(np.float32).tofile(wav)

    pipe = subprocess.Popen([FFMPEG, "-y", "-v", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", "%dx%d" % (W, H), "-r", str(FPS), "-i", "-",
                             "-f", "f32le", "-ac", "2", "-ar", str(RATE), "-i", wav,
                             "-vf", "scale=out_color_matrix=bt709:out_range=tv", "-pix_fmt", "yuv420p", "-c:v", "libx264", "-crf", "12", "-preset", "medium",
                             "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-c:a", "aac", "-b:a", "256k", out], stdin=subprocess.PIPE)
    count = 0
    for i in steps: pipe.stdin.write(quiet[min(int(round(i)), len(quiet) - 1)].tobytes()); count += 1
    for f in first[still:]: pipe.stdin.write(f.tobytes()); count += 1
    for n, f in enumerate(second[1:], 1):
        if n >= burst and not plain:          # 터진 뒤 — 붉은 불만 밝힌다. 어둠은 그대로 두어 대비가 커진다
            x = f.astype(np.float32)
            fire = np.clip((x[..., 0] - np.maximum(x[..., 1], x[..., 2]) - 40) / 120, 0, 1)[..., None]
            lift = 0.16 + 0.22 * max(0.0, 1 - (n - burst) / 8)
            f = np.clip(x * (1 + lift * fire), 0, 255).astype(np.uint8)
        pipe.stdin.write(f.tobytes()); count += 1
    pipe.stdin.close()
    pipe.wait()
print("길이 %.2f초 %d장 · 고요가 끝나는 초 %.2f · 터지는 초 %.2f" % (length, count, held / FPS, hit / FPS))
