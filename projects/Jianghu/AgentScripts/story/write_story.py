"""이야기 파일(Resources/Story/ch*.txt)을 사람이 읽는 글로 옮긴다 → docs/story/N장.md

python AgentScripts/story/write_story.py   (projects/Jianghu 에서)
이야기를 고치면 다시 돌린다. 사용자가 직접 고친 글은 덮어쓰지 않고 알려 준다.
"""
import hashlib
import glob
import io
import json
import os
import re
import sys

SOURCE = 'Assets/Resources/Story'
TARGET = os.environ.get('STORY_OUT', '../../docs/story')      # take_edits.py 가 딴 데에 뽑아 견준다
HEADERS = ('장소', '시작', '자리', '사람', '제목', '배경', '조건', '반복', '갈래', '무대', '다시', '숨음', '그림', '말동무', '길에서', '키')


# 파일 번호 → (글 이름, 주인공의 본래 이름)
BOOKS = {'1': ('1장', '강운'), '2': ('2장', '강운'), '11': ('사파 1장', '도경'), '12': ('사파 2장', '도경'), '21': ('마교 1장', '위지헌'), '22': ('마교 2장', '위지헌'), '3': ('3장', '강운'), '4': ('4장', '강운'), '13': ('사파 3장', '도경'), '14': ('사파 4장', '도경'), '23': ('마교 3장', '위지헌'), '24': ('마교 4장', '위지헌'), '25': ('마교 5장', '위지헌'), '31': ('제천성 1장', '은휴'), '32': ('제천성 2장', '은휴'), '33': ('제천성 3장', '은휴'), '50': ('곁가지', '강운'), '51': ('문파', '강운'), '52': ('붉은 글', '강운'), '53': ('동료', '강운'), '54': ('절대비기', '강운'), '56': ('동료 영입', '강운'), '60': ('동료와의 사이', '강운')}


def told(condition):
    parts = []
    for part in condition.split(','):
        part = part.strip()
        if part.startswith('본장면:'):
            parts.append('「' + part[4:] + '」 뒤')
        elif part.startswith('!'):
            parts.append(part[1:].replace('_', ' ') + ' 아님')
        else:
            match = re.match(r'(.+?)(>=|<=|>|<|=)(.+)', part)
            word = {'>=': ' 이상', '<=': ' 이하', '>': ' 초과', '<': ' 미만', '=': ''}
            parts.append(match.group(1) + ' ' + match.group(3) + word[match.group(2)] if match else part.replace('_', ' '))
    return ' · '.join(parts)


def link(scene):
    return '[' + scene + '](#' + re.sub(r'[^\w가-힣\- ]', '', scene).strip().replace(' ', '-') + ')'


def order(line):
    condition = ''
    match = re.match(r'\[(.+?)\]\s*(.+)', line)
    if match:
        condition, line = '**' + told(match.group(1)) + '**이면 ', match.group(2)
    verb, _, rest = line.partition(' ')
    if verb in ('자세', '퇴장', '이동', '등장'):
        return None
    if verb == '장면':
        return '➜ ' + condition + link(rest)
    if verb == '전투':
        foes, won, lost = [p.strip() for p in rest.split('/')][:3]
        return '⚔ ' + condition + '**' + foes + '** — 이기면 ' + link(won) + ' / 지면 ' + link(lost)
    if verb == '장막':
        return '\n**〔 ' + rest.replace(' / ', ' — ') + ' 〕**\n'
    if verb == '매듭':
        return '\n**★ 매듭 — ' + rest.replace(' / ', ' — ') + '**\n'
    if verb == '비무':
        return '⚔ ' + condition + '**비무 — ' + rest.split(' / ')[0] + '**'
    if verb in ('얻음', '건넴'):
        name, _, count = rest.partition(' / ')
        return '`' + condition.replace('**', '') + {'얻음': '얻음', '건넴': '건넴'}[verb] + ' — ' + name + ' ×' + (count or '1') + '`'
    words = {'심득': '심득 %s', '인연': '인연 — %s', '시간': '%s일이 지난다', '은전': '은전 %s', '치료': '내상 %s 회복', '무공': '무공 — %s', '물건': '얻은 물건 — %s',
             '깨달음': '깨달음 +%s', '기록': '%s', '깃발': '기록 — %s'}
    if verb == '오프닝':
        return '*(오프닝 영상)*'
    if verb == '무공':
        rest = rest.replace(' / ', ' ') + '성'
    text = words.get(verb, verb + ' %s') % rest.replace(' / ', ' +').replace('_', ' ')
    return '`' + (condition.replace('**', '') + text) + '`'


