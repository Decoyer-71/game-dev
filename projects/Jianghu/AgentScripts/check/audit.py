# -*- coding: utf-8 -*-
"""정립한 제작 방식을 어긴 것을 전수로 찾는다. 어긋남이 하나라도 있으면 1 로 끝난다.

  python AgentScripts/check/audit.py               전부 (약 10초)
  python AgentScripts/check/audit.py 물건 사람      그 갈래만 — 물건 · 사람 · 이야기 · 이름
  python AgentScripts/check/audit.py --list        예외로 넘긴 것까지 보인다

정당한 예외는 exceptions.txt 에 이유와 함께 적는다. 쓰이지 않게 된 예외도 어긋남으로 센다.
시험은 test_audit.py — 일부러 심은 결함을 이 검사가 잡는지 본다. 규칙을 고치면 거기에도 한 줄을 더한다.
세는 법은 게임 코드를 따른다: FieldStage.cs · PaintedSet.cs(물건) · DotActor.cs · DotSheet.cs(사람) · StoryPlayer.cs(이야기).
"""
import argparse
import fnmatch
import glob
import io
import os
import re
import sys
import time
from concurrent.futures import ProcessPoolExecutor

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
GAME = os.path.dirname(os.path.dirname(HERE))
RES = 'Assets/Resources/'
STORY = RES + 'Story/'
HEROES_RUN = '달리는 그림'


class Tree:
    """게임 폴더. overlay 를 주면 거기 있는 파일이 먼저고, overlay/_없음.txt 에 적힌 것은 없는 셈 친다(시험용 사본)."""
    def __init__(self, overlay=None):
        self.over = overlay
        gone = os.path.join(overlay, '_없음.txt') if overlay else ''
        self.gone = set(io.open(gone, encoding='utf-8').read().split('\n')) if gone and os.path.exists(gone) else set()

    def path(self, name):
        if name in self.gone:
            return None
        for base in ([self.over] if self.over else []) + [GAME]:
            full = os.path.join(base, name)
            if os.path.exists(full):
                return full
        return None

    def has(self, name):
        return self.path(name) is not None

    def text(self, name):
        full = self.path(name)
        return io.open(full, encoding='utf-8-sig').read().replace('\r\n', '\n') if full else ''

    def list(self, pattern):
        names = set()
        for base in ([self.over] if self.over else []) + [GAME]:
            names |= {os.path.relpath(p, base).replace('\\', '/') for p in glob.glob(os.path.join(glob.escape(base), pattern), recursive=True)}
        return sorted(names - self.gone)


class Book:
    """찾은 것을 모은다."""
    def __init__(self):
        self.found, self.counted = [], {}

    def bad(self, rule, what, where, why):
        self.found.append((rule, what, where, why))

    def count(self, name, amount):
        self.counted[name] = amount


# ─────────────── 읽기 ───────────────

class Block:
    def __init__(self, name, line):
        self.name, self.line, self.keys, self.body = name, line, [], []

    def get(self, key, other=''):
        return next((v for k, v in reversed(self.keys) if k == key), other)

    def all(self, key):
        return [v for k, v in self.keys if k == key]


def blocks(text):
    """TextBlocks.cs 와 같다 — 첫 빈 줄까지가 열쇠, 그 뒤가 본문."""
    out, head = [], False
    for number, raw in enumerate(text.split('\n'), 1):
        line = raw.strip()
        if line.startswith('//'):
            continue
        if line.startswith('==='):
            out.append(Block(line[3:].strip(), number))
            head = True
        elif not out:
            continue
        elif not line:
            head = False
        elif head and ':' in line:
            key, value = line.split(':', 1)
            out[-1].keys.append((key.strip(), value.strip()))
        else:
            out[-1].body.append((number, line))
    return out


def words(text):
    return [w.strip() for w in text.split(',') if w.strip()]


def lines_of(text):
    return [(n, l.strip()) for n, l in enumerate(text.split('\n'), 1) if l.strip() and not l.strip().startswith('//')]


# ─────────────── 물건 ───────────────

def shape_of(tree, name):
    """모양 파일의 (면의 수, 가로 · 세로 · 깊이)."""
    raw = open(tree.path(RES + f'Stage/Shapes/{name}.bytes'), 'rb').read()
    points, tris = np.frombuffer(raw[:8], '<i4')
    p = np.frombuffer(raw[8:8 + points * 32], '<f4').reshape(-1, 8)[:, :3]
    return tris, np.ptp(p, axis=0)


def tall_of(source):
    found = re.search(r'^TALL\b[^=\n]*=\s*([\d.]+)', source, re.M)
    return float(found.group(1)) if found else None


def check_solid(tree, book, name, where, heights):
    """그 이름으로 세우면 입체로 서는가. 게임은 모양이 없으면 옛 그림을 판으로 세운다."""
    house = f'AgentScripts/blender/houses/{name}.py'
    lack = [label for label, path in (('모양', RES + f'Stage/Shapes/{name}.bytes'), ('물감', RES + f'Stage/Models/{name}.png'), ('짓는 법', house)) if not tree.has(path)]
    if lack:
        book.bad('물건-입체', name, where, '입체가 아니다 — ' + ' · '.join(lack) + ' 없음. 2D 그림으로 서거나 아예 안 선다')
        return
    tris, size = shape_of(tree, name)
    if tris < 12 or size[2] < 0.02 * max(size[0], size[1]):
        book.bad('물건-입체', name, where, f'모양이 판이다 — 면 {tris}, 깊이 {size[2]:.3f}')
    source = tree.text(house)
    if re.search(r'def (build|grow)\b', source) is None:
        book.bad('물건-입체', name, where, '짓는 파일에 build 나 grow 가 없다')
    if re.search(r'burning\(|blaze\(', source) and not tree.has(RES + f'Stage/Fires/{name}.txt'):
        book.bad('물건-불', name, where, '불을 피운다고 지었는데 불꽃 자리(Stage/Fires)가 없다 — 다시 짓는다')
    tall = tall_of(source)
    far = [h for h in heights if tall and not 0.5 <= h / tall <= 2.0]
    if far:
        book.bad('물건-크기', name, where, f'지은 키 {tall}m 를 {min(far):.2f}~{max(far):.2f}m 로 세운다 — 도트 칸의 크기가 사람과 달라진다')


