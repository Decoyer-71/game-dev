# -*- coding: utf-8 -*-
# PreToolUse 훅 (CLAUDE.md L10) — **커밋에서 "위험 표식이 붙은 줄이 사라진 것" 을 들이민다.**
#
# ⚠⚠ 왜 생겼나 — 2026-12-02. 전 세션 커밋 `2ffdb39` 에서 `disciple-inheritance-loop.md` 를
#   전면 재작성하면서 **"뽑기 운" 위험 항목과 완화책 셋을 표시 없이 지웠다.** L10
#   (*"실패한 시도와 반증을 지우지 않는다"*) 위반이고, `verify` 가 전수 대조로 잡았다.
#   ⚠ 그 커밋은 한 파일에서 `-` 줄 142개를 낸 전면 재작성이었다. 그 안에 섞인 두 줄이
#     사라진 것을 **사람도 나도 보지 못했다.**
#
# ⚠⚠ L10 은 **파일 맨 위 절대법칙 표의 한 줄**이다. 가장 눈에 띄는 자리인데도 위반했다.
#   원인은 *"규칙을 몰라서"* 가 아니라 **삭제분을 diff 로 확인하는 단계가 없어서**다.
#   그래서 대책이 *"더 조심하자"* 가 아니라 **"사라진 줄을 도구가 들이밀게"** 다 —
#   §5-D 가 밸런스에서 세운 선과 같다.
#
# ⚠ **경고형이다(차단하지 않는다).** 정당한 삭제가 많다 — 오타 수정, 중복 제거,
#   아카이브 이관, 무효가 된 줄을 표시하며 옮기는 것. 차단하면 오탐 비용이 크다.
#   §5-B 의 브랜치 훅이 차단형인 것과 다르다(거기는 정상 절차가 아예 없다).
#
# ⚠⚠ **개수만 세지 않는다.** `git diff --numstat` 의 *"142줄 삭제"* 는 **어느 줄이 사라졌는지
#   말해 주지 않는다.** 그러면 §5-D 가 경계하는 *"grep 으로 보고 싶은 부분만 보는"* 것과
#   같은 병이 된다. 그래서 **사라진 줄 본문을 추려서** 낸다.
#   ⚠ 다만 전량 덤프도 하지 않는다 — 상한을 두고 **줄였다는 사실과 기준을 함께** 찍는다.
#
# ⚠ **대응하는 추가 줄이 있으면 뺀다.** 문구만 고친 것은 삭제가 아니다. 정규화 후
#   양방향 부분문자열로 대조한다. ⚠ 크게 재작성하면 못 걸러내고 경고가 뜰 수 있다 —
#   **경고형이므로 그쪽 오탐을 감수한다.**
#
# ⚠⚠ **fail-open** — 파싱·git 호출이 실패하면 조용히 통과시킨다.
#   guard_logs·guard_balance·guard_branch 와 같은 방침이다.
import json
import os
import re
import subprocess
import sys

try:
    sys.stdout.reconfigure(encoding="utf-8")
except Exception:
    pass

WORKSPACE = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

# 사라지면 안 되는 줄의 표식. ⚠ 여기 없는 줄은 걸리지 않는다 — 전수 감지가 아니다.
RISK = (
    "⚠", "⛔", "✅",
    "위험", "반증", "실패", "기각", "보류", "무효", "오탐", "지뢰", "사고",
    "미검증", "추정", "미확인", "못 찾", "틀렸", "낡았",
)
RISK_RE = re.compile(r"\bL(?:[1-9]|1[0-9]|2[0-9])\b")   # L1~L29

MAX_SHOW = 12

# ⛔⛔ **심각도 정렬이 없으면 이 훅 자체가 §5-D 의 선택적 관찰이 된다** (2026-12-02 재생 테스트로 잡음).
#   `2ffdb39` 재생에서 73건이 걸렸는데, **상한 12건을 diff 순서로 찍으니 실제 위반
#   (`#### ⚠ 이 선택이 끌고 오는 위험 — 뽑기 운` 절 제목)이 접힌 61건 안에 들어갔다.**
#   도구가 들이미는 것이 목적인데 정작 중요한 줄을 접으면 아무 의미가 없다.
WEIGHT = (
    ("⛔⛔", 6), ("⚠⚠", 5), ("⛔", 4),
    ("반증", 4), ("무효", 4), ("기각", 3), ("실패", 3), ("위험", 3),
    ("지뢰", 3), ("사고", 2), ("오탐", 2), ("보류", 2),
    ("틀렸", 2), ("낡았", 2), ("못 찾", 2),
    ("미검증", 1), ("미확인", 1), ("추정", 1), ("⚠", 1), ("✅", 1),
)


def severity(line):
    """클수록 먼저 보여 준다. 절 제목과 번호 항목에 가중을 준다 — 거기가 규칙이 사는 자리다."""
    s = 0
    for token, w in WEIGHT:
        if token in line:
            s += w
    if RISK_RE.search(line):
        s += 5
    stripped = line.lstrip()
    if stripped.startswith("#"):            # 절 제목 — 항목이 통째로 사라진 신호다
        s += 6
    if re.match(r"^\d+[.)]\s", stripped):   # 번호 항목 (미결 목록 등)
        s += 4
    if stripped.startswith(">"):            # 인용 — 확정 문구를 그렇게 쓴다
        s += 2
    return s


