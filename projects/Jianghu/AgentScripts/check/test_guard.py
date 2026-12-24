# -*- coding: utf-8 -*-
"""커밋 전 훅(.claude/hooks/guard_audit.py)의 재생 시험 — 옛 커밋의 실제 파일을 끼우고 커밋하는 척해서 그때의 결함을 들이미는지 본다.

  python AgentScripts/check/test_guard.py        (약 30초)

담긴 목록은 임시 인덱스(GIT_INDEX_FILE)에 만들어 진짜 저장소의 상태는 건드리지 않는다.
"""
import io
import json
import os
import subprocess
import sys
import tempfile

GAME = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ROOT = os.path.dirname(os.path.dirname(GAME))
HOOK = os.path.join(ROOT, '.claude/hooks/guard_audit.py')
PRE = 'projects/Jianghu/'
OLD = '5e98dd1'                                                  # 앞가림 19장이 2D 이던 커밋
MODELS = 'Assets/Resources/Stage/Sets/models.txt'
TOWER = 'AgentScripts/blender/houses/culttower.py'


def fire(command, staged=(), past=(), broken=False):
    with tempfile.TemporaryDirectory() as work:
        env = {**os.environ, 'PYTHONUTF8': '1', 'GIT_INDEX_FILE': os.path.join(work, 'index').replace('\\', '/')}
        subprocess.run(['git', '-C', ROOT, 'read-tree', 'HEAD'], env=env, check=True)
        for name in staged:                                     # 내용은 상관없다. 목록에만 오르면 된다
            blob = subprocess.run(['git', '-C', ROOT, 'hash-object', '--stdin'], input=os.urandom(8), env=env, capture_output=True, check=True).stdout.decode().strip()
            subprocess.run(['git', '-C', ROOT, 'update-index', '--add', '--cacheinfo', f'100644,{blob},{name}'], env=env, check=True)
        over = os.path.join(work, 'over')
        os.makedirs(over)
        for name in past:
            old = subprocess.run(['git', '-C', ROOT, 'show', f'{OLD}:{PRE}{name}'], capture_output=True, check=True).stdout
            os.makedirs(os.path.dirname(os.path.join(over, name)), exist_ok=True)
            open(os.path.join(over, name), 'wb').write(old)
        if broken:
            os.makedirs(os.path.join(over, 'AgentScripts/check'))
            io.open(os.path.join(over, 'AgentScripts/check/exceptions.txt'), 'w', encoding='utf-8').write('이유 없는 예외\n')
        env['GUARD_AUDIT_OVERLAY'] = over
        done = subprocess.run([sys.executable, HOOK], input=json.dumps({'tool_name': 'Bash', 'cwd': ROOT, 'tool_input': {'command': command}}).encode(), env=env, capture_output=True)
        text = done.stdout.decode('utf-8')
        said = json.loads(text)['hookSpecificOutput'] if text.strip() else {}
        return done.returncode, said.get('permissionDecision', ''), said.get('additionalContext', '')


CASES = [
    # (이름, 부르는 법, 나와야 할 말 — 없으면 조용해야 한다)
    ('옛 models.txt — 앞가림이 2D 이던 때', dict(command='git commit -F msg.txt', staged=[PRE + MODELS], past=[MODELS]), ['무대-입체', '객잔/front']),
    ('옛 성화탑 — 불길이 굳어 있던 때', dict(command='git commit -F msg.txt', staged=[PRE + TOWER], past=[TOWER]), ['물건-불', 'culttower']),
    ('add 와 commit 을 한 줄에', dict(command='git add -A && git commit -F msg.txt', past=[TOWER]), ['culttower']),
    ('Git Bash 의 경로로 부른다', dict(command='git -C "/d/GameDev" commit -F msg.txt', staged=[PRE + TOWER], past=[TOWER]), ['culttower']),
    ('한글 이름의 땅 파일', dict(command='git commit -F msg.txt', staged=[PRE + 'Assets/Resources/Story/field/얼음 석실.txt'], past=[TOWER]), ['culttower']),
    ('검사가 멈추면 멈췄다고 말한다', dict(command='git commit -F msg.txt', staged=[PRE + MODELS], broken=True), ['검사받지 않았다']),
    ('문서만 담은 커밋', dict(command='git commit -F msg.txt', staged=['docs/ART.md'], past=[TOWER]), None),
    ('커밋이 아닌 명령', dict(command='git status', staged=[PRE + MODELS], past=[MODELS]), None),
    ('작업공간 밖의 저장소', dict(command='git -C C:/Windows commit -m x', staged=[PRE + MODELS], past=[MODELS]), None),
]


def main():
    sys.stdout.reconfigure(encoding='utf-8')
    failed = 0
    for title, call, wanted in CASES:
        code, verdict, text = fire(**call)
        ok = code == 0 and (verdict == 'allow' and all(w in text for w in wanted) if wanted else not text)
        failed += not ok
        print(('통과  ' if ok else '실패  ') + title + (' → ' + text.split('\n')[0][:150] if text else ' → 조용함'))
    print(f'재생 {len(CASES)} · 실패 {failed}')
    sys.exit(1 if failed else 0)


if __name__ == '__main__':
    main()