def flames_in_mesh(tree, name):
    """살아 움직이는 불꽃 대신 모양으로 굳힌 불길."""
    source = tree.text(f'AgentScripts/blender/houses/{name}.py')
    source = re.sub(r'(?m)#.*$', '', source)
    return not re.search(r'burning\(|blaze\(', source) and re.search(r'(lathe|flame|cone|quad)\([^\n]*[\'"]fire[\'"]', source) and re.search(r'불(?!상|당|교|탑|단)|화로|횃|화톳', source.split('"""')[1] if '"""' in source else '')


def check_things(tree, book):
    uses = {}                                                     # 이름 → [(어디, 높이)]

    def use(name, where, height=None):
        uses.setdefault(name, []).append((where, height))

    # 1. 마을 땅 — 글자(칸마다 하나) · 세움 · 둘레
    fields = tree.list(STORY + 'field/*.txt')
    for path in fields:
        where = path[len(STORY):]
        for number, line in lines_of(tree.text(path)):
            w = line.split()
            if line == '지도':
                break
            if w[0] == '글자' and len(w) > 4:
                for name in w[3].split('|'):
                    use(name, f'{where}:{number}', float(w[4]))
            elif w[0] == '세움':
                use(w[1], f'{where}:{number}', float(w[4]))
            elif w[0] == '둘레':
                for name in w[1].split('|'):
                    use(name, f'{where}:{number}', float(w[2]))
    # 2. 이야기 · 들판 · 문파가 땅에 놓는 것
    for path in tree.list(STORY + '*.txt'):
        if os.path.basename(path) in ('items.txt', 'keepsakes.txt'):       # 거기의 그림은 장비 아이콘이다
            continue
        for b in blocks(tree.text(path)):
            if b.get('그림'):
                w = b.get('그림').split()
                if tree.has(RES + f'Dots/Beasts/{w[0]}.png'):     # 짐승은 도트로 살아 움직인다(FieldView · Critter.Knows)
                    continue
                use(w[0], f'{path[len(STORY):]}:{b.line} {b.name}', float(w[1]) if len(w) > 1 else 0.8)
    # 3. 코드가 세우는 것 — 의자 · 상 · 열린 궤짝
    for path in tree.list('Assets/Scripts/Unity/**/*.cs'):
        text = tree.text(path)
        for found in re.finditer(r'\b(?:Thing|Stand|Model)\(\s*(?:[\w.]+,\s*)*"([a-z]\w*)"[^;\n]*?(?:,\s*([\d.]+)f)?[,)]|\(\s*"([a-z][a-z0-9_]*)"\s*,\s*([\d.]+)f\s*\)\s*\}', text):
            name, height = found.group(1) or found.group(3), found.group(2) or found.group(4)
            use(name, f'{os.path.basename(path)}:{text[:found.start()].count(chr(10)) + 1}', float(height) if height else None)
    # 4. 이야기 무대의 그림 — models.txt 가 모델로 잇는다. 이어짐 은 언제나 그림이다(PaintedSet.Stand)
    models, layers, flat = {}, 0, 0
    for number, line in lines_of(tree.text(RES + 'Stage/Sets/models.txt')):
        if '=' in line:
            left, right = line.split('=', 1)
            models[left.strip()] = (right.split()[0], float(right.split()[1]) if len(right.split()) > 1 else 1.0, number)
    drawn = set()
    for path in tree.list(RES + 'Stage/Sets/*/set.txt'):
        stage = path.split('/')[-2]
        base = stage.split('_')[0]
        for number, line in lines_of(tree.text(path)):
            w = line.split()
            if w[0] in ('손님', '점소이') and not tree.has(RES + f"Dots/Patrons/{'seated' if w[0] == '손님' else 'waiter'}.png"):
                book.bad('무대-그림', w[0], f'Sets/{stage}/set.txt:{number}', '손님의 그림이 없다')
            if w[0] != '그림':
                continue
            layers += 1
            own = f'{stage}/{w[1]}'
            key = own if '_' not in stage or own in models else f'{base}/{w[1]}'
            drawn.add(key)
            where = f'Sets/{stage}/set.txt:{number}'
            if (key not in models or '이어짐' in w) and not tree.has(RES + f'Stage/Sets/{stage}/{w[1]}.png') and not tree.has(RES + f'Stage/Sets/{base}/{w[1]}.png'):
                book.bad('무대-그림', own, where, '그림 파일도 모델도 없다 — 게임이 건너뛴다')
            if key in models and '이어짐' not in w:
                use(models[key][0], where, float(w[5]) * models[key][1])
            else:
                flat += 1
                book.bad('무대-입체', own, where, '2D 그림으로 선다 — models.txt 에 모델을 잇는다' if key not in models else '이어짐 이 붙어 모델을 쓰지 않는다')
    for key, (name, _, number) in models.items():
        if key not in drawn:
            book.bad('무대-입체', key, f'Sets/models.txt:{number}', '아무 무대도 쓰지 않는 줄이다')
    for name, spots in sorted(uses.items()):
        where = spots[0][0] + (f' 외 {len(spots) - 1}곳' if len(spots) > 1 else '')
        check_solid(tree, book, name, where, [h for _, h in spots if h])
    # 5. 지어 둔 것 전부 — 반쪽짜리가 없는가
    made = {os.path.basename(p)[:-3] for p in tree.list('AgentScripts/blender/houses/*.py') if not os.path.basename(p).startswith(('parts', '__'))}
    shapes = {os.path.basename(p)[:-6] for p in tree.list(RES + 'Stage/Shapes/*.bytes')}
    skins = {os.path.basename(p)[:-4] for p in tree.list(RES + 'Stage/Models/*.png')}
    for name in sorted((made | shapes | skins) - set(uses)):
        lack = [label for label, group in (('짓는 법', made), ('모양', shapes), ('물감', skins)) if name not in group]
        if lack:
            book.bad('물건-입체', name, 'AgentScripts/blender/houses', '반쪽만 있다 — ' + ' · '.join(lack) + ' 없음')
    for name in sorted(made):
        if flames_in_mesh(tree, name):
            book.bad('물건-불', name, f'houses/{name}.py', '불길을 모양으로 굳혔다 — m.burning() 이나 m.blaze() 로 살아 있는 불꽃을 쓴다')
    book.count('세우는 물건(가짓수)', len(uses))
    book.count('무대에 세우는 그림(장)', layers)
    book.count('그중 2D 로 서는 것(장)', flat)
    book.count('지어 둔 모델', len(made))