def chapter(path):
    number = str(int(re.search(r'ch(\d+)', path).group(1)))
    out, head, body, skipping = [], [], False, False
    name, hero = BOOKS.get(number, (number + '장', '강운'))

    def close_head():
        if not head:
            return
        out.append('> ' + ' · '.join(head) + '\n')
        head.clear()

    for raw in io.open(path, encoding='utf-8').read().splitlines():
        line = raw.strip()
        if line.startswith('//'):
            note = line.strip('/ ─').strip()
            if not out and number == '50' and note.startswith('곁가지'):
                out.append('# ' + note + '\n\n본줄기와 상관없이 열린다. 순서도 없다.\n')
            elif not out and re.match(r'(사파 |마교 )?\d장', note):
                out.append('# ' + note + '\n\n갈림길은 ▸, 다음 장면은 ➜, 싸움은 ⚔ 로 적었다. 장면 이름을 누르면 그 자리로 간다.\n')
            elif '─' in line and note:
                out.append('\n---\n\n# ' + note + '\n')
            continue
        if line == '=== (장)':       # 장 전체에 걸리는 조건 — 글에는 옮기지 않는다
            close_head()
            body, skipping = False, True
            continue
        if line.startswith('=== '):
            skipping = False
            close_head()
            out.append('\n## ' + line[4:] + '\n')
            body = False
            continue
        if skipping:
            continue
        key, _, value = line.partition(':')
        if not body and key in HEADERS:
            value = value.strip()
            if key in ('장소', '사람', '제목', '말동무', '길에서'):
                head.append((key + ' ' if key != '제목' else '') + value)
            elif key == '조건':
                head.append('나타나는 때 — ' + told(value))
            elif key == '다시':
                head.append(value + '일 뒤 다시')
            elif key == '숨음':
                head.append('가까이 가야 보인다')
            elif key == '시작' and value == '바로':
                head.append('저절로 시작')
            continue
        if not line:
            continue
        body = True
        close_head()
        if line.startswith('> '):
            text = order(line[2:])
            if text:
                out.append(text + '\n')
        elif line.startswith('* '):
            text, _, target = line[2:].rpartition(' -> ')
            match = re.match(r'\[(.+?)\]\s*(.+)', text)
            if match:
                text = match.group(2) + ' *(' + told(match.group(1)) + '일 때만)*'
            out.append('▸ ' + text + ' ➜ ' + link(target) + '\n')
        else:
            match = re.match(r'([^:"“.]{1,12}): (.+)', line)
            text = '**' + match.group(1) + '** — ' + match.group(2) if match else line
            out.append(text.replace('{이름}아', '운아').replace('{이름}', hero) + '\n')
    close_head()
    os.makedirs(TARGET, exist_ok=True)
    target = TARGET + '/' + name + '.md'
    keep(target, re.sub(r'\n{3,}', '\n\n', '\n'.join(out)))
    return target


# 사용자는 이 md 를 읽으며 바로 고친다(2026-12-25). 지난번에 뽑은 것과 다르면 사람이 고친 것이므로 덮어쓰지 않는다.
MADE = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'made.json')
made = json.load(io.open(MADE, encoding='utf-8')) if os.path.exists(MADE) else {}
touched = []


def mark(text):
    return hashlib.sha1(text.encode('utf-8')).hexdigest()


def keep(target, text):
    name = os.path.basename(target)
    if 'STORY_OUT' in os.environ:
        io.open(target, 'w', encoding='utf-8', newline='\n').write(text)
        return
    if os.path.exists(target) and '--force' not in sys.argv:
        old = io.open(target, encoding='utf-8').read()          # 줄끝은 읽으며 하나로 맞춰진다
        if old != text and made.get(name) != mark(old):
            touched.append(name)
            return
    io.open(target, 'w', encoding='utf-8', newline='\n').write(text)
    made[name] = mark(text)


books = {}
for source in sorted(glob.glob(SOURCE + '/ch*.txt')):
    written = chapter(source)
    books[os.path.basename(written)] = source.replace('\\', '/')
    print(written.encode('ascii', 'replace').decode())

if 'STORY_OUT' in os.environ:
    io.open(TARGET + '/books.tsv', 'w', encoding='utf-8', newline='\n').write(''.join(k + '\t' + v + '\n' for k, v in books.items()))
    sys.exit()

json.dump(made, io.open(MADE, 'w', encoding='utf-8', newline='\n'), ensure_ascii=False, indent=1, sort_keys=True)
if touched:
    sys.exit('사람이 고친 글이라 덮어쓰지 않았다: ' + ', '.join(touched) + ' — 고친 곳을 원본(Resources/Story)으로 옮긴 뒤 --force 로 다시 뽑는다')
