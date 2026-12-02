#!/bin/bash
# Rift defense bots over many seeds (Docs/RiftDefense.md 12절 D7): one line per seed and stage, then how many of the
# seeds each stage held. Usage, from the repo root after `dotnet build DevTools/CoreSandbox -c Release`:
#   DevTools/CoreSandbox/rift-seeds.sh <level> <from stage> <to stage> "<--rift options>" <seed>...
# RIFT_SPARES, RIFT_SHEET and the other RIFT_ variables pass through.
level=$1; from=$2; to=$3; extra=$4; shift 4
dll=DevTools/CoreSandbox/bin/Release/net8.0/CoreSandbox.dll
out=$(mktemp -d)
for s in "$@"; do
  (RIFT_FROM=$from dotnet $dll --rift $level $to $s $extra > $out/$s.txt 2>&1) &
  while [ $(jobs -r | wc -l) -ge $(nproc) ]; do wait -n; done
done
wait
for s in "$@"; do
  grep -E "^ +[0-9]+ +(예|아니오)" $out/$s.txt | awk -v s=$s '{print "seed "s" 단계 "$1" "$2" 물결 "$4" 탑 "$5" 사망 "$6" 접사 "$NF}'
done | sort -k4n -k2n | tee $out/all.txt
awk '{n[$4]++; if ($5 == "예") w[$4]++} END {for (k in n) print k "단계 막음 " w[k] + 0 "/" n[k]}' $out/all.txt | sort -n
rm -rf $out