# ─────────────── 사람 ───────────────

CELL_W, CELL_H = 256, 176                                         # 시트는 두 배로 굽는다. 한 칸 128×88 도트
STAND, GUARD, WALK = 5, 0, 6


def body_height(cell):
    """발끝에서 정수리까지(도트). 창끝과 칼끝은 가늘어서 8도트 넘게 이어진 줄부터 몸으로 본다."""
    run = np.cumsum(np.pad(cell.astype(np.int32), ((0, 0), (1, 0))), axis=1)
    wide = ((run[:, 16:] - run[:, :-16]) == 16).any(1)
    rows, foot = np.where(wide)[0], np.where(cell.any(1))[0]
    return (foot[-1] - rows[0] + 1) / 2 if len(rows) else 0.0


def measure(job):
    """(경로, [(이름, 줄, 칸 수)]) → 줄마다 (키, 빈 칸 수, 다리의 움직임)."""
    path, wanted = job
    sheet = np.array(Image.open(path).convert('RGBA'))[..., 3] > 40
    out = {}
    for name, row, count in wanted:
        if (row + 1) * CELL_H > sheet.shape[0]:
            continue
        cells = [sheet[row * CELL_H:(row + 1) * CELL_H, i * CELL_W:(i + 1) * CELL_W] for i in range(count)]
        legs = [c[110:] for c in cells]
        out[name] = (float(np.median([body_height(c) for c in cells])), sum(not c.any() for c in cells), float(np.mean([(legs[i] != legs[(i + 1) % count]).sum() for i in range(count)])))
    return path, out


FIGHTING = (('겨눔', 0, 10), ('베기', 1, 12), ('찌르기', 2, 12), ('맞기', 3, 8), ('점프', 4, 8))


def frozen(path):
    """싸움 줄 가운데 한 장만 늘어놓은 것. 서리가 이 채로 싸움에 들어가 서서 미끄러졌다(2026-12-26)."""
    sheet = np.array(Image.open(path).convert('RGBA'))
    return path, [name for name, row, count in FIGHTING
                  if len({sheet[row * CELL_H:(row + 1) * CELL_H, i * CELL_W:(i + 1) * CELL_W].tobytes() for i in range(count)}) < 2]


def strollers(tree):
    text = tree.text('Assets/Scripts/Unity/Stage/DotSheet.cs')
    found = re.search(r'Strollers = new HashSet<string> \{(.*?)\}', text, re.S)
    return set(re.findall(r'"([^"]+)"', found.group(1))) if found else set()


def looks(tree):
    """모습 → 그 모습을 부르는 곳들. 짐승(키가 적힌 사람)은 따로 낸다."""
    people, beasts, heroes = {}, {}, set()
    for name in ('people', 'foes', 'companions', 'heroes', 'folk'):
        for b in blocks(tree.text(STORY + name + '.txt')):
            where = f'{name}.txt:{b.line} {b.name}'
            look = b.get('모습', b.name if name == 'folk' else '')
            if not look:
                continue
            (beasts if name == 'folk' and b.get('키') else people).setdefault(look, []).append(where)
            if name == 'heroes':
                heroes.add(look)
                for dress in b.all('차림'):
                    own = dress.split('/')[1].strip()
                    people.setdefault(own, []).append(where)
                    heroes.add(own)
    return people, beasts, heroes


