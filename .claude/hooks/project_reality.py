# -*- coding: utf-8 -*-
"""프로젝트 실물 현황을 매 세션 주입한다 (2026-12-19 신설).

⛔⛔ **왜 생겼나 — 사용자 지적이 계기다.**

  *"너가 unity로 만든건 그냥 웹페이지 클릭 버튼 같은것들 밖에 없잖아. 그건 게임이 아니야."*
  *"조사 한번도 안해보고. 초기 조사 사항에서 안됀다고 했다고 그냥 손놔두고 있을거야?"*

  2026-12-19 에 드러난 것:
    ⓐ `CLAUDE.md` §9 가 *"애니메이션 = 사실상 없음 · 매우 비쌈"* 이라고 **조사 없이** 적어 뒀고,
       세션이 5개월간 그 한 줄을 **근거로 인용하며** 아무것도 안 했다.
    ⓑ ⛔⛔ 그런데 **`com.unity.2d.animation` 10.2.1 이 프로젝트에 처음부터 깔려 있었다**
       (2D 템플릿이 넣어 줬다). 골격 애니메이션·Skinning Editor·Sprite Library·IK 가 전부.
       **내 손 안의 것을 5개월간 안 봤다.**
    ⓒ 이미지 에셋이 **0장**인 것도 사용자가 말하기 전까지 아무도 세지 않았다.

  ⇒ §10 과 같은 계열의 처방이다 — **"안 찾은 것을 도구가 들이민다."**
    문서에 *"조사해라"* 라고 적는 것으로는 안 됐다(실제로 §4 가 이미 그렇게 적고 있었다).
    그래서 **찾아야 알 수 있는 것을 이미 거기 있는 것으로** 바꾼다.

⚠ **이 훅은 판정하지 않는다.** 숫자만 낸다. *"이미지 0장이니 나쁘다"* 는 사람이 읽는 것이고,
  훅이 하는 일은 **그 0 을 안 보이게 두지 않는 것**이다.

⚠ fail-open 이다. 선례(`guard_logs`·`guard_balance`·`session_banner`)대로 무슨 일이 있어도 exit 0.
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
PROJECTS = os.path.join(ROOT, "projects")

# 이미지·그림 자산으로 치는 확장자. ⚠ `.asset` 은 제외한다 — URP 설정 파일이 섞인다.
ART_EXT = (".png", ".jpg", ".jpeg", ".psd", ".psb", ".aseprite", ".ase", ".tga", ".svg")
# 소리.
SND_EXT = (".wav", ".mp3", ".ogg", ".aiff")

# 기능 패키지만 본다(모듈·에디터 기본은 소음이다).
PKG_PREFIX = ("com.unity.2d.", "com.unity.feature.", "com.unity.cinemachine",
              "com.unity.timeline", "com.unity.inputsystem", "com.unity.render-pipelines.")

SKIP_DIRS = {"Library", "Temp", "obj", "bin", "Logs", "UserSettings", ".git", "node_modules"}


def walk_assets(assets_dir):
    """Assets 아래를 훑어 확장자별 개수와 스크립트 수를 센다."""
    art = 0
    snd = 0
    scenes = 0
    unity_scripts = 0
    core_scripts = 0
    for base, dirs, files in os.walk(assets_dir):
        dirs[:] = [d for d in dirs if d not in SKIP_DIRS]
        low_base = base.replace("\\", "/")
        for f in files:
            lf = f.lower()
            if lf.endswith(ART_EXT):
                art += 1
            elif lf.endswith(SND_EXT):
                snd += 1
            elif lf.endswith(".unity"):
                scenes += 1
            elif lf.endswith(".cs"):
                if "/Scripts/Unity" in low_base:
                    unity_scripts += 1
                elif "/Scripts/Core" in low_base:
                    core_scripts += 1
    return art, snd, scenes, unity_scripts, core_scripts


def read_packages(proj):
    """packages-lock.json 에서 기능 패키지와 버전을 뽑는다."""
    path = os.path.join(proj, "Packages", "packages-lock.json")
    out = []
    try:
        data = json.load(io.open(path, encoding="utf-8"))
        deps = data.get("dependencies", {})
        for name in sorted(deps):
            if name.startswith(PKG_PREFIX):
                ver = deps[name].get("version", "?")
                out.append((name, ver))
    except Exception:
        return None
    return out


def grep_count(assets_dir, needles):
    """Unity 층 .cs 중 needles 중 하나라도 쓰는 파일 수."""
    hit = 0
    for base, dirs, files in os.walk(assets_dir):
        dirs[:] = [d for d in dirs if d not in SKIP_DIRS]
        if "/Scripts/Unity" not in base.replace("\\", "/"):
            continue
        for f in files:
            if not f.endswith(".cs"):
                continue
            try:
                text = io.open(os.path.join(base, f), encoding="utf-8", errors="replace").read()
            except Exception:
                continue
            if any(n in text for n in needles):
                hit += 1
    return hit


def report(proj_name, proj):
    assets = os.path.join(proj, "Assets")
    if not os.path.isdir(assets):
        return []
    art, snd, scenes, uscript, cscript = walk_assets(assets)
    lines = []
    lines.append("  [%s]" % proj_name)
    flag = "  ⛔ **그림이 한 장도 없다**" if art == 0 else ""
    lines.append("    이미지 자산 %d장%s · 소리 %d개 · 씬 %d개" % (art, flag, snd, scenes))
    lines.append("    스크립트 — Core %d개 · Unity 층 %d개" % (cscript, uscript))

    # 스프라이트·애니메이션을 실제로 **쓰고 있는가**. 깔린 것과 쓰는 것은 다르다.
    anim_use = grep_count(assets, ("SpriteRenderer", "Animator", "AnimationClip",
                                   "SpriteLibrary", "SpriteResolver"))
    lines.append("    스프라이트·애니메이션을 쓰는 Unity 스크립트: %d개%s"
                 % (anim_use, "  ⛔ **아무도 안 쓴다**" if anim_use == 0 else ""))

    pkgs = read_packages(proj)
    if pkgs is None:
        lines.append("    ⚠ packages-lock.json 을 읽지 못했다")
    elif not pkgs:
        lines.append("    ⚠ 기능 패키지가 잡히지 않았다")
    else:
        lines.append("    ⭐ **이미 설치된 기능 패키지 — 없다고 단정하기 전에 여기를 본다**:")
        for name, ver in pkgs:
            lines.append("       %s  %s" % (name.ljust(34), ver))
    return lines


HEADER = (
    "\n"
    "-------- 프로젝트 실물 현황 (훅이 매 세션 실측 — 손으로 고치지 않는다) --------\n"
    "⛔⛔ **\"없다\" · \"안 된다\" · \"비싸다\" 를 적기 전에 이 목록을 본다.**\n"
    "   2026-12-19 — 세션이 *\"애니메이션 사실상 불가\"* 라고 **조사 없이** 적어 두고 5개월간\n"
    "   그 한 줄을 인용했는데, **`com.unity.2d.animation` 이 처음부터 깔려 있었다.**\n"
    "   같은 날 이미지 자산이 **0장**인 것도 사용자가 말하기 전까지 아무도 세지 않았다.\n"
    "⚠ 이 표는 **숫자만 낸다. 좋다/나쁘다는 사람이 읽는다.**\n"
)


def main():
    if not os.path.isdir(PROJECTS):
        return
    body = []
    for name in sorted(os.listdir(PROJECTS)):
        proj = os.path.join(PROJECTS, name)
        if not os.path.isdir(proj):
            continue
        body.extend(report(name, proj))
    if not body:
        return
    sys.stdout.write(HEADER)
    sys.stdout.write("\n".join(body) + "\n")


try:
    main()
except Exception:
    # fail-open — 배너가 세션 시작을 막으면 안 된다.
    pass
sys.exit(0)
