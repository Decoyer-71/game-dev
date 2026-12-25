# -*- coding: utf-8 -*-
"""새 화풍으로 다시 뽑은 영상에 옛 영상의 박자 · 빛 · 소리를 입힌다. 크레딧이 들지 않는다.

구도가 같은 두 편이 있을 때만 쓴다. 새 영상의 선과 칠은 그대로 두고 셋만 옮긴다.
  박자 — BEAT 의 짝(옛 장 번호, 새 장 번호)을 이어 새 영상을 늘이고 당긴다
  빛   — 두 장을 크게 흐려 그 비율만 곱한다. 바닥에 번지는 불빛과 터질 때의 붉은빛이 돌아온다
  소리 — 옛 영상의 것을 그대로 쓴다. 박자를 맞췄으므로 터지는 순간이 맞는다

python AgentScripts/dots/relight_film.py <옛 mp4> <새 mp4> <앞부분을 96장으로 늘린 mp4> <옛 소리> <나갈 mp4>
"""
import subprocess, sys
import numpy as np
from PIL import Image, ImageFilter

FF = 'D:/Tools/ffmpeg/bin/ffmpeg.exe'
W, H = 1920, 1080
BEAT = [(0, 0), (30, 13), (38, 20), (44, 28), (50, 38), (58, 48), (66, 56), (72, 63), (76, 69), (79, 74), (87, 80), (90, 84), (93, 87), (98, 91), (120, 116)]
BURST = 93          # 주먹을 움켜쥐어 불이 터지는 장
LAMP = 0.85         # 옛 빛을 얼마나 따르는가


def frames(path, w=W, h=H):
    p = subprocess.Popen([FF, '-v', 'error', '-i', path, '-vf', f'scale={w}:{h}', '-pix_fmt', 'rgb24', '-f', 'rawvideo', '-'], stdout=subprocess.PIPE)
    size = w * h * 3
    while True:
        b = p.stdout.read(size)
        if len(b) < size: return
        yield np.frombuffer(b, np.uint8).reshape(h, w, 3)


def blur(a, r):
    return np.asarray(Image.fromarray(a).filter(ImageFilter.GaussianBlur(r)), dtype=np.float32)


def lamp(old, new):
    """작은 두 장에서 빛의 비율을 낸다. 바닥은 물결까지, 위쪽은 큰 번짐만 따른다."""
    wide = (blur(old, 14) + 6) / (blur(new, 14) + 6)
    near = (blur(old, 5) + 6) / (blur(new, 5) + 6)
    y = np.linspace(0, 1, old.shape[0], dtype=np.float32)[:, None, None]
    floor = np.clip((y - 0.72) / 0.06, 0, 1)
    gain = np.clip(wide * (1 - floor) + near * floor, 0.6, 3.2)
    gain[..., 1:] = np.minimum(gain[..., 1:], np.maximum(gain[..., :1], 1 - floor))          # 바닥에 남는 빛은 붉은 것뿐이다
    return 1 + (gain - 1) * LAMP


def shade(gain, i):
    """편 손은 검은 돌이다. 불이 붙기 전까지 옛 후광의 붉은빛이 손을 살빛으로 물들이지 않게 한다."""
    k = float(np.interp(i, [66, 72, BURST - 2, BURST + 1], [0, 1, 1, 0]))
    if k <= 0: return gain
    h, w = gain.shape[:2]
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    far = np.hypot((x / w - 0.80) / 0.23, (y / h - 0.24) / 0.36)
    hand = (np.clip((1.25 - far) / 0.5, 0, 1) * k)[..., None]
    calm = 1 + (gain - 1) * 0.25
    return gain * (1 - hand) + calm * hand


def steady(gains):
    """옛 영상이 도중에 자리를 건너뛰어도 빛은 이어진다."""
    pad = np.concatenate([gains[:1]] * 3 + [gains] + [gains[-1:]] * 3)
    parts = [pad[k:k + len(gains)] * m for k, m in enumerate((1, 3, 6, 8, 6, 3, 1))]
    calm = sum(parts) / 28
    calm[BURST - 3:BURST + 5] = gains[BURST - 3:BURST + 5]          # 터지는 순간만은 단번에 밝아진다
    return calm


def punch(frame, i):
    """터지는 순간 화면이 앞으로 튀었다가 여섯 장에 걸쳐 돌아온다."""
    k = i - BURST
    if k < 0 or k > 7: return frame
    power = (1 - k / 8.0) ** 2
    z = 1 + 0.045 * power
    dx, dy = 14 * power * (-1) ** k, 9 * power * (-1) ** (k // 2)
    w, h = W / z, H / z
    x, y = (W - w) / 2 + dx, (H - h) / 2 + dy
    x, y = min(max(x, 0), W - w), min(max(y, 0), H - h)
    return frame.resize((W, H), Image.BICUBIC, box=(x, y, x + w, y + h))


def main(old_path, new_path, slow_path, sound, out):
    old = [f.copy() for f in frames(old_path, 480, 270)]
    slow = [f.copy() for f in frames(slow_path)]
    new = [f.copy() for f in frames(new_path)]
    a, b = zip(*BEAT)
    pipe = subprocess.Popen([FF, '-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}', '-r', '24', '-i', '-', '-i', sound,
                             '-map', '0:v', '-map', '1:a', '-vf', 'scale=out_color_matrix=bt709:out_range=tv', '-colorspace', 'bt709', '-color_primaries', 'bt709', '-color_trc', 'bt709', '-c:v', 'libx264', '-crf', '14', '-preset', 'fast', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '192k', out], stdin=subprocess.PIPE)
    when = [float(np.interp(i, a, b)) for i in range(len(old))]
    film = [slow[min(int(round(t * 4)), len(slow) - 1)] if t < 50 else new[min(int(round(t)), len(new) - 1)] for t in when]
    gains = np.stack([shade(lamp(old[i], np.asarray(Image.fromarray(f).resize((480, 270), Image.BOX))), i) for i, f in enumerate(film)])
    gains = steady(gains)
    for i, src in enumerate(film):
        g = gains[i]
        big = np.stack([np.asarray(Image.fromarray(g[..., c]).resize((W, H), Image.BICUBIC)) for c in range(3)], -1)
        lit = src.astype(np.float32) * big
        over = np.clip(lit - 235, 0, None)
        lit = np.minimum(lit, 235) + 20 * (1 - np.exp(-over / 40))          # 하얗게 타지 않게 어깨를 눕힌다
        pic = punch(Image.fromarray(lit.clip(0, 255).astype(np.uint8)), i)
        pipe.stdin.write(pic.tobytes())
    pipe.stdin.close(); pipe.wait()


main(*sys.argv[1:6])
