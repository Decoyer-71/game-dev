# folk.sh <이름…>   행인의 원화(ArtDrafts/raw/folk/행인_<이름>/work.png · walk.png, 초록 바탕)를 굽고 굴곡까지 뽑는다. 초록 원본은 green/ 에 남는다.
cd "$(dirname "$0")/../.." || exit 1
export PYTHONUTF8=1 PYTHONWARNINGS=ignore
one() {
  d=ArtDrafts/raw/folk/행인_$1; mkdir -p "$d/green"
  cp -n "$d/work.png" "$d/walk.png" "$d/green/"
  python AgentScripts/dots/unscreen.py "$d" "$d/green/work.png" "$d/green/walk.png" >/dev/null
  python AgentScripts/dots/pack_dots.py life "$d" "Assets/Resources/Dots/Life/행인_$1.png"
  had=; [ -e "Assets/Resources/Relief/Lotus/행인_$1.png" ] && had=1
  python AgentScripts/dots/give_relief.py "행인_$1" >/dev/null
  [ -z "$had" ] && rm -f "Assets/Resources/Relief/Lotus/행인_$1.png"
}
for n in "$@"; do one "$n" & done; wait
