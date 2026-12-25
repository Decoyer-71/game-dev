# fields.sh <새 폴더> "<땅:x z|…>"   마을 땅의 그 자리에 서서 찍는다. REFRESH=1 이면 그림을 다시 들여오고 컴파일한다.
. "$(dirname "$0")/env.sh"; editor; fresh "$1"
$U command editor.playmode stop >/dev/null; sleep 1
[ -n "$REFRESH" ] && refresh
eval_cs 'UnityEditor.EditorUtility.audioMasterMute = false; return 1;'
$U command editor.playmode start >/dev/null; sleep 5
$U command script run --file AgentScripts/dots/FieldTour.cs --entry FieldTour.Run --args "[\"$SHOTS/$1\",\"$SAVES/heir3.txt\",\"$2\"]" --timeout 110 2>&1 | quiet | tail -30
sheet "$1" ${W:-640} ${H:-360} ${C:-3}
