# -*- coding: utf-8 -*-
"""붓글씨 한 벌을 게임이 쓰는 한 장으로 묶는다.
  python brush.py <sheet_1.png 이 든 폴더> <글자 차례 txt> <Assets/Resources/Ui>
  python brush.py add <새 sheet_N.png> <그 시트의 글자 서른> <Assets/Resources/Ui>   묶은 것 끝에 잇는다
원본은 흰 바탕에 검은 글자(한 칸 256, 6칸 x 5줄). 결과는 흰 글자에 투명 바탕(한 칸 192, 18칸씩)이라 코드가 빛깔을 입힌다."""
import io, os, sys
from PIL import Image, ImageFilter, ImageOps

COLUMNS, CELL = 18, 192


def ink(image):
    """검은 먹을 알파로, 색은 희게."""
    alpha = ImageOps.invert(image.convert('L'))
    white = Image.new('RGBA', image.size, (255, 255, 255, 0))
    white.putalpha(alpha)
    return white


def add(page, letters, target):
    """이미 묶은 한 장 끝에 새 시트 한 쪽(서른 칸)을 잇는다."""
    names = os.path.join(target, 'brush_letters.txt')
    had = io.open(names, encoding='utf-8').read().strip()
    fresh = [(at, c) for at, c in enumerate(letters) if c not in had]
    old, new = Image.open(os.path.join(target, 'brush.png')).convert('RGBA'), Image.open(page).convert('L')
    rows = (len(had) + len(fresh) + COLUMNS - 1) // COLUMNS
    sheet = Image.new('RGBA', (COLUMNS * CELL, rows * CELL), (255, 255, 255, 0))
    wide = old.width // CELL          # 옛 판은 한 줄이 열두 칸이었다. 칸 수가 달라도 다시 늘어놓는다
    for i in range(len(had)):
        x, y = i % wide * CELL, i // wide * CELL
        sheet.paste(old.crop((x, y, x + CELL, y + CELL)), (i % COLUMNS * CELL, i // COLUMNS * CELL))
    for i, (at, _) in enumerate(fresh, len(had)):
        sheet.paste(cut(new, at), (i % COLUMNS * CELL, i // COLUMNS * CELL))
    sheet.save(os.path.join(target, 'brush.png'))
    io.open(names, 'w', encoding='utf-8').write(had + ''.join(c for _, c in fresh))
    print(len(had) + len(fresh), sheet.size)


def cut(page, spot):
    x, y = spot % 6 * 256, spot // 6 * 256
    cell = page.crop((x, y, x + 256, y + 256)).filter(ImageFilter.MinFilter(5))       # 획을 굵힌다
    return ink(cell.filter(ImageFilter.GaussianBlur(0.8)).resize((CELL, CELL), Image.LANCZOS))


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
        sheet.paste(cut(pages[page], spot), (i % COLUMNS * CELL, i // COLUMNS * CELL))
    sheet.save(os.path.join(target, 'brush.png'))
    io.open(os.path.join(target, 'brush_letters.txt'), 'w', encoding='utf-8').write(letters)
    burst = Image.open(os.path.join(source, 'burst.png')).filter(ImageFilter.GaussianBlur(0.8))
    ink(burst).save(os.path.join(target, 'brush_burst.png'))
    print(len(letters), sheet.size)


if sys.argv[1] == 'add':
    add(*sys.argv[2:5])
else:
    main(*sys.argv[1:4])
