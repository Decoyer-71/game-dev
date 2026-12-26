# calm.sh <명령...> — 여러 세션이 한 폴더를 함께 고칠 때, 남이 고치는 도중이라 컴파일이 깨져 있으면 나을 때까지(최대 3분) 기다렸다가 한다. ulock.sh 안에서 부른다.
cd "$(dirname "$0")/../.."
for i in 1 2 3 4 5 6 7 8 9; do
  bad=$(D:/Tools/dotnet/dotnet.exe build Tools/UnityLayerCheck/UnityLayerCheck.csproj -v q 2>&1 | grep -E "error (CS|MSB)" | sort -u | head -2)
  [ -z "$bad" ] && break
  echo "기다림 $i: $bad"; sleep 15
done
"$@"
