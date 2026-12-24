# nat.sh <모음 그림 이름> <모델...>   블렌더로 나눠 짓고 비스듬히 본 모습을 한 장에 모은다. 에디터를 쓰지 않으니 자물쇠가 필요 없다.
. "$(dirname "$0")/env.sh"; export SMALL=1
out=$1; shift; mkdir -p "$SHOTS/look"
echo $* | tr ' ' '\n' | xargs -P6 -n1 sh -c '$B -b --factory-startup -P AgentScripts/blender/build.py -- "$@" 2>&1 | grep -a "지음\|Error\|error\|line [0-9]"' _
echo $* | tr ' ' '\n' | xargs -P7 -I{} sh -c '$B -b ArtDrafts/models/{}.blend -P AgentScripts/blender/look.py -- $SHOTS/look/{}.png ${TURN:-20} >/dev/null 2>&1'
python "$TOOLS/lk.py" "$SHOTS/look" "$SHOTS/$out.png" ${C:-7} $*; echo "→ $SHOTS/$out.png"
