# -*- coding: utf-8 -*-
"""문서에 "불가·없음·비쌈" 판정을 **새로 적는 순간** 근거를 들이민다 (2026-12-19 신설).

⛔⛔ **왜 생겼나**

  `CLAUDE.md` §9 에 이렇게 적혀 있었다:

      | 애니메이션 (스프라이트 시트) | 사실상 없음 | **매우 비쌈** |
      | 일관된 프레임 시퀀스를 생성툴로 얻기 어렵다 |

  **조사를 한 번도 안 하고 적은 줄이다.** 근거는 *로컬 툴 목록*(Blender·Maya 없음, PIL 만)이었고,
  **Unity 프로젝트에서 가장 먼저 볼 에셋스토어를 열지 않았다.** 그리고 5개월간 세션들이
  그 한 줄을 **근거로 인용하며** 아트 작업을 미뤘다. 결과는 **이미지 자산 0장**.

  ⛔ 실제로는 `com.unity.2d.animation` 10.2.1 이 **처음부터 프로젝트에 깔려 있었고**,
    Unity 공식 **무료** 에셋(`2D Characters | Animation Samples`)이 URP 2D 로 나와 있었다.
    그리고 근거 문장 자체가 틀렸다 — **골격 애니메이션은 프레임을 그리지 않고 뼈를 움직인다.**

  사용자 지적: *"조사 한번도 안해보고. 초기 조사 사항에서 안됀다고 했다고 그냥 손놔두고 있을거야?"*

⚠⚠ **왜 문서가 아니라 훅인가** — 사용자가 짚은 구조적 이유다:

  *"너는 수정사항을 항상 넣어둔다하고 바뀐데로 지키지 않는거 같아. 최초부터 올바른 명령이
   md에 안쓰이면 이후에 아무리 고쳐써도 행동변경이 안돼는거 같아."*

  §4 가 이미 *"대조 근거는 그 자리 주석에 남긴다"* 와 마커 체계(✅/⚠/⚠⚠)를 적고 있었는데
  **지켜지지 않았다.** §5-D·§5-B 의 선례대로 **기억에 기대는 규율은 샌다.** 그래서 검사로 옮긴다.

⚠ **이 훅은 판정하지 않고 차단하지도 않는다.**
  *"애니메이션은 불가"* 가 **참일 수도 있다.** 훅이 요구하는 것은 **마커 한 글자**다 —
  §4 가 이미 의무화한 ✅(검증됨) / ⚠(미검증·가정) / ⛔ 중 하나.
  **"불가" 라고 쓰는 것은 자유이고, "확인 안 하고 쓰는 것" 만 걸린다.**

⚠ fail-open. 선례대로 무슨 일이 있어도 exit 0 · allow.
"""

import io
import json
import os
import sys

try:
    sys.stdout.reconfigure(encoding="utf-8")
except Exception:
    pass

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

# ── 걸러낼 판정 표현 ──────────────────────────────────────────────────────────
#   ⚠ 넓게 잡으면 소음이 되어 훅 자체가 무시된다(§5-D 의 "선택적 관찰" 과 같은 병).
#     그래서 **능력·조달 가능성에 대한 단정**만 본다.
VERDICTS = (
    "불가능", "불가", "사실상 없음", "사실상 불가", "조달 수단 없음", "조달 수단이 없다",
    "수단 없음", "미확보", "전무", "매우 비쌈", "얻기 어렵다", "할 수 없다",
    "지원하지 않는다", "방법이 없다", "존재하지 않는다",
)

# ── 마커가 하나라도 있으면 통과 ───────────────────────────────────────────────
#   §4 의 마커 체계 그대로다. ⚠ 를 달았다면 "미검증임을 알고 쓴다" 는 뜻이라 정직하다.
MARKERS = ("✅", "⚠", "⛔", "~~")

