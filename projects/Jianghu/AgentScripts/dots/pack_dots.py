"""그림 생성기가 낸 도트풍 그림을 게임이 읽는 진짜 도트로 바꾼다.

  python pack_dots.py sheet <원본 폴더> <시트.png> [빌릴 폴더]      동작 줄(여섯 + 걷기 + 자세)을 시트 한 장으로
  python pack_dots.py life  <원본 폴더> <시트.png>       마을에서 사는 모습 두 줄 (work 일하기 · walk 거닐기, 여섯 장씩)
  python pack_dots.py beast <원본 폴더> <시트.png> <키>  짐승 세 줄 (rest · walk · fly, 정사각 칸, 키 = 서 있는 몸의 도트 수 = 칸의 절반)
  python pack_dots.py strip <원본.png> <결과.png> <장 수> <키> <재는 장>   한 줄짜리 동작(낚시). 재는 장의 키로 크기를 맞춘다
  python pack_dots.py run   <원본 폴더> <결과.png> <싸움 시트.png>   달리기 다섯 줄(side · front · back · front34 · back34, 여섯 장씩)
  python pack_dots.py talk  <원본.png> <결과.png> <싸움 시트.png>   이야기 몸짓 여섯(앉음 · 찻잔 · 포권 · 가리킴 · 생각 · 놀람). 셋째 장이 선 키를 재는 자다
  python pack_dots.py defend <원본 폴더> <시트.png> <싸움 시트.png>   막기 · 회피 두 줄. 그림의 짜임은 acts 와 같다
  python pack_dots.py acts  <원본 폴더> <시트.png> <싸움 시트.png>   절초 몸짓 여덟 줄(DotActs.cs). 줄마다 다섯 사람 — 첫 사람(겨눔)은 크기를 재는 자다
  python pack_dots.py cells <원본.png> <결과.png> <가로 칸> <세로 칸> <칸 크기>   격자로 늘어놓은 아이콘을 정사각 칸에 고르게 다시 놓는다
  python pack_dots.py bust  <원본.png> <결과.png> [칸수] [색수]  대화용 흉상 (칸수 = 세로 도트 수, 색수 64. 옷 색이 많아 얼굴이 밋밋해지면 200)
  python pack_dots.py props <원본.png> <폴더> <배율> 이름…  한 줄로 그린 소품을 낱장으로
  python pack_dots.py fx    <원본 폴더> <폴더> [배]      이펙트 (4×2 격자, 1536×1024 → 256×170. 배가 2 면 두 배 촘촘하게)
  python pack_dots.py layer <원본.png> <결과.png> <칸수>    무대 그림 (칸수 = 세로 도트 수, floor 는 가로)

원본의 도트는 칸 크기가 고르지 않다. 색을 줄인 뒤 칸마다 가장 많은 색을 골라 격자를 새로 맞춘다.
시트 규격은 DotSheet.cs 와 같다(칸 비율 128:88). 두 배로 촘촘하게 굽는다 — UV 로 읽으므로 코드는 그대로다.
폴더에 pack.json 이 있으면 프레임별 옮김(px)과 줄별 크기를 덧댄다: {"slash": {"scale": 1.0, "shift": [0, 0, 4, 6, 6, 0]}, "pose": {"tall": 60}}
scale 은 서기에 견준 배율, tall 은 그 줄 첫 사람의 키(도트)다
"""
import json
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

CELL_W, CELL_H, COLUMNS, FOOT, TALL = 256, 176, 12, 12, 100

