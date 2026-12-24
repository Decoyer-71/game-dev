# ulock.sh <이름> <명령...> — Unity 에디터를 혼자 쓴다. 앞사람이 끝날 때까지 기다린다. 12분 넘은 자물쇠는 버려진 것으로 본다.
L="$(cd "$(dirname "$0")/../.." && pwd)/ArtDrafts/editor.lock"; who=$1; shift
for i in $(seq 1 4000); do          # 약 30분
  if mkdir "$L" 2>/dev/null; then echo "$who $(date +%H:%M:%S)" > "$L/who"; trap 'rm -f "$L/who"; for k in 1 2 3 4 5; do rmdir "$L" 2>/dev/null && break; [ -e "$L/who" ] && break; sleep 0.3; done' EXIT; EDITOR_LOCKED=1 "$@"; exit $?; fi
  if [ $((i % 30)) = 0 ] && [ -n "$(find "$L" -maxdepth 0 -mmin +12 2>/dev/null)" ]; then rm -f "$L/who"; rmdir "$L" 2>/dev/null; fi
  sleep 0.3                           # 순서가 없는 자물쇠다. 드물게 보면 계속 밀린다(2초일 때 30분을 못 얻은 적이 있다)
done
echo "에디터를 못 얻었다: $(cat $L/who 2>/dev/null)"; exit 9