def check_people(tree, book):
    people, beasts, heroes = looks(tree)
    smooth = heroes | {b.get('모습') for b in blocks(tree.text(STORY + 'companions.txt'))}     # 늘 보는 사람들 — 베기와 찌르기가 촘촘하다
    stroll = strollers(tree)
    dots = RES + 'Dots/'
    jobs, plan = [], {}
    for look in people:
        sheet = tree.path(dots + look + '.png')
        if sheet:
            jobs.append((sheet, [('서기', STAND, 6), ('싸움', GUARD, 10), ('걷기', WALK, 8), ('앞', 8, 6), ('뒤', 9, 6), ('비낀 앞', 10, 6), ('비낀 뒤', 11, 6)]))
        lone, life = tree.path(dots + f'Walk/{look}.png'), tree.path(dots + f'Life/{look}.png')
        own = (lone, 0, 'Walk/') if lone else (life, 1, 'Life/') if life and look in stroll else None      # DotSheet.Stroll 의 차례
        if own:
            jobs.append((own[0], [('걸음', own[1], 6)]))
        run = tree.path(dots + f'Run/{look}.png') or tree.path(dots + f'Run/{look.split("_")[0]}.png')
        if run:
            jobs.append((run, [('달리기', 0, 6)]))
        plan[look] = (sheet, own, run)
    unique = {}
    for path, wanted in jobs:
        unique.setdefault(path, []).extend(w for w in wanted if w not in unique.get(path, []))
    with ProcessPoolExecutor(6) as pool:
        sizes = dict(pool.map(measure, unique.items(), chunksize=4))

    fighters = {b.get('모습'): f'{name}.txt:{b.line} {b.name}' for name in ('foes', 'companions', 'heroes') for b in blocks(tree.text(STORY + name + '.txt')) if b.get('모습')}
    sheets = {plan[look][0]: look for look in fighters if look in plan and plan[look][0]}
    with ProcessPoolExecutor(6) as pool:
        for path, rows in pool.map(frozen, sheets, chunksize=4):
            if rows:
                book.bad('사람-싸움', sheets[path], fighters[sheets[path]], '싸우는 줄이 선 그림 한 장이다 — ' + ' · '.join(rows))

    for look, (sheet, own, run) in sorted(plan.items()):
        where = people[look][0] + (f' 외 {len(people[look]) - 1}곳' if len(people[look]) > 1 else '')
        if not sheet:
            book.bad('사람-그림', look, where, '도트 시트가 없다 — 다른 사람의 그림으로 대신 선다')
            continue
        rows = sizes[sheet]
        parts = {'싸움': rows['싸움'][0]}
        if own:
            parts['걸음'] = sizes[own[0]]['걸음'][0]
            tall, empty, moving = sizes[own[0]]['걸음']
        elif '걷기' in rows:
            parts['걷기'] = rows['걷기'][0]
            tall, empty, moving = rows['걷기']
        else:
            tall, empty, moving = 0, 6, 0
        if empty:
            book.bad('사람-걷기', look, where, '걷는 도트가 없다 — 선 채로 미끄러진다' if empty >= 6 else f'걷는 줄에 빈 칸이 {empty}개다 — 걷다가 몸이 사라진다')
        elif moving < 60:
            book.bad('사람-걷기', look, where, f'걷는 줄의 다리가 움직이지 않는다(장마다 {moving:.0f}칸) — 선 그림을 늘어놓은 줄이다')
        for way in ('앞', '뒤', '비낀 앞', '비낀 뒤'):
            if way in rows:
                parts['걷기 ' + way] = rows[way][0]
        stand = rows['서기'][0]
        off = [f'{name} {tall:.0f}' for name, tall in parts.items() if tall and abs(tall / stand - 1) > 0.10]
        if off:
            book.bad('사람-키', look, where, f'서기 {stand:.0f}도트인데 ' + ' · '.join(off) + ' — 동작이 바뀔 때 몸이 커지거나 줄어든다')
        if look in heroes:
            if not run:
                book.bad('사람-달리기', look, where, HEROES_RUN + '(Dots/Run)이 없다')
            elif sizes[run]['달리기'][1]:
                book.bad('사람-달리기', look, where, HEROES_RUN + '에 빈 칸이 있다')
        if look in smooth and not tree.has(dots + f'Swing/{look}.png'):
            book.bad('사람-베기', look, where, '사이 장이 든 베기·찌르기(Dots/Swing)가 없다 — 이 사람만 뚝뚝 끊겨 보인다. pack_swing.py')
        reliefs = [look] + ([own[2] + look] if own else []) + (['Run/' + os.path.basename(run)[:-4]] if run and look in heroes else [])
        reliefs += [f'{d}/{look}' for d in ('Defend', 'Acts', 'Strike', 'Swing') if tree.has(dots + f'{d}/{look}.png')] + ([f'Life/{look}'] if tree.has(dots + f'Life/{look}.png') and not (own and own[2] == 'Life/') else [])
        flat = [r for r in reliefs if not tree.has(RES + f'Relief/{r}.png')]
        if flat:
            book.bad('사람-굴곡', look, where, '얕은 돋을새김(Relief)이 없다 — ' + ' · '.join(flat) + '. give_relief.py 로 뽑는다')
    for b in blocks(tree.text(STORY + 'companions.txt')):          # 함께 걷는 사람은 앞뒤로도 걷고 달리고 앉고 먹고 곁에서 잔다(bake_mates.py)
        look, where = b.get('모습'), f'companions.txt:{b.line} {b.name}'
        lacks = [name for name, file in (('앞뒤 걸음', f'Dots/Way/{look}'), ('달리기', f'Dots/Run/{look}'), ('몸짓', f'Dots/Talk/{look}'), ('먹기', f'Dots/Eat/{look}'), ('가부좌', f'Dots/Lotus/{look}'), ('눕기', f'Rest/nap_{look}')) if not tree.has(RES + file + '.png')]
        lacks += [f'{d} 의 굴곡' for d in ('Way', 'Run', 'Eat') if tree.has(RES + f'Dots/{d}/{look}.png') and not tree.has(RES + f'Relief/{d}/{look}.png')]
        if lacks:
            book.bad('사람-동료', look, where, '함께 다닐 그림이 없다 — ' + ' · '.join(lacks))
    for kind, spots in sorted(beasts.items()):
        for need in (dots + f'Beasts/{kind}.png', RES + f'Relief/Beasts/{kind}.png'):
            if not tree.has(need):
                book.bad('사람-그림', kind, spots[0], '짐승의 그림이 없다 — ' + need[len(RES):])
    crowd = {}
    for path in tree.list(STORY + 'field/*.txt'):                  # 이름 없는 행인은 마을 그림(Life) 한 장으로 산다
        for number, line in lines_of(tree.text(path)):
            if line == '지도':
                break
            if line.startswith('행인 '):
                crowd.setdefault(line.split()[1], f'{os.path.basename(path)}:{number}')
    for look, where in sorted(crowd.items()):
        lacks = [name for name, file in (('마을 그림', f'Dots/Life/{look}'), ('굴곡', f'Relief/Life/{look}')) if not tree.has(RES + file + '.png')]
        if lacks:
            book.bad('사람-행인', look, where, '행인의 그림이 없다 — ' + ' · '.join(lacks))
    book.count('사람의 모습', len(people))
    book.count('행인', len(crowd))
    book.count('짐승', len(beasts))
    return people


# ─────────────── 이야기 ───────────────

SITTING = ('찻잔', '식사', '앉음')                                 # 앉은 그림이라 깔고 앉을 것이 있어야 한다
ME = '나'
PICKED, PARTY = re.compile(r'동료:([^,]+), !대기:\1$'), 2          # 「함께 걷고, 쉬고 있지 않다」 — 그런 사람은 둘까지다(Companion.MaxParty)