CHECKLIST = """⛔⛔ **"없다·안 된다·비싸다" 를 새로 적고 있다 — 마커(✅/⚠/⛔)가 없다.**

확인한 줄:
%s

§4 는 마커를 **의무**로 적는다 — ✅ 검증됨(어느 문서·어느 파일로 확인했는지까지) /
⚠ 미검증·가정 / ⚠⚠ 실행 테스트 반영. **마커 한 글자만 붙이면 통과한다.**
*"불가"* 라고 쓰는 것은 자유다. **확인 안 하고 쓰는 것**이 걸린 것이다.

⚠⚠ **2026-12-19 선례** — §9 에 *"애니메이션 = 사실상 없음 · 매우 비쌈"* 이 **조사 없이**
적혔고, 5개월간 세션들이 그 한 줄을 **근거로 인용하며** 아트를 미뤘다(이미지 자산 **0장**).
실제로는 ⓐ `com.unity.2d.animation` 이 **처음부터 깔려 있었고** ⓑ Unity 공식 **무료** 에셋이
URP 2D 로 나와 있었으며 ⓒ 근거 문장(*"프레임 시퀀스를 못 얻는다"*)부터 틀렸다 —
**골격 애니메이션은 프레임을 그리지 않고 뼈를 움직인다.**

적기 전에 볼 곳 — **싼 것부터**:
  1. **세션 배너의 「프로젝트 실물 현황」** — 이미 설치된 패키지가 거기 다 찍힌다
  2. **`Packages/packages-lock.json`** — 우리가 가진 것
  3. **Unity 에셋스토어** — 무료가 많다. Unity Technologies 공식 샘플 포함
  4. **공식 문서**(`docs.unity3d.com`, Unity 6 / 6000.0) — `docs-lookup` 에 위임
  5. 그래도 모르면 **⚠ 를 달아 미검증으로 남긴다.** 단정하지 않는다"""


def added_lines(tool, inp):
    """이번 편집으로 **새로 들어가는** 줄만 추린다."""
    if tool == "Edit":
        old = set((inp.get("old_string") or "").splitlines())
        return [l for l in (inp.get("new_string") or "").splitlines() if l not in old]
    if tool == "Write":
        new = (inp.get("content") or "").splitlines()
        path = inp.get("file_path") or ""
        try:
            old = set(io.open(path, encoding="utf-8").read().splitlines())
        except Exception:
            old = set()          # 새 파일이면 전부 신규다
        return [l for l in new if l not in old]
    return []


def main():
    # ⛔⛔ **stdin 을 `sys.stdin` 으로 읽으면 안 된다** (2026-12-19 재생 테스트가 잡았다).
    #   Windows 기본 인코딩이 cp949 라 **UTF-8 로 들어온 한글 JSON 이 깨지거나 예외가 난다.**
    #   그러면 fail-open 이 삼켜서 **"잡아야 할 3건을 0건 보고"** 한다 —
    #   `guard_docdel` 첫 판이 *"75개를 찾아 놓고 0개를 보고"* 한 것과 **같은 형태**다.
    try:
        payload = json.loads(sys.stdin.buffer.read().decode("utf-8", "replace"))
    except Exception:
        return
    tool = payload.get("tool_name") or ""
    if tool not in ("Edit", "Write"):
        return
    inp = payload.get("tool_input") or {}
    path = (inp.get("file_path") or "").replace("\\", "/")
    if not path.lower().endswith(".md"):
        return
    # 작업공간 안에서만. 바깥 문서는 우리 규율이 아니다.
    if ROOT.replace("\\", "/").lower() not in path.lower():
        return

    hits = []
    for line in added_lines(tool, inp):
        stripped = line.strip()
        if not stripped or stripped.startswith(">"):
            continue                      # 인용(사용자 발언)은 내 단정이 아니다
        if not any(v in stripped for v in VERDICTS):
            continue
        if any(m in stripped for m in MARKERS):
            continue                      # 마커가 있다 — 통과
        hits.append(stripped)

    if not hits:
        return

    shown = "\n".join("    " + (h[:160] + ("…" if len(h) > 160 else "")) for h in hits[:8])
    if len(hits) > 8:
        shown += "\n    … 외 %d줄" % (len(hits) - 8)

    print(json.dumps({
        "hookSpecificOutput": {
            "hookEventName": "PreToolUse",
            "permissionDecision": "allow",      # ⚠ 차단형이 아니다 — 참일 수도 있다
            "additionalContext": CHECKLIST % shown,
        }
    }, ensure_ascii=False))


try:
    main()
except Exception:
    pass
sys.exit(0)
