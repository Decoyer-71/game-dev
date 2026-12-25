# stages.sh <새 폴더> <구도> <사람들> <무대...>   이야기 무대를 하나씩 찍는다. 늘 그림을 다시 들여온다.
. "$(dirname "$0")/env.sh"; editor; fresh "$1"
d=$1 f=$2 p=$3; shift 3
$U command editor.playmode stop >/dev/null; sleep 1
refresh; eval_cs 'UnityEditor.EditorUtility.audioMasterMute = false; return 1;'
$U command editor.playmode start >/dev/null; sleep 4
$U command script run --file AgentScripts/tools/StageTour.cs --entry StageTour.All --args "[\"$SHOTS/$d\",\"$*\",\"$f\",\"$p\"]" --timeout 100 2>&1 | quiet | tail -8
sheet "$d" ${W:-640} ${H:-360} ${C:-3}