# 열두 칸(또는 그 줄의 프레임 수)에 어느 그림을 얼마나 오래 둘지. 힘은 당김을 길게, 휘두름을 짧게 해서 나온다.
ROWS = [
    ("guard", 4, [0, 0, 0, 1, 1, 2, 2, 2, 3, 3]),
    ("slash", 6, [0, 1, 1, 1, 2, 3, 4, 4, 4, 4, 5, 5]),
    ("thrust", 6, [0, 1, 1, 1, 2, 3, 3, 4, 4, 4, 5, 5]),
    ("hurt", 3, [0, 0, 1, 1, 1, 1, 2, 2]),
    ("leap", 4, [0, 0, 1, 1, 2, 2, 3, 3]),
    ("stand", 0, [0, 0, 1, 2, 2, 3]),      # 숨은 코드가 쉰다(DotActor). 여러 장을 그려도 첫 장만 쓰인다
    ("walk", 8, [0, 1, 2, 3, 4, 5, 6, 7]),
    ("pose", 2, [0, 1]),                   # 무릎 꿇음 · 쓰러짐
    ("walk_front", 6, [0, 1, 2, 3, 4, 5]),     # 마을을 걷는 주인공만 가진다. 둘째 장이 발을 모은 장이라 설 때도 쓴다
    ("walk_back", 6, [0, 1, 2, 3, 4, 5]),
    ("walk_front34", 6, [0, 1, 2, 3, 4, 5]),
    ("walk_back34", 6, [0, 1, 2, 3, 4, 5]),
]


def load(path):
    return np.array(Image.open(path).convert("RGBA"))


def regrid(a, scale, colors):
    """scale 배로 줄이되 섞지 않고 칸마다 가장 많은 색을 고른다."""
    h, w = a.shape[:2]
    out_h, out_w = max(1, round(h * scale)), max(1, round(w * scale))
    solid = a[..., 3] > 127
    flat = Image.fromarray(np.where(solid[..., None], a[..., :3], 0).astype("uint8"))
    # 투명한 곳의 찌꺼기 색이 팔레트를 먹지 않게, 보이는 점만 모아 팔레트를 뽑는다
    seen = a[..., :3][solid]
    side = int(np.sqrt(len(seen)))
    palette = Image.fromarray(seen[:side * side].reshape(side, side, 3)).quantize(colors, method=Image.Quantize.MEDIANCUT)
    index = np.array(flat.quantize(palette=palette, dither=Image.Dither.NONE))
    table = np.array(palette.getpalette()[:colors * 3] + [0] * 768)[:768].reshape(256, 3)
    ys = np.linspace(0, h, out_h + 1).round().astype(int)
    xs = np.linspace(0, w, out_w + 1).round().astype(int)
    out = np.zeros((out_h, out_w, 4), "uint8")
    for y in range(out_h):
        for x in range(out_w):
            s = solid[ys[y]:ys[y + 1], xs[x]:xs[x + 1]]
            if s.size == 0 or s.mean() < 0.5:
                continue
            counts = np.bincount(index[ys[y]:ys[y + 1], xs[x]:xs[x + 1]][s], minlength=256)
            out[y, x, :3] = table[counts.argmax()]
            out[y, x, 3] = 255
    return out


def split(a, count, least=0.25):
    """이어진 덩어리로 프레임을 나눈다. 뻗은 검이 옆 칸 위로 넘어가도 섞이지 않는다. 떨어진 조각은 가까운 몸에 붙인다."""
    marks, found = ndimage.label(a[..., 3] > 127, structure=np.ones((3, 3)))
    sizes = np.bincount(marks.ravel())[1:]
    boxes = ndimage.find_objects(marks)
    bodies = sorted(np.argsort(sizes)[::-1][:count], key=lambda i: boxes[i][1].start + boxes[i][1].stop)
    if len(bodies) != count or sizes[bodies].min() < sizes.max() * least:
        raise SystemExit("frames: %d wanted, sizes %s" % (count, sorted(sizes)[::-1][:count + 2]))
    owner = np.zeros(found + 1, int)
    for i in range(found):
        middle = (boxes[i][1].start + boxes[i][1].stop) / 2.0
        gaps = [max(boxes[k][1].start - middle, middle - boxes[k][1].stop, 0) for k in bodies]
        owner[i + 1] = bodies.index(i) + 1 if i in bodies else int(np.argmin(gaps)) + 1
    whose = owner[marks]
    frames = []
    for k in range(count):
        piece = a.copy()
        piece[whose != k + 1] = 0
        xs = np.where((whose == k + 1).any(0))[0]
        frames.append(piece[:, xs[0]:xs[-1] + 1])
    return frames