class Scene:
    def __init__(self, path, b):
        self.where, self.name, self.stage, self.place = f'{path}:{b.line} {b.name}', b.name, b.get('배경'), b.get('장소')
        self.inplace, self.waiting, self.file = b.get('무대') == '그대로', words(b.get('사람')), path
        self.line, self.when, self.talker, self.kin = b.line, b.get('조건'), b.get('말동무'), b.get('사이')
        self.steps = [self.step(n, l) for n, l in b.body]

    @staticmethod
    def step(number, line):
        """(줄, 조건, 갈래, 값들)"""
        if line[0] == '*':
            return number, '', '고름', [line.rsplit('->', 1)[1].strip()]
        when, kind = '', '말'
        if line[0] == '>':
            kind, line = '', line[1:].strip()
        found = re.match(r'\[([^\]]*)\]\s*', line)
        if found:
            when, line = found.group(1), line[found.end():]
        if kind == '말':
            who = re.match(r'^([^:「」"“”.?!,…]{1,12}):\s', line)
            return number, when, '말', [who.group(1).strip() if who else '']
        name, _, rest = line.partition(' ')
        return number, when, name, [p.strip() for p in rest.split('/')]


def opposite(when):
    return when[1:] if when.startswith('!') else '!' + when


class Walk:
    """장면을 게임이 하는 차례대로 따라간다. 조건이 붙은 연기는 맞을 때와 안 맞을 때를 다 가 본다."""
    STAGING = {'자세', '등장', '퇴장', '사라짐', '앉음', '몸짓', '놓음', '다가감', '바라봄', '함께걸음'}

    def __init__(self, tree, book, scenes, people, places, folk, heroes):
        self.tree, self.book, self.scenes, self.people, self.places, self.folk = tree, book, scenes, people, places, folk
        self.seen, self.told, self.steps = set(), set(), 0
        self.mine = heroes                                        # 장 파일 → 그 장의 주인공이 입는 모습들

    def bad(self, rule, scene, number, who, why):
        key = (rule, scene.name, number, why)
        if key not in self.told:
            self.told.add(key)
            self.book.bad(rule, who, f'{scene.file}:{number} {scene.name}', why)

    def run(self, entry):
        stage = entry.stage or self.places.get(entry.place, '')
        todo = [(entry.name, 0, stage, entry.inplace, frozenset({ME} | set(entry.waiting)) | self.soon(entry, 0), frozenset(), frozenset(), True, frozenset())]
        while todo:
            state = todo.pop()
            if state in self.seen:
                continue
            self.seen.add(state)
            todo += self.step(*state)

    def soon(self, scene, at, before=frozenset(), known=frozenset()):
        """막이 오를 때 이미 서 있는 사람 — StoryRunner.Soon 과 같다. 곧(네 마디 안에) 말할 사람과, 앞에 있었고 이 장면에서 말하는 사람."""
        there, late, heard = set(), set(), 0
        for _, when, kind, args in scene.steps[at:]:
            if kind == '고름' or (kind in ('배경', '장막', '장면') and not when):
                break
            if when and opposite(when) in known:
                continue
            if kind == '말':
                heard += 1
                if args[0] and args[0] not in late and args[0] in self.people and (heard <= 4 or args[0] in before):
                    there.add(args[0])
            elif kind in ('등장', '합류'):
                late.add(args[0])
        return frozenset(there)

    def enter(self, name, stage, field, here, seated, gone, setup, known):
        """다음 장면으로. 배경이 바뀌면 무대를 새로 차린다."""
        scene = self.scenes.get(name)
        if scene is None:
            return []
        new = scene.stage or (self.places.get(scene.place, stage) if scene.place else stage)
        if new != stage:
            field, here, seated, gone, setup = False, frozenset({ME}) | self.soon(scene, 0, here, known), frozenset(), frozenset(), True
        return [(name, 0, new, field, here, seated, gone, setup, known)]

    def step(self, name, at, stage, field, here, seated, gone, setup, known):
        scene = self.scenes[name]
        self.steps += 1
        if at >= len(scene.steps):
            return []
        number, when, kind, args = scene.steps[at]
        after = lambda **new: [(name, at + 1, stage, new.get('field', field), new.get('here', here), new.get('seated', seated), new.get('gone', gone), new.get('setup', setup), new.get('known', known))]
        if kind == '고름':
            return [s for _, _, k, a in scene.steps[at:] if k == '고름' for s in self.enter(a[0], stage, field, here, seated, gone, False, known)]
        if when and (kind in self.STAGING or kind in ('장면', '말', '배경', '전투', '비무', '단체전', '단체비무')):
            if opposite(when) in known:
                return after()
            if when not in known and PICKED.match(when) and sum(1 for one in known if PICKED.match(one)) >= PARTY:
                return after()                                     # 나설 사람은 둘뿐이다. 둘이 이미 섰으면 이 사람은 쉬고 있다
            if when not in known:                                  # 두 갈래로 나뉜다. 이 조건은 이 이야기 안에서 바뀌지 않는다고 본다
                return after(known=known | {opposite(when)}) + [(name, at, stage, field, here, seated, gone, setup, known | {when})]
        elif when:
            return after()
        who = args[0]
        if kind == '말':
            return after(here=here | ({who} if who and who not in gone else set()), setup=False)
        if kind == '장면':
            return self.enter(who, stage, field, here, seated, gone, setup, known)
        if kind in ('전투', '비무', '단체전', '단체비무', '낚시'):
            new = (False if kind != '낚시' else field, frozenset({ME}), frozenset(), frozenset(), True) if kind != '낚시' else (field, here, seated, gone, False)
            return [s for target in args[1:3] for s in self.enter(target, stage, field if kind == '낚시' or field else new[0], *new[1:], known)]
        if kind == '배경':                                          # 장면 한가운데에서 자리를 옮긴다. 무대를 새로 차린다
            return [(name, at + 1, who, False, frozenset({ME}) | self.soon(scene, at + 1, here, known), frozenset(), frozenset(), True, known)]
        if kind in ('장막', '차림', '오프닝') and not field:
            return after(here=frozenset({ME}), seated=frozenset(), gone=frozenset(), setup=True)
        if kind not in self.STAGING:
            return after()
        return self.act(scene, number, kind, args, stage, field, here, seated, gone, setup, after)

    def act(self, scene, number, kind, args, stage, field, here, seated, gone, setup, after):
        if kind == '함께걸음':
            return after(seated=frozenset())
        who = args[1] if kind == '놓음' else args[0]
        what = args[1] if len(args) > 1 else ''
        look = self.people.get(who, '')
        forms = self.mine.get(scene.file, ()) if who == ME else (look,) if look else ()
        lacking = lambda folder, tail='': [f for f in forms if not self.tree.has(RES + f'Dots/{folder}/{f}{tail}.png')]
        if field:                                                 # 마을에서는 곁에 있는 사람만 몸짓을 한다
            if who != ME and who not in here and look not in self.folk.get(scene.place, ()):
                self.bad('이야기-없는 사람', scene, number, who, f'「{kind}」 — 이 마을의 그 자리에 없는 사람이다. 아무 일도 일어나지 않는다')
            return after()
        if kind == '등장':
            return after(here=here | {who}, gone=gone - {who})
        if kind in ('퇴장', '사라짐'):
            return after(here=here - {who}, seated=seated - {who}, gone=gone | {who})
        for one in {who} | ({what} if kind == '다가감' else set()):
            if one not in here and not setup:
                self.bad('이야기-없는 사람', scene, number, one, f'「{kind}」 — ' + ('나간 사람이' if one in gone else '등장하지 않은 사람이') + ' 갑자기 서 있다. 먼저 등장시킨다')
        here, gone = here | {who}, gone - {who}
        if kind == '앉음':
            if what == '옥좌':
                if not re.search(r'^옥좌 ', self.tree.text(RES + f'Stage/Sets/{stage}/set.txt'), re.M):
                    self.bad('이야기-자리', scene, number, who, f'배경 {stage} 에 옥좌의 자리가 없다')
                bare = lacking('Talk', '_옥좌')
                if bare and (who != ME or len(bare) == len(forms)):
                    self.bad('이야기-자리', scene, number, who, f'옥좌에 앉은 그림이 없다 — {" · ".join(bare)}')
            elif lacking('Talk') and not (what == '바닥' and not lacking('Lotus')):
                self.bad('이야기-몸짓 그림', scene, number, who, f'앉은 그림(Dots/Talk)이 없다 — {" · ".join(lacking("Talk"))}. 선 채로 남는다')
            return after(here=here, gone=gone, seated=seated | {who})
        if kind == '몸짓':
            if what in SITTING:
                if who not in seated:
                    self.bad('이야기-자리', scene, number, who, f'「{what}」 앞에 자리가 없다 — 빈 데서 걸상이 솟는다. 먼저 「앉음」')
                seated = seated | {who}
            elif what not in ('좌선',):
                seated = seated - {who}
            folder = None if what in ('베기', '맞음', '뽑기') else 'Lotus' if what == '좌선' else 'Talk'
            if folder and lacking(folder):
                self.bad('이야기-몸짓 그림', scene, number, who, f'「{what}」 — 그림(Dots/{folder})이 없어 아무 일도 일어나지 않는다: {" · ".join(lacking(folder))}')
        elif kind in ('자세', '다가감'):
            seated = seated - {who}
        return after(here=here, gone=gone, seated=seated)