def emit_warning(text):
    print(json.dumps({
        "hookSpecificOutput": {
            "hookEventName": "PreToolUse",
            "permissionDecision": "allow",
            # ⚠⚠ `permissionDecisionReason` 은 **deny 일 때만** 모델에게 간다
            #   (공식 문서 확인, 2026-12-02). allow 면 디버그 로그에만 남아 조용히 실패한다.
            #   모델 문맥에 넣는 필드는 `additionalContext` 다.
            "additionalContext": text,
        }
    }, ensure_ascii=False))
    sys.exit(0)


def commit_clauses(command):
    """`git ... commit` 호출이 있는가. `-C` 저장소 경로를 함께 낸다. (guard_branch.py 와 같은 방식)"""
    found = []
    for clause in re.split(r"[;|&]+|\n", command):
        toks = clause.split()
        if "git" not in toks:
            continue
        i = toks.index("git") + 1
        repo = None
        while i < len(toks):
            t = toks[i]
            if t == "-C" and i + 1 < len(toks):
                repo = toks[i + 1]
                i += 2
                continue
            if t.startswith("-"):
                i += 1
                continue
            break
        if i < len(toks) and toks[i] == "commit":
            found.append(repo)
    return found


def under_workspace(path):
    try:
        return os.path.commonpath([os.path.abspath(path), WORKSPACE]) == WORKSPACE
    except Exception:
        return False


def norm(s):
    """비교용 정규화 — 마크다운 강조·공백·목록 기호를 걷어낸다."""
    s = re.sub(r"[*_`#>|\-\s]+", "", s)
    return s


def is_risky(line):
    if RISK_RE.search(line):
        return True
    for k in RISK:
        if k in line:
            return True
    return False


def staged_files(repo):
    out = subprocess.run(
        ["git", "-C", repo, "diff", "--cached", "--name-only"],
        capture_output=True, timeout=20)
    if out.returncode != 0:
        return []
    return [l.strip().replace("\\", "/").lower()
            for l in out.stdout.decode("utf-8", "replace").splitlines() if l.strip()]


# ⚠⚠ **`guard_balance.py` 의 구멍을 여기서 막는다 (2026-12-02).**
#   그 훅은 `tool_name` 이 `Edit|Write|NotebookEdit` 일 때만 본다. 그런데 이 작업공간에서는
#   **한글 인코딩 사고를 피하려고 python 스크립트로 파일을 고치는 일이 흔하다** —
#   그 경로는 `Bash` 라서 **감시를 통째로 비껴간다.** 실제로 2026-12-02 세션의 밸런스 파일
#   수정이 전부 그렇게 지나갔다.
#   ⚠ 커밋 시점에 **staged 목록**으로 보면 **고친 방법과 무관하게** 걸린다. 그래서 여기 둔다.
BALANCE_PATHS = (
    "core/martial/morphemes/morphemedictionary.cs",
    "core/martial/alignmentcurve.cs",
    "core/martial/disciplinecurve.cs",
    "core/martial/martialartcatalog.cs",
    "core/combat/combatresolver",      # 책임별로 나뉜 파일(.Rules·.Damage·…)까지 전부 잡는다
    "core/combat/combatant.cs",
    "core/characters/characterstats.cs",
    "tools/sandbox/program.cs",          # ⚠ 측정기도 넣는다 — 지표를 바꾸면 기준선이 바뀐다
)


def balance_hits(files):
    return [f for f in files if any(n in f for n in BALANCE_PATHS)]


def staged_md_diff(repo):
    out = subprocess.run(
        ["git", "-C", repo, "diff", "--cached", "-U0", "--", "*.md"],
        capture_output=True, timeout=20)
    if out.returncode != 0:
        return None
    return out.stdout.decode("utf-8", "replace")


