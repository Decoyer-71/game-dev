"""절초 영상을 도트 그림책으로 굽는다. 규격은 Stage/Reel.cs 와 같아야 한다(초당 24장, 칸 크기는 아래 표).

  python film_sheet.py <종류> <영상.mp4> <Assets/Resources/Cutin/이름.png>

영상을 그대로 틀면 도트 칸이 무너지고, 멈춤 · 건너뛰기에 맞출 수 없다. 그래서 칸을 줄이고 빛깔을 묶어 한 장에 늘어놓는다.
남는 칸은 마지막 장으로 채운다. 인물만 따로 서는 종류(back · front · draw · seat · arc)는 초록 바탕을 투명하게 뺀다.
"""
import subprocess
import sys

import numpy as np
from PIL import Image, ImageEnhance, ImageFilter

FFMPEG = 'D:/Tools/ffmpeg/bin/ffmpeg.exe'
RATE, COLOURS = 24, 128
# 칸 너비 · 칸 높이 · 가로 칸 수 · 세로 칸 수 · 위에서 잘라 낼 몫
KINDS = {
    'face': (384, 216, 10, 12, 0.0),
    'back': (288, 384, 9, 8, 0.0),
    'front': (384, 384, 9, 8, 0.0),
    'draw': (480, 162, 8, 9, 0.4),
    'seat': (480, 270, 8, 11, 0.0),
    'arc': (640, 360, 6, 11, 0.0),
    'mate': (640, 360, 6, 11, 0.0),          # 동료의 절대비기. 끝 장이 남도록 앞을 버리고 뒤의 66장을 쓴다
    'tall': (512, 480, 8, 8, 0.0),           # 두 번 베며 병기를 머리 위로 드는 사람. 몸의 도트 크기는 같고 칸만 높다. 뒤의 64장
}


def read(source, wide, tall, cut):
    size = subprocess.run([FFMPEG.replace('ffmpeg.exe', 'ffprobe.exe'), '-v', 'error', '-select_streams', 'v', '-show_entries', 'stream=width,height', '-of', 'csv=p=0', source], capture_output=True, check=True, text=True).stdout
    w, h = (int(n) for n in size.strip().split(','))
    raw = subprocess.run([FFMPEG, '-v', 'error', '-i', source, '-r', str(RATE), '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], capture_output=True, check=True).stdout
    frames = np.frombuffer(raw, np.uint8).reshape(-1, h, w, 3)
    top = round(h * cut)
    frames = frames[:, top:]
    h -= top
    # 칸의 비율에 맞춰 가운데를 남긴다. 위를 잘랐으면 아래에 맞춘다.
    keep_w, keep_h = min(w, round(h * wide / tall)), min(h, round(w * tall / wide))
    left, down = (w - keep_w) // 2, h - keep_h if cut else (h - keep_h) // 2
    return frames[:, down:down + keep_h, left:left + keep_w]


def key(frame):
    """초록 바탕을 빼고, 가장자리에 묻은 초록을 걷는다. 흐린 가장자리는 줄인 뒤에 반으로 끊는다."""
    f = frame.astype(np.float32)
    rest = np.maximum(f[..., 0], f[..., 2])
    spill = np.clip(f[..., 1] - rest, 0, None)
    alpha = 1 - np.clip((spill - 18) / 90, 0, 1)
    f[..., 1] = np.minimum(f[..., 1], rest * 1.04 + 4)
    return np.dstack([f * alpha[..., None], alpha * 255])       # 빼고 남은 빛깔만 줄이려고 미리 곱해 둔다


def shrink(planes, wide, tall):
    return np.dstack([np.asarray(Image.fromarray(planes[..., i].astype(np.float32), 'F').resize((wide, tall), Image.Resampling.BOX)) for i in range(planes.shape[2])])


def sharpen(picture):
    return ImageEnhance.Contrast(picture.filter(ImageFilter.UnsharpMask(0.9, 110, 0))).enhance(1.06)


def rim(picture, solid):
    """붉은 옷은 초록과 섞이면 누런 테가 남는다. 바탕에 닿은 두 칸의 초록을 낮춘다."""
    inner = np.asarray(Image.fromarray(np.where(solid, 255, 0).astype(np.uint8)).filter(ImageFilter.MinFilter(5))) > 0
    f = np.asarray(picture).astype(np.float32)
    f[..., 1] = np.where(solid & ~inner, np.minimum(f[..., 1], (f[..., 0] + f[..., 2]) * 0.42), f[..., 1])
    return Image.fromarray(f.astype(np.uint8))


def unstain(picture):
    """바탕의 초록이 밴 자리(누런 테 · 푸르스름한 칼바람)를 가라앉힌다. 청록 수실은 붉은 기가 없어 걸리지 않는다."""
    f = np.asarray(picture).astype(np.float32)
    r, g, b = f[..., 0], f[..., 1], f[..., 2]
    f[..., 1] = np.where((g > b * 1.05) & (g > r * 0.93) & (r > b * 0.6), np.minimum(g, (r + b) / 2), g)
    return Image.fromarray(f.astype(np.uint8))


def main(kind, source, target):
    wide, tall, columns, rows, cut = KINDS[kind]
    frames = read(source, wide, tall, cut)
    pages = columns * rows
    if kind in ('mate', 'tall'):
        frames = frames[-pages:]
    sheet = Image.new('RGB', (wide * columns, tall * rows))
    holes = Image.new('L', sheet.size, 255)
    for i in range(pages):
        frame, at = frames[min(i, len(frames) - 1)], (i % columns * wide, i // columns * tall)
        if kind == 'face':
            sheet.paste(sharpen(Image.fromarray(frame).resize((wide, tall), Image.Resampling.BOX)), at)
            continue
        small = shrink(key(frame), wide, tall)
        alpha = small[..., 3:] / 255
        colour = np.where(alpha > 0.02, small[..., :3] / np.maximum(alpha, 0.02), 0)
        solid = alpha[..., 0] > 0.5
        drawn = sharpen(Image.fromarray(np.clip(colour, 0, 255).astype(np.uint8)))
        sheet.paste(rim(drawn, solid) if kind == 'front' else unstain(drawn) if kind in ('mate', 'tall') else drawn, at)
        holes.paste(Image.fromarray(np.where(solid, 255, 0).astype(np.uint8)), at)
    if kind in ('mate', 'tall'):          # 넓이로 묶으면 칼날과 수실처럼 가는 것의 빛깔이 옷 빛깔에 먹힌다. 단계만 줄인다
        few = Image.fromarray((np.asarray(sheet) // 6 * 6 + 3).astype(np.uint8))
    else:
        few = sheet.quantize(COLOURS, Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    if kind != 'face':
        few = few.convert('RGBA')
        few.putalpha(holes)
        clear = np.array(few)
        clear[clear[..., 3] == 0] = 0
        few = Image.fromarray(clear)
    few.save(target, optimize=True)
    print(kind, len(frames), '장', sheet.size)


if __name__ == '__main__':
    main(*sys.argv[1:])
