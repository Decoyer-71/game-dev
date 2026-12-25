# bld.sh — 게임 실행 파일(Builds/Gangho)을 짓는다. 몇 분 걸린다. 블렌더 물건을 짓는 것은 nat.sh 다. 빌드가 건드리는 설정 두 파일은, 빌드 전에 깨끗했을 때만 되돌린다.
. "$(dirname "$0")/env.sh"; editor
touched="ProjectSettings/ProjectSettings.asset Assets/UniversalRenderPipelineGlobalSettings.asset"
dirty=$(git status --porcelain -- $touched)
$U command editor.playmode stop >/dev/null; sleep 2   # Play 중에는 지어지지 않는다
$U command script run --file AgentScripts/build/BuildGame.cs --entry BuildGame.Run --timeout 580 2>&1 | tail -5
if [ -z "$dirty" ]; then git checkout -- $touched; else echo "빌드 전부터 고쳐져 있던 설정이라 되돌리지 않았다: $dirty"; fi
ls -l Builds/Gangho/Gangho.exe
