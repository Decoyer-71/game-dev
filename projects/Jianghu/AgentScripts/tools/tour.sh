# tour.sh <저장 이름> <고을> <새 폴더> "<걸음>" [시간제한]   저장은 saves/<이름>.txt. REFRESH=1 이면 그림을 다시 들여오고 컴파일한다. W H C 는 모음 그림의 칸. MUTE=true 면 소리를 끈다(사용자가 게임을 하는 동안).
. "$(dirname "$0")/env.sh"; editor; fresh "$3"
sed "s/^\(무인\t[^\t]*\t\)[^\t]*/\1$2/" "$SAVES/${1%.txt}.txt" > "$SAVEDIR/journey_walk.txt"
$U command editor.playmode stop >/dev/null; sleep 1
[ -n "$REFRESH" ] && refresh
eval_cs 'UnityEditor.EditorUtility.audioMasterMute = '"${MUTE:-false}"'; return 1;'
$U command editor.playmode start >/dev/null; sleep 5
$U command script run --file AgentScripts/dots/ScreenTour.cs --entry ScreenTour.Run --args "[\"$SHOTS/$3\",\"$4\"]" --timeout ${5:-90} 2>&1 | quiet | tail -30
sheet "$3" ${W:-800} ${H:-450} ${C:-2}
