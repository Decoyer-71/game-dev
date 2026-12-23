"""절초 영상을 도트 그림책으로 굽는다.

  python film_sheet.py <영상.mp4> <Assets/Resources/Cutin/이름_film.png>

영상을 그대로 틀면 도트 칸이 무너지고, 멈춤 · 건너뛰기에 맞출 수 없다. 그래서 다른 얼굴 그림과 같은 384×216 칸으로 줄이고
빛깔을 묶어 한 장에 늘어놓는다. 규격은 Otherworld.Film* 상수와 같아야 한다(초당 12장 · 가로 8 · 세로 8).
"""
import subprocess
import sys

import numpy as np
from PIL import Image, ImageEnhance, ImageFilter

FFMPEG = 'D:/Tools/ffmpeg/bin/ffmpeg.exe'
W, H, COLUMNS, ROWS, RATE, COLOURS = 384, 216, 8, 8, 12, 96


def main(source, target):
    raw = subprocess.run([FFMPEG, '-v', 'error', '-i', source, '-vf', f'fps={RATE},crop=iw:iw*9/16,scale={W}:{H}:flags=area', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], capture_output=True, check=True).stdout
    frames = np.frombuffer(raw, np.uint8).reshape(-1, H, W, 3)[:COLUMNS * ROWS]
    sheet = Image.new('RGB', (W * COLUMNS, H * ROWS))
    for i, frame in enumerate(frames):
        one = ImageEnhance.Contrast(Image.fromarray(frame).filter(ImageFilter.UnsharpMask(0.9, 110, 0))).enhance(1.06)
        sheet.paste(one, (i % COLUMNS * W, i // COLUMNS * H))
    sheet.quantize(COLOURS, Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).save(target, optimize=True)
    print(len(frames), '장', sheet.size)


if __name__ == '__main__':
    main(*sys.argv[1:])
