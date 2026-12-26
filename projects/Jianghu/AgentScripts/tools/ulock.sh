# ulock.sh <이름> <명령...> — Unity 에디터를 혼자 쓴다. 먼저 온 순서대로 기다린다(약 40분). 12분 넘은 자물쇠는 버려진 것으로 본다.
A="$(cd "$(dirname "$0")/../.." && pwd)/ArtDrafts"; L="$A/editor.lock"; Q="$A/editor.queue"; who=$1; shift
mkdir -p "$Q"; T="$Q/$(date +%s%N)-$who-$$"; : > "$T"          # 번호표. 기다리는 동안 새로 만져 살아 있음을 알린다
trap 'rm -f "$T"' EXIT; trap 'exit 130' INT TERM
until=$((SECONDS + 2400)); beat=-9
while [ $SECONDS -lt $until ]; do
  if [ $((SECONDS - beat)) -ge 5 ]; then
    touch "$T"; beat=$SECONDS
    find "$Q" -type f -mmin +1 -delete 2>/dev/null          # 죽은 사람의 번호표
    if [ -n "$(find "$L" -maxdepth 0 -mmin +12 2>/dev/null)" ]; then rm -f "$L/who"; rmdir "$L" 2>/dev/null; fi
  fi
  first=; for f in "$Q"/*; do first=$f; break; done          # 이름이 시각이라 맨 앞이 가장 먼저 온 사람이다
  if [ "$first" = "$T" ] && mkdir "$L" 2>/dev/null; then
    echo "$who $(date +%H:%M:%S)" > "$L/who"; rm -f "$T"
    trap 'rm -f "$L/who"; for k in 1 2 3 4 5; do rmdir "$L" 2>/dev/null && break; [ -e "$L/who" ] && break; sleep 0.3; done' EXIT
    EDITOR_LOCKED=1 "$@"; exit $?
  fi
  sleep 0.4
done
echo "에디터를 못 얻었다: $(cat "$L/who" 2>/dev/null)"; exit 9
