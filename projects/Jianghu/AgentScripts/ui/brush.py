# -*- coding: utf-8 -*-
"""붓글씨 한 벌을 게임이 쓰는 한 장으로 묶는다.
  python brush.py <sheet_1.png 이 든 폴더> <글자 차례 txt> <Assets/Resources/Ui>
원본은 흰 바탕에 검은 글자(한 칸 256, 6칸 x 5줄). 결과는 흰 글자에 투명 바탕(한 칸 192, 12칸씩)이라 코드가 빛깔을 입힌다."""
import io, os, sys
from PIL import Image, ImageFilter, ImageOps

COLUMNS, CELL = 12, 192


def ink(image):
    """검은 먹을 알파로, 색은 희게."""
    alpha = ImageOps.invert(image.convert('L'))
    white = Image.new('RGBA', image.size, (255, 255, 255, 0))
    white.putalpha(alpha)
    return white


def main(source, order, target):
    spots = [(i, c) for i, c in enumerate(io.open(order, encoding='utf-8').read().strip()) if c != '_']      # '_' 는 원본에서 비어 있는 칸이다
    letters = ''.join(c for _, c in spots)
    rows = (len(letters) + COLUMNS - 1) // COLUMNS
    sheet = Image.new('RGBA', (COLUMNS * CELL, rows * CELL), (255, 255, 255, 0))
    pages = {}
    for i, (at, _) in enumerate(spots):
        page, spot = divmod(at, 30)
        if page not in pages:
            pages[page] = Image.open(os.path.join(source, 'sheet_%d.png' % (page + 1))).convert('L')
        x, y = spot % 6 * 256, spot // 6 * 256
        cell = pages[page].crop((x, y, x + 256, y + 256)).filter(ImageFilter.MinFilter(5))       # 획을 굵힌다
        cell = cell.filter(ImageFilter.GaussianBlur(0.8)).resize((CELL, CELL), Image.LANCZOS)
        sheet.paste(ink(cell), (i % COLUMNS * CELL, i // COLUMNS * CELL))
    sheet.save(os.path.join(target, 'brush.png'))
    io.open(os.path.join(target, 'brush_letters.txt'), 'w', encoding='utf-8').write(letters)
    burst = Image.open(os.path.join(source, 'burst.png')).filter(ImageFilter.GaussianBlur(0.8))
    ink(burst).save(os.path.join(target, 'brush_burst.png'))
    print(len(letters), sheet.size)


main(*sys.argv[1:4])
