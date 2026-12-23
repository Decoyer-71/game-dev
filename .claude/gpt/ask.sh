#!/usr/bin/env bash
# GPT(Codex)에게 일을 맡기고 답을 받는다. 커밋은 하지 않는다 — 결과는 Claude 가 확인한다.
#   ask.sh <할 일.md> <답.md> [이어갈 대화 id 또는 -] [보여 줄 그림...]
# 마지막 줄에 대화 id 를 찍는다. 같은 일을 고칠 때는 그 id 로 이어간다(맥락이 남는다).
# 쓰기는 projects/Jianghu 안으로 묶인다(샌드박스). 밖은 묻지 않고 실패한다.
set -u
export CODEX_HOME=D:/Tools/codex/home
codex=/d/Tools/codex/bin/codex.exe
task=$1 answer=$2 thread=${3:--}
shift $(( $# < 3 ? $# : 3 ))
pictures=(); for picture in "$@"; do pictures+=(-i "$picture"); done
log="${answer%.md}.jsonl"
cd /d/GameDev/projects/Jianghu || exit 1
if [ "$thread" = "-" ]; then
  "$codex" exec -s workspace-write ${pictures[@]+"${pictures[@]}"} --json -o "$answer" - < "$task" > "$log" 2> "${answer%.md}.err"
else
  "$codex" exec -s workspace-write resume "$thread" ${pictures[@]+"${pictures[@]}"} --json -o "$answer" - < "$task" > "$log" 2> "${answer%.md}.err"
fi
code=$?
echo "exit $code"
[ $code -ne 0 ] && tail -5 "${answer%.md}.err"
grep -o '"thread_id":"[^"]*"' "$log" | head -1
exit $code