def check_mates(tree, book, scenes):
    """영입한 동료가 남의 이야기에 '동료가 아닌 사람'으로 나오지 않는가. 동료인지 묻지 않고 그 사람을 세우거나 말하게 하는 줄을 짚는다."""
    homes = {b.name: b.get('인연') for b in blocks(tree.text(STORY + 'folk.txt'))}
    mates = [b.name for b in blocks(tree.text(STORY + 'companions.txt')) if not b.get('영입').startswith('이야기')]
    roots = [s for s in scenes.values() if s.when or s.place or s.talker]
    met, told = 0, set()
    for root in roots:
        todo, seen = [(root.name, frozenset(m for m in mates if '동료:' + m in root.when or f'!{m}_이음' in root.when))], set()        # 아직 안 만난 사람은 영입할 수도 없다
        while todo:
            name, asked = todo.pop()
            scene = scenes.get(name)
            if scene is None or (name, asked) in seen:
                continue
            seen.add((name, asked))
            if scene is not root:
                asked = asked | {m for m in mates if '동료:' + m in scene.when}
            asked = asked | {m for m in mates if any('동료:' + m in when for _, when, _, _ in scene.steps)}      # 갈래를 나누었다
            for number, when, kind, args in [(scene.line, '', '등장', [one]) for one in scene.waiting] + scene.steps:
                if kind in ('장면', '고름'):
                    todo.append((args[0], asked | {m for m in mates if '동료:' + m in when}))
                elif kind in ('전투', '비무', '단체전', '단체비무'):
                    todo += [(one, asked) for one in args[1:3]]
                who = args[0] if kind in ('말', '등장') else ''
                if who not in mates:
                    continue
                met += 1
                if who not in asked and '동료:' + who not in when and homes.get(root.talker) != who and (scene.name, who) not in told:
                    told.add((scene.name, who))
                    book.bad('동료-자리', f'{who} · {scene.name}', f'{scene.file}:{number} {scene.name}', f'「{kind}」 — 동료가 된 뒤에도 그대로 나온다. 조건에 「!동료:{who}」 를 달거나 「[동료:{who}]」 갈래를 나눈다. 동료여도 맞는 말이면 까닭을 exceptions.txt 에 적는다')
    book.count('동료가 나오는 줄', met)


