# -*- coding: utf-8 -*-
# PreToolUse 훅 — **커밋에 이야기 · 그림 · 무대 · 소리 파일이 들어 있으면 전수 검사(audit.py)를 돌려 어긋난 것을 들이민다.**
#
# 왜 생겼나 — 2026-12-24~25. 걷지 않고 미끄러지는 사람, 입체 사이에 남은 2D 물건, 크기가 안 맞는 물건을
#   사용자가 하나씩 찾아 되풀이해 지적했다. 방식은 정해져 있었고 문서에도 있었다. **어긴 것을 세는 단계가 없었다.**
#   그래서 "잘 보자" 가 아니라 커밋할 때마다 기계가 전부 세게 한다(guard_docdel.py 와 같은 선).
#
# 경고형이다(막지 않는다) — 세션 여럿이 같은 폴더에서 일해 남의 어긋남이 섞이고, 고치는 도중의 커밋도 있다.
#   대신 **이 커밋의 파일에서 난 것을 먼저** 보이고, 줄였으면 몇 줄을 접었는지 적는다.
# `git add … && git commit` 은 훅이 도는 때에 아직 담긴 것이 없다. 그때는 고쳐진 파일 전부를 본다.
# 검사는 담긴 내용이 아니라 **폴더에 있는 지금 파일**을 본다. 남이 고치는 중인 파일도 함께 걸린다.
# fail-open — 무슨 일이 있어도 커밋을 막지 않는다. 다만 검사를 못 돌렸으면 조용히 넘기지 않고 그렇게 말한다.
#
# 시험 — python projects/Jianghu/AgentScripts/check/test_guard.py (과거의 파일을 먹여 잡는지 본다)
import json
import os
import re
import subprocess
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from guard_docdel import WORKSPACE, commit_clauses, emit_warning, under_workspace  # noqa: E402

GAME = "projects/Jianghu/"
WATCHED = tuple(GAME + p for p in (
    "Assets/Resources/Story/", "Assets/Resources/Stage/", "Assets/Resources/Dots/", "Assets/Resources/Relief/",
    "Assets/Resources/Portraits/", "Assets/Resources/Sound/", "Assets/Resources/Music/", "Assets/Resources/Cutin/",
    "Assets/Resources/Gear/", "Assets/Resources/Traits/", "Assets/Scripts/Unity/", "Assets/Scripts/Core/Journey/",
    "AgentScripts/blender/houses/", "AgentScripts/check/"))
MAX_SHOW = 15


def git(repo, *args):
    out = subprocess.run(["git", "-C", repo, "-c", "core.quotepath=off", *args], capture_output=True, timeout=20)
    return out.stdout.decode("utf-8", "replace").splitlines() if out.returncode == 0 else []


def committed(repo, command):
    """이 커밋에 들어갈 파일. 같은 명령에서 담거나(-a · add · 경로) 하면 고쳐진 것 전부로 넓힌다."""
    files = set(git(repo, "diff", "--cached", "--name-only"))
    if re.search(r"\bgit\b[^;|&\n]*\sadd\s|\bcommit\b[^;|&\n]*\s(-[a-zA-Z]*a[a-zA-Z]*\b|--all\b|--only\b|--include\b|--\s)", command):
        files |= {line[3:].split(" -> ")[-1].strip('"') for line in git(repo, "status", "--porcelain", "-uall")}
    return files


def run_audit():
    command = [sys.executable, os.path.join(WORKSPACE, GAME, "AgentScripts/check/audit.py")]
    if os.environ.get("GUARD_AUDIT_OVERLAY"):               # 재생 시험이 옛 파일을 끼우는 자리
        command += ["--overlay", os.environ["GUARD_AUDIT_OVERLAY"]]
    return subprocess.run(command, capture_output=True, timeout=50, env={**os.environ, "PYTHONUTF8": "1"})


def main():
    data = json.loads(sys.stdin.buffer.read().decode("utf-8", "replace").lstrip("\ufeff").strip())
    command = (data.get("tool_input") or {}).get("command")
    if not isinstance(command, str):
        return
    files = set()
    for repo in commit_clauses(command):
        path = re.sub(r"^/([a-zA-Z])/", lambda m: m.group(1).upper() + ":/", (repo or data.get("cwd") or WORKSPACE).strip("\"'"))      # Git Bash 의 /d/GameDev
        if under_workspace(path):
            files |= committed(path, command)
    mine = sorted(f for f in files if f.startswith(WATCHED) and not f.endswith(".meta"))
    if not mine:
        return
    try:
        done = run_audit()
    except subprocess.TimeoutExpired:
        emit_warning("⚠⚠ 이 커밋에 이야기 · 그림 · 무대 파일이 있는데 전수 검사가 50초 안에 끝나지 않았다. "
                     "`python projects/Jianghu/AgentScripts/check/audit.py` 를 손으로 돌려 보고 커밋한다.")
        return
    text = done.stdout.decode("utf-8", "replace").splitlines()
    if done.returncode == 0:
        return
    found = [line for line in text if line.startswith("[")]
    if not found:
        emit_warning("⚠⚠ 전수 검사(audit.py)가 돌다가 멈췄다 — 이 커밋은 검사받지 않았다.\n"
                     + "\n".join((text + done.stderr.decode("utf-8", "replace").splitlines())[-6:]))
        return
    names = {os.path.basename(f) for f in mine} | {os.path.splitext(os.path.basename(f))[0] for f in mine}
    near = lambda line: any(n in line for n in names)
    found.sort(key=lambda line: not near(line))
    ours = sum(map(near, found))
    lines = ["⚠⚠ 이 커밋에 이야기 · 그림 · 무대 파일 %d개가 있다. 전수 검사에서 **어긋남 %d개**가 나왔다(이 커밋의 파일에서 %d개)." % (len(mine), len(found), ours),
             "   고치고 커밋한다. 남의 몫이면 보고에 이름을 적는다. 정당한 예외는 `AgentScripts/check/exceptions.txt` 에 이유와 함께 적는다.", ""]
    lines += ["   " + (line if len(line) <= 220 else line[:217] + "...") for line in found[:MAX_SHOW]]
    if len(found) > MAX_SHOW:
        lines.append("   … 나머지 %d개는 접었다. `python projects/Jianghu/AgentScripts/check/audit.py` 로 전부 본다." % (len(found) - MAX_SHOW))
    lines += ["", "   " + text[-1]]
    if any("/check/audit.py" in f for f in mine):
        lines.append("   검사 자체를 고쳤다 — `test_audit.py` 도 돌린다.")
    emit_warning("\n".join(lines))


if __name__ == "__main__":
    try:
        main()
    except Exception:
        pass        # fail-open
    sys.exit(0)