def analyze(diff_text):
    """(파일, 사라진 위험 줄) 목록과 전체 삭제 줄 수를 낸다."""
    cur = None
    removed = []        # (file, line)
    added = []
    total_removed = 0
    for raw in diff_text.splitlines():
        if raw.startswith("+++ b/"):
            cur = raw[6:]
            continue
        if raw.startswith("--- ") or raw.startswith("+++ ") or raw.startswith("@@"):
            continue
        if raw.startswith("-") and not raw.startswith("---"):
            total_removed += 1
            body = raw[1:]
            if body.strip() and is_risky(body):
                removed.append((cur, body.strip()))
        elif raw.startswith("+") and not raw.startswith("+++"):
            added.append(norm(raw[1:]))

    # 대응하는 추가 줄이 있으면 뺀다 — 문구만 고친 것은 삭제가 아니다.
    #
    # ⛔⛔ **여기에 버그가 있었다 (2026-12-02, 재생 테스트로 잡음).** 처음 판은
    #   `any(n in a or a in n for a in added)` 였는데, **빈 줄이 추가되면 `norm()` 이
    #   빈 문자열을 내고 `"" in n` 은 항상 참**이라 **삭제 줄 전부가 걸러졌다.**
    #   `2ffdb39` 재생에서 위험 줄 **75개를 찾아 놓고 0개를 보고**했다.
    #   ⚠⚠ 재생 테스트를 안 했으면 *"잘 만들었다"* 고 넘겼을 것이다 —
    #     **검증 방법이 틀리면 통과도 반증도 믿을 수 없다**(§4).
    MIN_LEN = 8
    pool = [a for a in added if len(a) >= MIN_LEN]
    unaccounted = []
    for f, body in removed:
        n = norm(body)
        if len(n) < 4:              # 너무 짧은 줄은 대조가 무의미하다
            continue
        hit = False
        for a in pool:
            # ⓐ 삭제 줄이 추가 줄 안에 들어 있다 → 살을 붙여 고친 것이다
            if n in a:
                hit = True
                break
            # ⓑ 추가 줄이 삭제 줄 안에 들어 있다 → **길이가 비슷할 때만** 고친 것으로 본다.
            #   짧은 조각이 긴 줄에 우연히 들어맞는 것을 "대응" 으로 읽으면 위 버그가 재발한다.
            if a in n and len(a) >= 0.7 * len(n):
                hit = True
                break
        if not hit:
            unaccounted.append((f, body))

    # ⚠⚠ 심각도 내림차순. 접히는 쪽이 **덜 중요한 쪽**이어야 한다(위 WEIGHT 주석).
    unaccounted.sort(key=lambda t: -severity(t[1]))
    return unaccounted, total_removed


def main():
    raw = sys.stdin.buffer.read().decode("utf-8", "replace").lstrip("﻿").strip()
    data = json.loads(raw)

    command = (data.get("tool_input") or {}).get("command")
    if not isinstance(command, str):
        return

    repos = commit_clauses(command)
    if not repos:
        return

    hits = []
    total = 0
    bal = []
    baseline_staged = False
    for repo in repos:
        path = repo or data.get("cwd") or WORKSPACE
        if not under_workspace(path):
            continue
        files = staged_files(path)
        bal.extend(balance_hits(files))
        if any("docs/baseline-metrics.txt" in f for f in files):
            baseline_staged = True
        diff_text = staged_md_diff(path)
        if diff_text is None:
            continue
        found, tot = analyze(diff_text)
        hits.extend(found)
        total += tot

    if not hits and not bal:
        return

    lines = []

    # ── 검사 2. 밸런스 파일 (§5-D / L3) ──
    if bal:
        lines.append("⚠⚠ L3 — 이 커밋에 **밸런스 파일**이 들어 있다: " + ", ".join(sorted(set(bal))))
        lines.append("   `balance-audit` 기준선 대조 없이 보고하지 마라. §5-D 는 **같은 커밋에"
                     " `docs/baseline-metrics.txt` 갱신**까지를 절차로 둔다.")
        if baseline_staged:
            lines.append("   ✅ `docs/baseline-metrics.txt` 가 같이 staged 돼 있다.")
        else:
            lines.append("   ⛔ **`docs/baseline-metrics.txt` 가 staged 되지 않았다.**"
                         " 수치를 바꾸지 않았다면(주석·출력 형식만) 괜찮다 —"
                         " 바꿨다면 기준선을 다시 뜨고 같은 커밋에 넣어라.")
        lines.append("")

    if not hits:
        emit_warning("\n".join(lines))
        return

    # ── 검사 1. 위험 표식이 붙은 줄의 삭제 (L10) ──
    lines += [
        "⚠⚠ L10 — 이 커밋에서 **위험 표식이 붙은 줄 %d개가 사라진다**"
        " (문서 삭제 줄 전체 %d개 중)." % (len(hits), total),
        "   L10: *\"실패한 시도와 반증을 지우지 않는다. 추정이면 추정이라고 쓴다.\"*",
        "   ⚠ 지우는 것이 맞다면 **무효 표시로 남겨라**(선례: `disciple-inheritance-loop.md`"
        " 의 *\"⛔ 귀결 ④는 무효다\"*). 옮기는 것이면 **옮긴 곳을 커밋 메시지에 적어라.**",
        "",
    ]
    for f, body in hits[:MAX_SHOW]:
        text = body if len(body) <= 160 else body[:157] + "..."
        lines.append("   − %s: %s" % (f or "?", text))
    if len(hits) > MAX_SHOW:
        lines.append("   … 나머지 %d개는 접었다(상한 %d). `git diff --cached -U0 -- '*.md'`"
                     " 로 전부 본다." % (len(hits) - MAX_SHOW, MAX_SHOW))
    lines.append("")
    lines.append("   ⚠ 이 훅은 표식이 붙은 줄만 본다 — **전수 감지가 아니다.**"
                 " 표식 없는 줄이 사라지는 것은 잡지 못한다.")

    emit_warning("\n".join(lines))


if __name__ == "__main__":
    try:
        main()
    except Exception:
        pass        # fail-open
    sys.exit(0)
