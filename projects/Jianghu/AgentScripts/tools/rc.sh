# rc.sh — 다시 컴파일하고 끝날 때까지 기다린다. 오류가 있으면 파일과 줄이 나온다.
. "$(dirname "$0")/env.sh"; editor
$U command script recompile >/dev/null; sleep 4
for i in $(seq 1 30); do o=$($U command script recompile_status --json 2>/dev/null); echo "$o" | grep -qE '"(completed|up_to_date)"' && break; sleep 2; done
echo "$o" | head -c 3000; echo
