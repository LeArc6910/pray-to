#!/bin/bash
# The pace of every boss's fight (Docs/BossPace.md): kill time, telegraph to telegraph, the empty time after a blow and
# after a finisher, finisher to finisher; medians of each seed's, over the seeds. Usage, from the repo root after
# `dotnet build DevTools/CoreSandbox -c Release`:
#   DevTools/CoreSandbox/boss-pace.sh [seeds, default 3] [boss ...]
# DLL=<path> runs another build (one kept from before a change).
seeds=${1:-3}; shift
dll=${DLL:-DevTools/CoreSandbox/bin/Release/net8.0/CoreSandbox.dll}
bosses=${*:-cave_warden antlion crystal_queen mad_general tide_serpent crown_wraith lava_titan vein_eater void_lord shrine_samurai black_knight silk_mother plague_marshal royal_colossus gate_twins hero_kyle old_demon_king void_devourer fallen_apostle red_dragon black_hydra}
kit() {
  case $1 in
    cave_warden) echo copper 5 ;; antlion) echo iron 12 ;; crystal_queen) echo iron 14 ;; mad_general) echo iron 17 ;;
    tide_serpent) echo mithril 22 ;; crown_wraith) echo mithril 24 ;; lava_titan) echo mithril 25 ;; vein_eater) echo mithril 29 ;;
    shrine_samurai) echo obsidian 32 ;; void_lord) echo obsidian 34 ;; black_knight) echo void 42 ;; silk_mother) echo void 45 ;;
    plague_marshal) echo void 47 ;; royal_colossus) echo void 50 ;; gate_twins) echo stardust 53 ;; hero_kyle) echo stardust 56 ;;
    old_demon_king) echo stardust 57 ;; *) echo stardust 60 ;;
  esac
}
out=${OUT:-$(mktemp -d)}; mkdir -p $out
for b in $bosses; do
  read k level <<< "$(kit $b)"
  gear=${k}_sword,${k}_armor,${k}_helmet,${k}_boots,${k}_ring,${k}_amulet
  for s in $(seq $seeds); do
    dotnet $dll --boss 900 $s --boss-id $b --arena form --gear $gear --classes warrior,fire_mage --reaction 0.5 --level $level --build $EXTRA > $out/$b.$s.txt 2>&1 &
    while [ $(jobs -r | wc -l) -ge $(nproc) ]; do wait -n; done
  done
done
wait
mid() { sort -n | awk '{a[NR]=$1} END {if (NR) printf "%.1f", a[int((NR+1)/2)]; else printf "-"}'; }
of() { grep -h "$1" $out/$2.*.txt | grep -oP "$3" | mid; }
echo "보스 | 처치(초) | 깨운 횟수 | 예고 간격 | 일반 뒤 빈 시간 | 필살기 뒤 빈 시간 | 필살기 간격 | 필살기 횟수 | 겹침"
for b in $bosses; do
  echo "$b | $(of '^처치:' $b '처치: \K[0-9.]+')($(grep -l '^처치:' $out/$b.*.txt | wc -l)/$seeds) | $(of '깨운 횟수' $b '횟수 \K[0-9]+') | $(of '예고 시작 간격' $b '중앙 \K[0-9.]+') | $(of '일반 공격 뒤 빈' $b '중앙 \K[0-9.]+') | $(of '필살기 뒤 빈' $b '중앙 \K[0-9.]+') | $(of '필살기 이름 간격' $b '중앙 \K[0-9.]+') | $(of '필살기 이름 간격' $b '횟수 \K[0-9]+') | $(grep -hoP '표시 겹침: \K[0-9]+' $out/$b.*.txt | paste -sd+ | bc)"
done
