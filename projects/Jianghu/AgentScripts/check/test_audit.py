# -*- coding: utf-8 -*-
"""audit.py 가 정말 잡는지 본다 — 시험용 사본에 결함을 하나씩 심고, 그 결함이 새로 뜨는지 센다. 게임 파일은 건드리지 않는다.

  python AgentScripts/check/test_audit.py            (약 30초)

규칙을 더하거나 고치면 여기에도 결함 한 줄을 더한다. 잡지 못하는 검사는 없는 검사보다 나쁘다 — 통과를 믿게 만든다.
"""
import io
import os
import sys
import tempfile
from concurrent.futures import ProcessPoolExecutor

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import audit  # noqa: E402

RES, STORY = audit.RES, audit.STORY
SCENE = '\n\n=== 시험 장면\n장소: 낙양\n배경: 낙양\n\n'


def put(over, name, text=None, image=None):
    path = os.path.join(over, name)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    if image is not None:
        image.save(path)
    else:
        io.open(path, 'w', encoding='utf-8', newline='\n').write(text)


def lose(*names):
    return lambda over, tree: put(over, '_없음.txt', '\n'.join(names))


def swap(name, old, new):
    def plant(over, tree):
        text = tree.text(name)
        assert old in text, f'{name} 에 {old} 가 없다 — 시험을 고친다'
        put(over, name, text.replace(old, new, 1))
    return plant


def tell(body, chapter='ch01'):
    return lambda over, tree: put(over, STORY + chapter + '.txt', tree.text(STORY + chapter + '.txt') + SCENE + body + '\n')


def repaint(name, change):
    def plant(over, tree):
        sheet = np.array(Image.open(tree.path(name)).convert('RGBA'))
        change(sheet)
        put(over, name, image=Image.fromarray(sheet))
    return plant


def wipe_walk(sheet):
    sheet[:] = 0


def freeze_walk(sheet):
    """선 그림을 여섯 번 늘어놓은 걷는 줄 — 2026-12-24 의 「문워크」."""
    for i in range(1, 6):
        sheet[:, i * audit.CELL_W:(i + 1) * audit.CELL_W] = sheet[:, :audit.CELL_W]


def wipe_row(sheet):
    sheet[audit.WALK * audit.CELL_H:(audit.WALK + 1) * audit.CELL_H] = 0


