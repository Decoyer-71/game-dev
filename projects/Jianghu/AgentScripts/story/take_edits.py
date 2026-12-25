# -*- coding: utf-8 -*-
"""사용자가 docs/story/*.md 에서 직접 고친 말을 게임 원본(Resources/Story/ch*.txt)으로 옮긴다.

PYTHONUTF8=1 python AgentScripts/story/take_edits.py [--write]   (projects/Jianghu 에서)

--write 가 없으면 무엇이 옮겨질지만 보여 준다. md 는 건드리지 않는다. 말 · 지문 · 선택지의 글만 옮긴다.
장면 이름 · 전투 · 보상처럼 글이 아닌 줄을 고친 것은 옮기지 않고 「손으로」 로 알려 준다.
"""
import difflib
import glob
import io
import os
import re
import subprocess
import sys
import tempfile

SOURCE = 'Assets/Resources/Story'
TARGET = '../../docs/story'
SPOKEN = re.compile(r'\*\*([^*]{1,12})\*\* — (.*)')
CHOICE = re.compile(r'▸ (.*?)( \*\([^)]*일 때만\)\*)? ➜ (\[.*)')


def lines(path):
    return [l.rstrip() for l in io.open(path, encoding='utf-8').read().splitlines() if l.strip()]


def plain(line):
    """글인 줄인가 — 제목 · 보상 · 전투 · 넘어가기는 아니다."""
    return not re.match(r'(#|>|`|⚔|➜|---|\*\*〔|\*\*★|\*\()', line)


def source_text(line, before):
    """md 한 줄을 원본의 꼴로. before 는 그 자리에 있던 원본 줄(없으면 빈 글)."""
    match = CHOICE.match(line)
    if match:
        head = re.match(r'(\* (?:\[.+?\]\s*)?)', before)
        return head.group(1) + match.group(1).strip() + ' -> ' + before.rpartition(' -> ')[2] if head and ' -> ' in before else None
    match = SPOKEN.match(line)
    text = match.group(1) + ': ' + match.group(2).strip() if match else line.strip()
    if '{이름}' in before:
        text = text.replace('운아', '{이름}아').replace('강운', '{이름}')
    return text


def kind(line):
    return 'choice' if CHOICE.match(line) else SPOKEN.match(line).group(1) if SPOKEN.match(line) else 'plain' if plain(line) else 'mark'


def pairs(old, new):
    """고친 덩어리 안에서 닮은 줄끼리 순서대로 짝짓는다. 줄 수가 달라지면 자리로 짝지은 것은 어긋난다."""
    def like(x, y):
        if (kind(x) == 'choice') != (kind(y) == 'choice') or (kind(x) == 'mark') != (kind(y) == 'mark'):
            return -9
        return difflib.SequenceMatcher(None, x, y, autojunk=False).ratio() + (0.2 if kind(x) == kind(y) else -0.2) - 0.25
    best = [[(0, None)] * (len(new) + 1) for _ in range(len(old) + 1)]
    for i in range(len(old), -1, -1):
        for j in range(len(new), -1, -1):
            ways = []
            if i < len(old) and j < len(new): ways.append((like(old[i], new[j]) + best[i + 1][j + 1][0], 'both'))
            if i < len(old): ways.append((best[i + 1][j][0], 'old'))
            if j < len(new): ways.append((best[i][j + 1][0], 'new'))
            if ways: best[i][j] = max(ways)
    i = j = 0
    while i < len(old) or j < len(new):
        way = best[i][j][1]
        yield (None if way == 'new' else i), (None if way == 'old' else j)
        i, j = i + (way != 'new'), j + (way != 'old')


write = '--write' in sys.argv
fresh = tempfile.mkdtemp(prefix='story_')
subprocess.check_call([sys.executable, 'AgentScripts/story/write_story.py'], env=dict(os.environ, STORY_OUT=fresh, PYTHONUTF8='1'), stdout=subprocess.DEVNULL)
books = dict(l.rstrip('\n').split('\t') for l in io.open(fresh + '/books.tsv', encoding='utf-8'))
for name, path in sorted(books.items()):
    old, new = lines(fresh + '/' + name), lines(TARGET + '/' + name)
    if old == new:
        continue
    raw = io.open(path, 'rb').read()
    end = '\r\n' if b'\r\n' in raw else '\n'
    source = raw.decode('utf-8').replace('\r\n', '\n').split('\n')
    place, at = {}, 0                                   # md 줄 번호 → 원본 줄 번호. 둘 다 위에서 아래로만 간다
    for i, line in enumerate(old):
        if not plain(line):
            continue
        for k in range(at, len(source)):
            s = source[k].strip()
            if CHOICE.match(line):
                same = s.startswith('* ') and CHOICE.match(line).group(1) in s
            else:
                same = not s.startswith(('>', '*', '=', '//')) and source_text(line, s) == s
            if same:
                place[i], at = k, k + 1
                break
    put, ahead, moved, hand = {}, {}, 0, []
    for tag, a, b, c, d in difflib.SequenceMatcher(None, old, new, autojunk=False).get_opcodes():
        if tag == 'equal':
            continue
        here = a - 1
        for i, j in pairs(old[a:b], new[c:d]):
            was, now = None if i is None else old[a + i], None if j is None else new[c + j]
            here = a + i if i is not None else here       # 새 줄은 바로 앞에 다룬 줄 뒤에 선다
            if (was and here not in place) or (now and not plain(now)):
                hand.append('%s → %s' % (was, now))
                continue
            if was:
                k = place[here]
                text = source_text(now, source[k]) if now else ''
                if text is None:
                    hand.append('%s → %s' % (was, now))
                    continue
                put[k] = [text] if now else []
            else:
                text, last = source_text(now, ''), max((q for q in range(here + 1) if q in place), default=-1)
                before = [place[last]] if last >= 0 else []
                follow = min((q for q in place if q > here), default=None)
                if text is not None and follow is not None and any(l.startswith('#') for l in old[last + 1:here + 1]):
                    ahead.setdefault(place[follow], []).append(text)         # 장면의 첫 줄로 넣은 것이다. 앞 장면 끝에 붙이면 갈래 하나에서만 나온다
                    moved += 1
                    print('%s\n  - None\n  + %s' % (name, now))
                    continue
                if not before or text is None:
                    hand.append('새 줄 ' + now)
                    continue
                put.setdefault(before[-1], [source[before[-1]]]).append(text)
            moved += 1
            print('%s\n  - %s\n  + %s' % (name, was, now))
    for h in hand:
        print('⚠ 손으로  ' + name + '  ' + h)
    if write and (put or ahead):
        out = []
        for k, line in enumerate(source):
            out.extend(ahead.get(k, []) + put.get(k, [line]))
        text = end.join(out).encode('utf-8')          # 다 만든 뒤에 연다. 먼저 열면 도중에 멈출 때 원본이 빈다(2026-12-25)
        io.open(path, 'wb').write(text)
    print('%s — %d줄 %s, 손으로 %d줄' % (name, moved, '옮김' if write else '옮길 것', len(hand)))