def bodies_in(a):
    """몇 사람이 그려져 있나."""
    marks, _ = ndimage.label(a[..., 3] > 127, structure=np.ones((3, 3)))
    sizes = np.bincount(marks.ravel())[1:]
    return int((sizes > sizes.max() * 0.4).sum())


def rows_of(a):
    ys = np.where((a[..., 3] > 127).sum(1) > 2)[0]
    return ys[0], ys[-1] + 1


def sheet(folder, target, lend=None):
    """lend: 이 폴더에 없는 줄을 빌려 올 폴더. 병기만 바꾼 주인공은 싸우는 줄만 새로 그린다."""
    if lend:
        import shutil
        import tempfile
        both = tempfile.mkdtemp()
        for source in (lend, folder):
            for f in os.listdir(source):
                if f != "pack.json":
                    shutil.copy(os.path.join(source, f), both)
        merged = {}
        for source in (lend, folder):
            if os.path.exists(source + "/pack.json"):
                own = json.load(open(source + "/pack.json", encoding="utf-8"))
                merged.update(own)
        json.dump(merged, open(both + "/pack.json", "w", encoding="utf-8"))
        folder = both
    notes = {}
    if os.path.exists(folder + "/pack.json"):
        notes = json.load(open(folder + "/pack.json", encoding="utf-8"))
    # 걷기와 자세는 있는 인물만 굽는다. 자세만 있으면 걷기 줄은 서기로 메운다
    # 마을 사람의 걷기는 여섯 장이고 따로 묶는다(life)
    lives = os.path.exists(folder + "/work.png")
    has = [os.path.exists("%s/%s.png" % (folder, n)) and not (n == "walk" and lives) for n in ("walk", "pose")]
    rows = ROWS[:12 if os.path.exists(folder + "/walk_back34.png") else 8 if has[1] else 7 if has[0] else 6]
    out = np.zeros((CELL_H * len(rows), CELL_W * COLUMNS, 4), "uint8")
    stand = load(folder + "/stand.png")
    top, bottom = rows_of(stand)
    base = TALL / float(bottom - top)
    for row, (name, count, timeline) in enumerate(rows):
        path = "%s/%s.png" % (folder, name)
        if not os.path.exists(path) or (name == "walk" and lives):        # 싸우지 않는 사람은 서기 한 줄이면 된다
            path, count, note = folder + "/stand.png", 0, notes.get("stand", {})
            timeline = [0] * len(timeline)
        else:
            note = notes.get(name, {})
        a = load(path)
        count = count or bodies_in(a)
        timeline = [min(f, count - 1) for f in timeline]
        cuts = split(a, count)
        first = rows_of(cuts[0])
        # 그림마다 사람의 크기가 다르다. 걷기와 자세는 첫 사람의 키(도트)로 맞추고, 나머지는 서기에 견준 배율로 맞춘다
        tall = note.get("tall", {"walk": 99, "pose": 62, "walk_front": 100, "walk_back": 100, "walk_front34": 100, "walk_back34": 100}.get(name) if path.endswith(name + ".png") else None)
        scale = tall / float(first[1] - first[0]) if tall else base * note.get("scale", 1.0)
        floor = rows_of(a)[1]
        shift = note.get("shift", [0] * count)
        frames = []
        for i, cut in enumerate(cuts):
            piece = regrid(trim(cut) if name == "pose" else cut[:floor], scale, 40)
            ys = np.where(piece[..., 3].any(1))[0]
            # 몸무게가 실린 곳(아래 1/3)의 가운데를 칸 가운데에 둔다 — 뻗은 검이 몸을 밀어내지 않게
            low = piece[ys[0] + (ys[-1] - ys[0]) * 2 // 3:, :, 3] > 0
            middle = np.average(np.arange(piece.shape[1]), weights=low.sum(0) + 1e-6)
            frames.append((piece, int(round(CELL_W / 2 - middle)) + shift[i]))
            print(name, i, "size", piece.shape[1], ys[-1] - ys[0] + 1, "left", frames[-1][1])
        for column, f in enumerate(timeline):
            piece, left = frames[f]
            h, w = piece.shape[:2]
            y = CELL_H - FOOT - h
            sy, sx = max(0, -y), max(0, -left)
            ex = min(w, CELL_W - left)
            if sy or sx or ex < w:
                print("  cut", name, f, sy, sx, w - ex)
            cell = out[row * CELL_H:(row + 1) * CELL_H, column * CELL_W:(column + 1) * CELL_W]
            cell[max(0, y):CELL_H - FOOT, left + sx:left + ex] = piece[sy:, sx:ex]
    Image.fromarray(out).save(target)


def place(cell, piece, foot):
    """몸무게가 실린 곳의 가운데를 칸 가운데에 두고 바닥에 맞춘다."""
    h, w = piece.shape[:2]
    ys = np.where(piece[..., 3].any(1))[0]
    low = piece[ys[0] + (ys[-1] - ys[0]) * 2 // 3:, :, 3] > 0
    left = int(round(cell.shape[1] / 2 - np.average(np.arange(w), weights=low.sum(0) + 1e-6)))
    y = cell.shape[0] - foot - h
    sy, sx, ex = max(0, -y), max(0, -left), min(w, cell.shape[1] - left)
    if (piece[:sy, :, 3].any() or piece[:, :sx, 3].any() or piece[:, ex:, 3].any()):
        print("  cut", sy, sx, w - ex)
    cell[max(0, y):cell.shape[0] - foot, left + sx:left + ex] = piece[sy:, sx:ex]


def life(folder, target):
    """일하는 줄과 거니는 줄. 저마다 첫 사람의 키로 크기를 맞춘다. 쪼그려 앉아 일하면 pack.json 에 {"work": {"like": "walk"}}"""
    notes = json.load(open(folder + "/pack.json", encoding="utf-8")) if os.path.exists(folder + "/pack.json") else {}
    tall = notes.get("stand", {}).get("tall", TALL)
    out = np.zeros((CELL_H * 2, CELL_W * 6, 4), "uint8")
    for row, name in enumerate(("work", "walk")):
        if not os.path.exists("%s/%s.png" % (folder, name)):
            continue
        a = load("%s/%s.png" % (folder, name))
        like = notes.get(name, {}).get("like", name)
        head = rows_of(split(load("%s/%s.png" % (folder, like)), 6)[0])
        scale = tall * (0.97 if like == "walk" else 1.0) / float(head[1] - head[0])
        for i, cut in enumerate(split(a, 6)):
            place(out[row * CELL_H:(row + 1) * CELL_H, i * CELL_W:(i + 1) * CELL_W], regrid(cut[:rows_of(a)[1]], scale, 40), FOOT)
    Image.fromarray(out).save(target)


def beast(folder, target, tall):
    side = tall * 2
    out = np.zeros((side * 3, side * 6, 4), "uint8")
    head = rows_of(split(load(folder + "/walk.png"), 6)[0])
    scale = tall / float(head[1] - head[0])
    for row, name in enumerate(("rest", "walk", "fly")):
        if not os.path.exists("%s/%s.png" % (folder, name)):
            continue
        a = load("%s/%s.png" % (folder, name))
        for i, cut in enumerate(split(a, 6)):
            place(out[row * side:(row + 1) * side, i * side:(i + 1) * side], regrid(cut[:rows_of(a)[1]], scale, 32), side // 8)
    Image.fromarray(out).save(target)


def strip(source, target, count, tall, measure):
    a = load(source)
    cuts = split(a, count, 0.1)
    head = rows_of(cuts[measure])
    out = np.zeros((CELL_H, CELL_W * count, 4), "uint8")
    for i, cut in enumerate(cuts):
        place(out[:, i * CELL_W:(i + 1) * CELL_W], regrid(cut[:rows_of(a)[1]], tall / float(head[1] - head[0]), 40), FOOT)
    Image.fromarray(out).save(target)


def talk(source, target, fighting):
    """의자에 앉은 사람도 선 사람과 같은 배율이라 앉으면 그만큼 낮다."""
    top, bottom = rows_of(load(fighting)[5 * CELL_H:6 * CELL_H, :CELL_W])
    strip(source, target, 6, bottom - top, 2)


def stride(source, target):
    """이미 구운 시트의 걷기 줄만 갈아 끼운다. 줄이 모자라면 늘린다. 첫 장(보폭이 넓어 조금 낮다)을 서 있는 키의 0.97 로 맞춘다."""
    old = np.array(Image.open(target).convert("RGBA"))
    top, bottom = rows_of(old[5 * CELL_H:6 * CELL_H, :CELL_W])
    a = load(source)
    cuts, floor = split(a, 8, 0.1), rows_of(a)[1]
    head = rows_of(cuts[0])
    out = np.zeros((max(old.shape[0], CELL_H * 7), old.shape[1], 4), "uint8")
    out[:old.shape[0]] = old
    out[6 * CELL_H:7 * CELL_H] = 0
    for i, cut in enumerate(cuts):
        place(out[6 * CELL_H:7 * CELL_H, i * CELL_W:(i + 1) * CELL_W], regrid(cut[:floor], (bottom - top) * 0.97 / float(head[1] - head[0]), 40), FOOT)
    Image.fromarray(out).save(target)


RUNS = (("side", 0.94), ("front", 1.0), ("back", 1.0), ("front34", 0.97), ("back34", 0.97))      # 몸을 숙인 만큼 선 키보다 낮다


def run(folder, target, fighting):
    """달리는 다섯 방향. 줄에서 가장 큰 장을 선 키에 맞추고, 두 발이 뜬 장은 뜬 채로 둔다."""
    top, bottom = rows_of(load(fighting)[5 * CELL_H:6 * CELL_H, :CELL_W])
    out = np.zeros((CELL_H * len(RUNS), CELL_W * 6, 4), "uint8")
    for row, (name, much) in enumerate(RUNS):
        a = load("%s/%s.png" % (folder, name))
        cuts, floor = split(a, 6, 0.1), rows_of(a)[1]
        tall = max(np.ptp(rows_of(cut)) for cut in cuts)
        for i, cut in enumerate(cuts):
            place(out[row * CELL_H:(row + 1) * CELL_H, i * CELL_W:(i + 1) * CELL_W], regrid(cut[:floor], (bottom - top) * much / float(tall), 40), FOOT)
    Image.fromarray(out).save(target)


ACTS = ("rise", "air", "dive", "dash", "spin", "land", "gather", "final")
DEFENDS = ("block", "evade")


def acts(folder, target, fighting, names=ACTS):
    """첫 사람의 키를 싸움 시트의 겨눔과 맞추고 버린다. pack.json: {"dash": {"scale": 1.0, "shift": [0, 6, 0, 0], "lift": [0, 0, 0, 0]}}"""
    notes = json.load(open(folder + "/pack.json", encoding="utf-8")) if os.path.exists(folder + "/pack.json") else {}
    guard = rows_of(load(fighting)[:CELL_H, :CELL_W])
    out = np.zeros((CELL_H * len(names), CELL_W * 4, 4), "uint8")
    for row, name in enumerate(names):
        a, note = load("%s/%s.png" % (folder, name)), notes.get(name, {})
        cuts = split(a, 5, 0.1)
        head, floor = rows_of(cuts[0]), rows_of(cuts[0])[1]
        scale = (guard[1] - guard[0]) / float(head[1] - head[0]) * note.get("scale", 1.0)
        for i, cut in enumerate(cuts[1:]):
            low = rows_of(cut)[1]
            piece = regrid(cut[:max(low, floor)], scale, 40)
            cell = np.zeros((CELL_H, CELL_W, 4), "uint8")
            lift = note.get("lift", [0] * 4)[i] - (int(round((low - floor) * scale)) if low > floor else 0)
            place(cell, piece, FOOT + lift)
            cell = np.roll(cell, note.get("shift", [0] * 4)[i], 1)
            out[row * CELL_H:(row + 1) * CELL_H, i * CELL_W:(i + 1) * CELL_W] = cell
            print(name, i + 1, "size", piece.shape[1], piece.shape[0], "gap", int(round((floor - low) * scale)))
    Image.fromarray(out).save(target)


def cells(source, target, across, down, side):
    """가장 큰 그림이 칸을 거의 채우는 한 배율로 모두 줄이고, 칸 가운데에 놓는다."""
    a = load(source)
    h, w = a.shape[0] / float(down), a.shape[1] / float(across)
    cuts = []
    for r in range(down):
        band = a[int(r * h):int((r + 1) * h)]
        cuts += [trim(cut) for cut in (split(band, across, 0.02) if down == 1 else [band[:, int(c * w):int((c + 1) * w)] for c in range(across)])]
    scale = (side - 2) / float(max(max(cut.shape[:2]) for cut in cuts))
    out = np.zeros((side * down, side * across, 4), "uint8")
    for i, cut in enumerate(cuts):
        small = regrid(cut, scale, 48)
        ph, pw = small.shape[:2]
        y, x = i // across * side + (side - ph) // 2, i % across * side + (side - pw) // 2
        out[y:y + ph, x:x + pw] = small
    Image.fromarray(out).save(target)


def trim(a):
    ys, xs = np.where(a[..., 3] > 127)
    return a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]


def single(source, target, dots, colors, enlarge, by_width):
    a = trim(load(source))          # 아래 끝이 곧 땅이 되게 빈 테두리를 버린다
    small = regrid(a, dots / float(a.shape[1] if by_width else a.shape[0]), colors)
    im = Image.fromarray(small)
    if enlarge > 1:
        im = im.resize((im.width * enlarge, im.height * enlarge), Image.Resampling.NEAREST)
    im.save(target)
    print(target.split("/")[-1].encode("ascii", "replace"), im.size)


if __name__ == "__main__":
    kind, source, target = sys.argv[1:4]
    if kind == "sheet":
        sheet(source, target, sys.argv[4] if len(sys.argv) > 4 else None)
    elif kind == "bust":
        single(source, target, int(sys.argv[4]) if len(sys.argv) > 4 else 190, int(sys.argv[5]) if len(sys.argv) > 5 else 64, 6, False)
    elif kind == "life":
        life(source, target)
    elif kind == "stride":
        stride(source, target)
    elif kind == "run":
        run(source, target, sys.argv[4])
    elif kind == "talk":
        talk(source, target, sys.argv[4])
    elif kind == "acts":
        acts(source, target, sys.argv[4])
    elif kind == "defend":
        acts(source, target, sys.argv[4], DEFENDS)
    elif kind == "strip":
        strip(source, target, int(sys.argv[4]), int(sys.argv[5]), int(sys.argv[6]))
    elif kind == "cells":
        cells(source, target, int(sys.argv[4]), int(sys.argv[5]), int(sys.argv[6]))
    elif kind == "beast":
        beast(source, target, int(sys.argv[4]))
    elif kind == "fx":              # 격자를 지키려고 빈 테두리를 자르지 않고 칸마다 따로 줄인다
        fine = int(sys.argv[4]) if len(sys.argv) > 4 else 1
        for name in sorted(os.listdir(source)):
            a = load(os.path.join(source, name))
            h, w = a.shape[0] // 2, a.shape[1] // 4
            out = Image.new("RGBA", (256 * fine, 170 * fine))
            for i in range(8):
                r, c = divmod(i, 4)
                cell = a[r * h:r * h + h, c * w:c * w + w]
                if (cell[..., 3] > 127).sum() > 200:
                    small = Image.fromarray(regrid(cell, 64.0 * fine / w, 16 * fine))
                    out.paste(small, (c * 64 * fine, r * 85 * fine))
            out.save(os.path.join(target, name))
            print(name, out.size)
    elif kind == "layer":
        single(source, target, int(sys.argv[4]), 96, 1, target.endswith("floor.png"))
    elif kind == "props":           # 한 줄로 늘어놓은 소품을 낱장으로: props <원본> <폴더> <배율> 이름 이름 ...
        a, names = load(source), sys.argv[5:]
        for name, cut in zip(names, split(a, len(names), 0.05)):
            out = regrid(trim(cut), float(sys.argv[4]), 64)
            Image.fromarray(out).save("%s/%s.png" % (target, name))
            print(name, out.shape[1], out.shape[0])