def grow_guard(sheet):
    """싸움 줄의 사람만 1.25배로 키운다."""
    top = audit.GUARD * audit.CELL_H
    for i in range(10):
        cell = sheet[top:top + audit.CELL_H, i * audit.CELL_W:(i + 1) * audit.CELL_W]
        big = np.array(Image.fromarray(cell).resize((audit.CELL_W * 5 // 4, audit.CELL_H * 5 // 4), Image.NEAREST))
        cell[:] = big[-audit.CELL_H:, audit.CELL_W // 8:audit.CELL_W // 8 + audit.CELL_W]


def flatten(over, tree):
    """객잔의 모양을 판 한 장으로."""
    points = np.array([(-3, 0, 0), (3, 0, 0), (3, 5, 0), (-3, 5, 0)], '<f4')
    raw = np.array([4, 2], '<i4').tobytes() + np.hstack([points, np.zeros((4, 5), '<f4')]).astype('<f4').tobytes() + np.array([0, 1, 2, 0, 2, 3], '<i4').tobytes()
    path = os.path.join(over, RES + 'Stage/Shapes/inn.bytes')
    os.makedirs(os.path.dirname(path))
    open(path, 'wb').write(raw)


MODELS = RES + 'Stage/Sets/models.txt'
# (무엇을 심었나, 갈래, 심는 법, 떠야 할 규칙, 떠야 할 이름)
DEFECTS = [
    ('객잔의 모양을 지운다', '물건', lose(RES + 'Stage/Shapes/inn.bytes'), '물건-입체', 'inn'),
    ('객잔을 판 한 장으로 바꾼다', '물건', flatten, '물건-입체', 'inn'),
    ('화로의 불꽃 자리를 지운다', '물건', lose(RES + 'Stage/Fires/brazier.txt'), '물건-불', 'brazier'),
    ('성화탑의 불길을 모양으로 굳힌다', '물건', swap('AgentScripts/blender/houses/culttower.py', 'm.blaze(', 'pass  # ('), '물건-불', 'culttower'),
    ('산길의 바위를 큰 바위로 되돌린다', '물건', swap(MODELS, '산길/rock = rock', '산길/rock = boulder'), '물건-크기', 'boulder'),
    ('객잔 앞가림의 모델을 끊는다', '물건', swap(MODELS, '객잔/front = near_inn\n', ''), '무대-입체', '객잔/front'),
    ('객잔 주인의 도트를 지운다', '사람', lose(RES + 'Dots/객잔주인.png'), '사람-그림', '객잔주인'),
    ('하연의 앞뒤 걸음을 지운다', '사람', lose(RES + 'Dots/Way/하연.png'), '사람-동료', '하연'),
    ('원정의 눕는 그림을 지운다', '사람', lose(RES + 'Rest/nap_원정.png'), '사람-동료', '원정'),
    ('묵련의 가부좌를 지운다', '사람', lose(RES + 'Dots/Lotus/묵련.png'), '사람-동료', '묵련'),
    ('진소소의 걷는 줄을 비운다', '사람', repaint(RES + 'Dots/Walk/상단처녀.png', wipe_walk), '사람-걷기', '상단처녀'),
    ('진소소의 걷는 줄을 선 그림으로 채운다', '사람', repaint(RES + 'Dots/Walk/상단처녀.png', freeze_walk), '사람-걷기', '상단처녀'),
    ('강운의 싸움 시트에서 걷기 줄을 비운다', '사람', repaint(RES + 'Dots/주인공.png', wipe_row), '사람-걷기', '주인공'),
    ('진소소의 싸우는 몸을 키운다', '사람', repaint(RES + 'Dots/상단처녀.png', grow_guard), '사람-키', '상단처녀'),
    ('강운의 달리는 그림을 지운다', '사람', lose(RES + 'Dots/Run/주인공.png'), '사람-달리기', '주인공'),
    ('강운의 굴곡을 지운다', '사람', lose(RES + 'Relief/주인공.png'), '사람-굴곡', '주인공'),
    ('행인의 마을 그림을 지운다', '사람', lose(RES + 'Dots/Life/행인_수다.png'), '사람-행인', '행인_수다'),
    ('없는 무대를 배경으로 적는다', '이야기', lambda over, tree: put(over, STORY + 'ch01.txt', tree.text(STORY + 'ch01.txt') + SCENE.replace('배경: 낙양', '배경: 없는무대') + '바람이 분다.\n'), '이야기-배경', '없는무대'),
    ('자리 없이 찻잔을 든다', '이야기', tell('> 등장 진소소 / 오른쪽\n> 몸짓 진소소 / 찻잔'), '이야기-자리', '진소소'),
    ('나간 사람이 돌아서 있다', '이야기', tell('> 등장 진소소 / 오른쪽\n진소소: 갈게요.\n> 퇴장 진소소\n> 몸짓 진소소 / 포권'), '이야기-없는 사람', '진소소'),
    ('옥좌 없는 거리에서 옥좌에 앉는다', '이야기', tell('> 앉음 나 / 옥좌'), '이야기-자리', '나'),
    ('자리를 옮긴 뒤 앞자리의 사람이 남아 있다', '이야기', tell('> 등장 진소소 / 오른쪽\n진소소: 가요.\n> 배경 산길\n바람이 분다.\n> 몸짓 진소소 / 포권'), '이야기-없는 사람', '진소소'),
    ('없는 무대로 옮긴다', '이야기', tell('바람이 분다.\n> 배경 없는무대'), '이야기-배경', '없는무대'),
    ('동료가 된 하연이 남처럼 말을 건다', '이야기', tell('> 등장 하연 / 오른쪽\n하연: 처음 뵙네요.', 'ch02'), '동료-자리', '하연'),
    ('어른이 영입된 당유화를 맞은편에 있다고 한다', '이야기', swap(STORY + 'ch56.txt', ', 당유화_이음, !동료:당유화\n\n당 할멈: 알지.', ', 당유화_이음\n\n당유화: 나 여기 있어.\n당 할멈: 알지.'), '동료-자리', '당유화'),
    ('부르는 소리를 지운다', '이름', None, '이름-소리', None),
    ('부르는 이펙트를 지운다', '이름', None, '이름-이펙트', None),
    ('특성 문양을 지운다', '이름', lose(RES + 'Traits/스승의 눈.png'), '이름-그림', '스승의 눈'),
    ('동료의 길이 주는 특성의 문양을 지운다', '이름', lose(RES + 'Traits/외상 떡값.png'), '이름-그림', '외상 떡값'),
]


def try_one(job):
    """심기 전에는 없고 심은 뒤에는 떠야 잡은 것이다."""
    at, before = job
    title, group, plant, rule, what = DEFECTS[at]
    with tempfile.TemporaryDirectory() as over:
        tree = audit.Tree()
        if plant is None:
            folder, what = ('Sound', 'step_hall') if rule == '이름-소리' else ('Stage/Fx', 'sword_slash')
            gone = [p for p in tree.list(RES + folder + '/**') if os.path.splitext(os.path.basename(p))[0].startswith(what)]
            assert gone, f'{what} 가 없다 — 시험을 고친다'
            plant = lose(*gone)
        plant(over, tree)
        left, _, _ = audit.audit([group], over)
    fresh = [one for one in left if one not in before[group]]
    hit = [one for one in fresh if one[0] == rule and what in one[1]]
    return title, bool(hit), (hit or fresh or [('', '아무것도 뜨지 않았다', '', '')])[0], len(fresh)


def main():
    sys.stdout.reconfigure(encoding='utf-8')
    before = {g: audit.audit([g])[0] for g in audit.CHECKS}
    with ProcessPoolExecutor(3) as pool:                          # 사람 갈래는 안에서 또 나눠 돈다
        results = list(pool.map(try_one, [(i, before) for i in range(len(DEFECTS))]))
    for title, ok, seen, extra in results:
        print(('잡음  ' if ok else '놓침  ') + f'{title} → [{seen[0]}] {seen[1]} {seen[3]}')
    missed = sum(not ok for _, ok, _, _ in results)
    print(f'심은 결함 {len(results)} · 잡은 것 {len(results) - missed} · 놓친 것 {missed}')
    sys.exit(1 if missed else 0)


if __name__ == '__main__':
    main()