def check_story(tree, book):
    people = {b.name: b.get('모습') for b in blocks(tree.text(STORY + 'people.txt'))}
    places = {b.name: b.get('배경', '들') for b in blocks(tree.text(STORY + 'places.txt'))}
    folk = {}
    for b in blocks(tree.text(STORY + 'folk.txt')):
        folk.setdefault(b.get('장소'), set()).add(b.get('모습', b.name))
    scenes, files = {}, tree.list(STORY + 'ch*.txt')
    for path in files:
        for b in blocks(tree.text(path)):
            if b.name != '(장)':
                scenes[b.name] = Scene(os.path.basename(path), b)
    stages = {p.split('/')[-2] for p in tree.list(RES + 'Stage/Sets/*/set.txt')}
    for scene in scenes.values():
        if scene.stage and scene.stage not in stages:
            book.bad('이야기-배경', scene.stage, scene.where, '그런 무대가 없다 — 산길로 대신 선다')
    for scene in scenes.values():
        for number, _, kind, args in scene.steps:
            if kind == '배경' and args[0] not in stages:
                book.bad('이야기-배경', args[0], f'{scene.file}:{number} {scene.name}', '그런 무대가 없다 — 산길로 대신 선다')
    for place, stage in places.items():
        if stage not in stages:
            book.bad('이야기-배경', stage, f'places.txt {place}', '그런 무대가 없다 — 배경을 적지 않은 장면이 산길로 대신 선다')
    owner, heroes = {}, {}
    for b in blocks(tree.text(STORY + 'heroes.txt')):
        owner[b.get('배경')] = [b.get('모습')] + [d.split('/')[1].strip() for d in b.all('차림')]
    for path in files:
        side = next((b.get('배경') for b in blocks(tree.text(path)) if b.name == '(장)'), '')
        heroes[os.path.basename(path)] = tuple(owner.get(side) or [one for each in owner.values() for one in each])
    walk = Walk(tree, book, scenes, people, places, folk, heroes)
    for scene in scenes.values():
        if scene.place or scene.kin:                              # 곁을 걷는 사람이 찾아오는 이야기(ch60)는 장소가 없다
            walk.run(scene)
    reached = {s[0] for s in walk.seen}
    for scene in scenes.values():                                  # 들판(wilds)이나 코드가 부르는 장면
        if scene.name not in reached:
            walk.run(scene)
    check_mates(tree, book, scenes)
    book.count('장면', len(scenes))
    book.count('따라간 걸음', walk.steps)


# ─────────────── 이름 ───────────────

def literals(text, expression, depth=0):
    """식이 낼 수 있는 글자들. 변수와 함수는 같은 파일의 정의까지 따라간다."""
    plain = re.sub(r'\$?"(?:[^"\\]|\\.)*"\s*(?:==|!=)|(?:==|!=|StartsWith\(|Contains\()\s*"(?:[^"\\]|\\.)*"', ' ', expression)
    if re.search(r'"\s*\+|\+\s*"', plain):                          # 이어 붙인 이름은 자료 쪽에서 센다
        return set()
    out = set(re.findall(r'"([^"]+)"', plain))
    if depth > 2:
        return out
    for name in set(re.findall(r'\b([A-Za-z_]\w*)\b(?!\s*")', re.sub(r'"[^"]*"', ' ', plain))):
        for found in re.finditer(r'\bstring\s+' + name + r'\s*(?:\([^)]*\)\s*=>|=)([^;]*);', text):
            out |= literals(text, found.group(1), depth + 1)
    return out


def first_argument(text, start):
    depth, quote, i = 0, False, start
    while i < len(text):
        c = text[i]
        if quote:
            if c == '\\':
                i += 1
            elif c == '"':
                quote = False
        elif c == '"':
            quote = True
        elif c in '([{':
            depth += 1
        elif c in ')]}':
            if depth == 0:
                break
            depth -= 1
        elif c == ',' and depth == 0:
            break
        i += 1
    return text[start:i]


KINDS = {'Texture2D': ('.png', '.jpg'), 'AudioClip': ('.wav', '.ogg', '.mp3'), 'Material': ('.mat',), 'Shader': ('.shader',), 'TextAsset': ('.txt', '.bytes'), 'Font': ('.ttf', '.otf'), 'VideoClip': ('.mp4',), 'GameObject': ('.prefab',)}


