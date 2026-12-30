#!/usr/bin/env bash
# 전후 비교 그림을 한 번에: run.sh <이름> <지금 판 저장소> <새 판 저장소> <나갈 폴더>
# 두 저장소의 그림 코드로 같은 장면을 뽑아(Looks.<이름>.cs) 페이지 파일로 묶는다
set -e
here=$(cd "$(dirname "$0")" && pwd); id=$1; out=$4; work=$(mktemp -d)
for tag in now new; do
  repo=$2; [ $tag = new ] && repo=$3
  ( dotnet build -c Release -v q "$here/LookPage.csproj" -p:Tag=$tag -p:Repo="$(cd "$repo" && pwd)" > "$work/$tag.log" 2>&1 || { grep error "$work/$tag.log" | sort -u | head; exit 1; }
    dotnet "$here/bin/$tag/LookPage.dll" "$id" "$work/$tag" ) &
  pids="$pids $!"
done
for p in $pids; do wait "$p"; done
python3 -I "$here/pack.py" "$work/now" "$work/new" "$out"
rm -rf "$work"
