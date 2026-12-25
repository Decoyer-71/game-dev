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
    put, moved, hand = {}, 0, []
    for tag, a, b, c, d in difflib.SequenceMatcher(None, old, new, autojunk=False).get_opcodes():
        if tag == 'equal':
            continue
        for n in range(max(b - a, d - c)):
            i, was, now = a + n, old[a + n] if a + n < b else None, new[c + n] if c + n < d else None
            if (was and (i not in place)) or (now and not plain(now)):
                hand.append('%s → %s' % (was, now))
                continue
            if was:
                k = place[i]
                text = source_text(now, source[k]) if now else ''
                if text is None:
                    hand.append('%s → %s' % (was, now))
                    continue
                put[k] = [text] if now else []
            else:
                before = [place[j] for j in range(b) if j in place]
                if not before:
                    hand.append('새 줄 ' + now)
                    continue
                put.setdefault(before[-1], [source[before[-1]]]).append(source_text(now, ''))
            moved += 1
            print('%s\n  - %s\n  + %s' % (name, was, now))
    for h in hand:
        print('⚠ 손으로  ' + name + '  ' + h)
    if write and put:
        out = []
        for k, line in enumerate(source):
            out.extend(put.get(k, [line]))
        io.open(path, 'wb').write(end.join(out).encode('utf-8'))
    print('%s — %d줄 %s, 손으로 %d줄' % (name, moved, '옮김' if write else '옮길 것', len(hand)))
