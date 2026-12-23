"""피해 숫자판 Digits.png — 굵고 옆으로 기운 숫자 열 개 × 네 빛깔(노랑 · 주황 · 붉음 · 흰빛).

  python hit_digits.py <글꼴.otf> <결과.png>
"""
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

CELL_W, CELL_H, BIG = 104, 128, 3
PALETTE = [((255, 250, 170), (255, 205, 40), (214, 128, 8)),       # 여느 피해
           ((255, 226, 120), (255, 122, 24), (196, 34, 10)),       # 크게 들어간 피해
           ((255, 190, 178), (238, 62, 52), (140, 10, 24)),        # 내가 맞은 피해
           ((255, 255, 255), (255, 255, 255), (255, 246, 224))]    # 막 터진 순간


def digit(letter, font):
    w, h = CELL_W * BIG, CELL_H * BIG
    m = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(m)
    box = d.textbbox((0, 0), letter, font=font)
    d.text(((w - box[2] - box[0]) / 2, (h - box[3] - box[1]) / 2), letter, 255, font=font, stroke_width=4, stroke_fill=255)
    m = m.transform((w, h), Image.AFFINE, (1, 0.24, -0.24 * h / 2, 0, 1, 0), Image.BICUBIC)   # 오른쪽으로 눕힌다
    return m


def main(font_path, target):
    font = ImageFont.truetype(font_path, int(CELL_H * BIG * 0.80))
    sheet = Image.new("RGBA", (CELL_W * 10, CELL_H * 4))
    ramp = np.linspace(0, 1, CELL_H * BIG)[:, None]
    for n in range(10):
        face = digit(str(n), font)
        rim = face.filter(ImageFilter.MaxFilter(21))
        shine = np.asarray(face, float) / 255
        for row, (top, mid, low) in enumerate(PALETTE):
            t = np.clip((ramp - 0.18) / 0.64, 0, 1)
            colors = np.where(t[..., None] < 0.5, np.array(top) + (np.array(mid) - top) * (t[..., None] * 2), np.array(mid) + (np.array(low) - mid) * (t[..., None] * 2 - 1))
            colors = np.broadcast_to(colors, (CELL_H * BIG, CELL_W * BIG, 3))
            edge = np.array((52, 14, 6) if row < 3 else (255, 214, 130))
            rgb = colors * shine[..., None] + edge * (1 - shine[..., None])
            cell = np.dstack([rgb, np.asarray(rim, float)]).clip(0, 255).astype("uint8")
            sheet.paste(Image.fromarray(cell, "RGBA").resize((CELL_W, CELL_H), Image.LANCZOS), (n * CELL_W, row * CELL_H))
    sheet.save(target)


main(*sys.argv[1:3])
