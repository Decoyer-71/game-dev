# t.sh [가장 많은 줄]   테스트를 셋으로 나눠 한꺼번에 돌린다. 빠뜨리는 테스트는 없다.
. "$(dirname "$0")/env.sh"; N=D:/Tools/dotnet/dotnet.exe; D=$(mktemp -d); trap 'rm -f "$D"/t?.txt; rmdir "$D"' EXIT
$N build Tools/CoreTests/CoreTests.csproj -v q 2>&1 | grep -E "error" | sort -u | head
run(){ $N test Tools/CoreTests/CoreTests.csproj --no-build --filter "$1" 2>&1 | grep -vE "^\s+at |^\s*$|스택 추적|스택|VSTest|이김, 이겼을" | grep -E "^\s+실패|Expected|But was|실패!|통과!|: |—" | grep -v "테스트 실행\|테스트 파일" | cut -c1-400 | head -${3:-30} > "$D/t$2.txt"; }
run "FullyQualifiedName~StoryContentTests" 1 $1 & run "FullyQualifiedName~CompanionTests" 2 $1 & run "FullyQualifiedName!~StoryContentTests&FullyQualifiedName!~CompanionTests" 3 $1 & wait
cat "$D/t1.txt" "$D/t2.txt" "$D/t3.txt"
