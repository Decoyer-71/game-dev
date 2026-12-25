"""은휴의 베어 올림 · 납검 영상을 다듬는다. 영상이 틀린 장(칼이 뒤로 갔다 옴 · 가로에서 멎음 · 손잡이가 순간 이동)을 빼고,
칼을 돌려 쥐는 두 장은 궤적을 그려 잇는다.

  python cut_eunhyu.py        projects/Jianghu 에서. ArtDrafts/raw/cutin/video/eunhyu_arc_{a,b}.mp4 -> eunhyu_{arc,sheathe}.mp4
"""
import math
import subprocess

import numpy as np
from PIL import Image, ImageDraw

FFMPEG = 'D:/Tools/ffmpeg/bin/ffmpeg.exe'
HOME = 'ArtDrafts/raw/cutin/video/'
WIDE, TALL = 848, 480
ARC = [0, 4, 5, 6, 7, 13, 14, 21, 22, 23] + list(range(24, 72))
LOWER, DRAWN = list(range(3, 27)), list(range(46, 73))


def read(name):
    raw = subprocess.run([FFMPEG, '-v', 'error', '-i', HOME + name, '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-'], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.uint8).reshape(-1, TALL, WIDE, 3)


def write(name, frames):
    command = [FFMPEG, '-y', '-v', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{WIDE}x{TALL}', '-r', '24', '-i', '-', '-c:v', 'libx264', '-crf', '6', '-pix_fmt', 'yuv444p', HOME + name]
    subprocess.run(command, input=b''.join(f.tobytes() for f in frames), check=True)
    print(name, len(frames), '장')


def whirl(frame, start, end, centre, reach):
    """칼날이 지나간 자리. 앞쪽은 두껍고 뒤는 뾰족하다."""
    picture = Image.fromarray(frame)
    draw = ImageDraw.Draw(picture)
    for tint, inset in (((150, 128, 176), 0), ((226, 212, 236), 4)):
        outer, inner = [], []
        for i in range(25):
            t = i / 24
            turn = math.radians(start + (end - start) * t)
            far, near = reach - inset * 0.5, reach - reach * 0.24 * t ** 1.2 + inset * 0.8
            outer.append((centre[0] + far * math.cos(turn), centre[1] - far * math.sin(turn)))
            inner.append((centre[0] + min(far, near) * math.cos(turn), centre[1] - min(far, near) * math.sin(turn)))
        draw.polygon(outer + inner[::-1], fill=tint)
    return np.asarray(picture)


def main():
    a, b = read('eunhyu_arc_a.mp4'), read('eunhyu_arc_b.mp4')
    write('eunhyu_arc.mp4', [a[i] for i in ARC])
    turn = [whirl(b[LOWER[-1]], 28, 108, (300, 372), 212), whirl(b[DRAWN[0]], 74, 174, (312, 372), 208)]
    write('eunhyu_sheathe.mp4', [b[i] for i in LOWER] + turn + [b[i] for i in DRAWN])


if __name__ == '__main__':
    main()
