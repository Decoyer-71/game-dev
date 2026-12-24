# 도구들이 함께 쓰는 자리. 다른 도구가 `. "$(dirname "$0")/env.sh"` 로 부른다.
TOOLS="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
GAME="$(cygpath -m "$TOOLS/../..")"; TOOLS="$(cygpath -m "$TOOLS")"
SHOTS="$GAME/ArtDrafts/shots"; SAVES="$TOOLS/saves"                    # 찍은 것은 커밋하지 않는 곳에 쌓인다
SAVEDIR="$(cygpath -m "$LOCALAPPDATA")/../LocalLow/DefaultCompany/Jianghu"
B=D:/Tools/blender/blender-4.5.9-windows-x64/blender.exe
U=/d/Tools/unity/bin/unity.exe
export MSYS_NO_PATHCONV=1 UNITY_CLI_HOME=D:/Tools/unity PYTHONUTF8=1 TOOLS GAME SHOTS SAVES U B
mkdir -p "$SHOTS"; cd "$GAME"
eval_cs() { $U command script eval "$1" --auto-import >/dev/null; }
quiet() { grep -v '^$\|assemb' | cut -c1-600; }
refresh() { eval_cs 'AssetDatabase.Refresh(); return 1;'; bash "$TOOLS/rc.sh" | cut -c1-500; }
sheet() { python -W ignore "$TOOLS/sheet2.py" "$SHOTS/$1.jpg" "$2" "$3" "$4" "$SHOTS/$1"/*.png; echo "→ $SHOTS/$1.jpg"; }
fresh() { if [ -n "$(ls -A "$SHOTS/$1" 2>/dev/null)" ]; then echo "이미 있는 폴더다: $1 — 새 이름을 쓴다(옛 그림이 섞이면 확인이 거짓이 된다)"; exit 2; fi; mkdir -p "$SHOTS/$1"; }
# 에디터를 쓰는 도구는 이것을 먼저 부른다. ulock.sh 를 거치지 않았으면 멈춘다 — 남이 쓰는 중에 Play 를 끊거나 빌드를 걸지 않게.
editor() { [ -n "$EDITOR_LOCKED" ] || { echo "자물쇠 없이 에디터를 쓸 수 없다:  bash AgentScripts/tools/ulock.sh <이름> bash $0 ..."; exit 8; }; }
