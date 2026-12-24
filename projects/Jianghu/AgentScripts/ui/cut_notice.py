"""공고 게시판 · 종이 네 장과 아이콘 여섯을 게임이 읽는 크기로 자른다. (projects/Jianghu 에서)

  python AgentScripts/ui/cut_notice.py
  → Assets/Resources/Ui/notice_board.png · notice_1~4.png · icons.png 의 다섯째 줄(Glyph.cs 의 순서)
"""
import numpy as np
from PIL import Image

RAW, OUT = "ArtDrafts/raw/ui/", "Assets/Resources/Ui/"


def runs(alpha, least=60):
    column, found, start = (alpha > 90).sum(0) > 3, [], None
    for i, on in enumerate(list(column) + [False]):
        if on and start is None:
            start = i
        elif not on and start is not None:
            if i - start > least:
                rows = np.where((alpha[:, start:i] > 90).sum(1) > 3)[0]
                found.append((start, rows[0], i, rows[-1] + 1))
            start = None
    return found


def clean(im, scale):
    """배경을 지우다 남은 색 테두리를 걷고 줄인다."""
    a = np.array(im.convert("RGBA"))
    a[a[..., 3] < 200] = 0
    a[..., 3] = np.where(a[..., 3] > 0, 255, 0)
    return Image.fromarray(a).resize((round(im.width * scale), round(im.height * scale)), Image.LANCZOS)


board = Image.open(RAW + "notice_board.png").convert("RGBA")
b = np.array(board)
b[..., 3] = np.where(b[..., 3] > 240, 255, 0)
Image.fromarray(b).resize((1200, 800), Image.LANCZOS).save(OUT + "notice_board.png")
papers = Image.open(RAW + "notice_papers.png")
for k, box in enumerate(runs(np.array(papers)[..., 3])):
    clean(papers.crop(box), 0.75).save(OUT + "notice_%d.png" % (k + 1))
icons = Image.open(OUT + "icons.png").convert("RGBA").crop((0, 0, 1024, 512))
sheet = Image.new("RGBA", (1024, 640))
sheet.paste(icons, (0, 0))
stats = Image.open(RAW + "stats.png")
for k, box in enumerate(runs(np.array(stats)[..., 3])):
    one = clean(stats.crop(box), 112 / (box[2] - box[0]))
    sheet.paste(one, (k * 128 + (128 - one.width) // 2, 512 + (128 - one.height) // 2))
sheet.save(OUT + "icons.png")