def check_names(tree, book):
    called = 0

    def need(folder, name, kinds, rule, where, why):
        nonlocal called
        called += 1
        if not any(tree.has(RES + folder + name + k) for k in kinds):
            book.bad(rule, name, where, why)

    sounds, pictures = KINDS['AudioClip'], KINDS['Texture2D']
    for path in tree.list('Assets/Scripts/Unity/**/*.cs'):
        text = tree.text(path)
        base = os.path.basename(path)
        at = lambda spot: f'{base}:{text[:spot].count(chr(10)) + 1}'
        for pattern, folder, kinds, rule, why in (
                (r'\bSound\.(?:Play|Ambience|Narrate)\(', 'Sound/', sounds, '이름-소리', '그런 소리가 없다 — 조용히 넘어간다'),
                (r'\bDotSpell\.Cast\(', 'Stage/Fx/', pictures, '이름-이펙트', '그런 이펙트가 없다 — 아무것도 안 보인다')):
            for call in re.finditer(pattern, text):
                for name in sorted(literals(text, first_argument(text, call.end()))):
                    need(folder, name, kinds, rule, at(call.start()), why)
        if base == 'Tempo.cs':
            for found in re.finditer(r'"(\w+)", "(\w+)"\)', text):
                for name in found.groups():
                    need('Sound/', name, sounds, '이름-소리', at(found.start()), '그런 소리가 없다')
        if base == 'ArtLook.cs':
            for name in re.findall(r'\("(\w+)", "(\w+)"\)', text):
                for one in name:
                    need('Stage/Fx/', one, pictures, '이름-이펙트', base, '병기의 자국이 없다')
            for name in re.findall(r'\{ "([a-z]+)", \("', text):
                need('Stage/Fx/', name, pictures, '이름-이펙트', base, '기운의 이펙트가 없다')
            for school in re.findall(r'\{ "([가-힣]+)", new Color', text) + ['강호']:
                for part in ('베기', '피어남'):
                    need('Stage/Fx/', f'sect_{school}_{part}', pictures, '이름-이펙트', base, '문파의 이펙트가 없다')
        for call in re.finditer(r'Resources\.Load(?:Async)?<(\w+)>\(', text):
            inside = first_argument(text, call.end())
            for name in re.findall(r'^\s*"([^"]+)"\s*$', inside) if '+' not in inside else []:
                need('', name, KINDS.get(call.group(1), ('.png',)), '이름-그림', at(call.start()), f'그런 {call.group(1)} 이(가) 없다')
    for b in blocks(tree.text(STORY + 'items.txt')) + blocks(tree.text(STORY + 'keepsakes.txt')):
        need('Gear/', b.get('그림', b.name), pictures, '이름-그림', f'{b.name}:{b.line}', '장비 아이콘(Resources/Gear)이 없다')
    for name in ('heroes', 'companions'):
        for b in blocks(tree.text(STORY + name + '.txt')):
            for trait in b.all('특성') + [('/'.join(h.split('/')[1:])) for h in b.all('해제')] + b.all('제약'):
                need('Traits/', trait.split('/')[0].strip(), pictures, '이름-그림', f'{name}.txt:{b.line} {b.name}', '특성 문양(Resources/Traits)이 없다')
    for b in blocks(tree.text(STORY + 'bloom.txt')):
        if b.get('크기') == '특성':
            need('Traits/', b.name, pictures, '이름-그림', f'bloom.txt:{b.line} {b.name}', '특성 문양(Resources/Traits)이 없다')
    for b in blocks(tree.text(STORY + 'ways.txt')):          # 함께 걷는 길이 주는 특성 — 주인공: 길 / 특성 / 효과 / 풀이
        for hero, way in b.keys:
            need('Traits/', (way.split('/') + [''])[1].strip(), pictures, '이름-그림', f'ways.txt:{b.line} {b.name} · {hero}', '특성 문양(Resources/Traits)이 없다')
    speaking = set()
    for path in tree.list(STORY + 'ch*.txt'):
        for b in blocks(tree.text(path)):
            speaking |= {Scene.step(n, l)[3][0] for n, l in b.body if l[0] not in '*>'}
    for b in blocks(tree.text(STORY + 'people.txt')):
        if b.name in speaking:
            need('Portraits/', b.get('모습'), pictures, '이름-그림', f'people.txt:{b.line} {b.name}', '말하는 사람인데 대화 흉상(Portraits)이 없다')
    for number, line in lines_of(tree.text(RES + 'Music/곡목.txt')):
        if ':' in line:
            need('Music/', line.split(':')[0].strip(), sounds, '이름-소리', f'곡목.txt:{number}', '그런 곡이 없다')
    for path in tree.list(STORY + 'field/*.txt'):
        for number, line in lines_of(tree.text(path)):
            if line.startswith('소리 '):
                need('Sound/', line.split()[1], sounds, '이름-소리', f'{os.path.basename(path)}:{number}', '그런 바탕 소리가 없다')
            elif line == '지도':
                break
    for path in tree.list(RES + 'Opening/*/대본.txt'):
        folder = path[len(RES):-len('대본.txt')]
        for number, line in lines_of(tree.text(path)):
            cut = [c.strip() for c in line.split('|')]
            if len(cut) < 4:
                continue
            need(folder, cut[0], pictures, '이름-그림', f'{folder}대본.txt:{number}', '컷의 원화가 없다')
            for one in words(cut[4]) if len(cut) > 4 else []:
                need('Sound/', one.split('@')[0], sounds, '이름-소리', f'{folder}대본.txt:{number}', '그런 소리가 없다')
    book.count('부르는 이름', called)


# ─────────────── 모으기 ───────────────

CHECKS = {'물건': check_things, '사람': check_people, '이야기': check_story, '이름': check_names}
GROUPS = {'물건': ('물건-', '무대-'), '사람': ('사람-',), '이야기': ('이야기-',), '이름': ('이름-',)}


def exceptions(tree):
    """규칙 | 무엇 | 이유. 무엇에는 * 를 쓸 수 있다."""
    out = []
    for number, line in lines_of(tree.text('AgentScripts/check/exceptions.txt')):
        part = [p.strip() for p in line.split('|')]
        if len(part) < 3 or not part[2]:
            print(f'exceptions.txt:{number} 「규칙 | 무엇 | 이유」 가 아니다 — {line}')
            sys.exit(2)
        out.append((part[0], part[1], part[2], number))
    return out


def audit(groups=None, overlay=None):
    """(남은 어긋남, 예외로 넘긴 것, 센 수)"""
    tree, book = Tree(overlay), Book()
    groups = groups or list(CHECKS)
    for name in groups:
        CHECKS[name](tree, book)
    left, passed, used = [], [], set()
    allowed = exceptions(tree)
    for one in book.found:
        match = next((e for e in allowed if e[0] == one[0] and fnmatch.fnmatchcase(one[1], e[1])), None)
        if match:
            used.add(match[3])
            passed.append((*one, match[2]))
        else:
            left.append(one)
    for rule, what, _, number in allowed:
        if number not in used and any(rule.startswith(GROUPS[g]) for g in groups):
            left.append(('예외-낡음', what, f'exceptions.txt:{number}', f'「{rule}」 어긋남이 이제 없다 — 이 줄을 지운다'))
    return left, passed, book.counted


def main():
    try:
        sys.stdout.reconfigure(encoding='utf-8')
    except Exception:
        pass
    ask = argparse.ArgumentParser()
    ask.add_argument('groups', nargs='*')
    ask.add_argument('--list', action='store_true')
    ask.add_argument('--overlay')
    said = ask.parse_args()
    wrong = [g for g in said.groups if g not in CHECKS]
    if wrong:
        ask.error('갈래는 ' + ' · '.join(CHECKS) + ' 이다 — ' + ' '.join(wrong))
    start = time.time()
    left, passed, counted = audit(said.groups, said.overlay)
    for rule, what, where, why in sorted(left):
        print(f'[{rule}] {what} — {why}  ({where})')
    if said.list:
        for rule, what, where, _, reason in sorted(passed):
            print(f'  예외 [{rule}] {what} ({where}) — {reason}')
    kinds = {}
    for one in left:
        kinds[one[0]] = kinds.get(one[0], 0) + 1
    print('센 것: ' + ' · '.join(f'{k} {v}' for k, v in counted.items()))
    print(f'어긋남 {len(left)}' + (' (' + ' · '.join(f'{k} {v}' for k, v in sorted(kinds.items())) + ')' if kinds else '') + f' · 예외 {len(passed)} · {time.time() - start:.1f}초')
    sys.exit(1 if left else 0)


if __name__ == '__main__':
    main()
