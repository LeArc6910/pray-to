#!/bin/bash
# Endgame boss bots over many seeds (Docs/BossRework.md 2): wins, time and damage taken for a bot that always rolls, one
# that misses a roll in five, and one that misses two in five. Usage, from the repo root after
# `dotnet build DevTools/CoreSandbox -c Release`:
#   DevTools/CoreSandbox/boss-seeds.sh <boss> [seeds, default 20]
boss=$1; seeds=${2:-20}
dll=DevTools/CoreSandbox/bin/Release/net8.0/CoreSandbox.dll
kit=stardust
case $boss in
  plague_marshal) kit=void level=47 ;;
  royal_colossus) kit=void level=50 ;;
  gate_twins) level=53 ;;
  hero_kyle) level=56 ;;
  old_demon_king) level=57 ;;
  red_dragon) level=59 ;;
  *) level=60 ;;
esac
gear=${kit}_sword,${kit}_armor,${kit}_helmet,${kit}_boots,${kit}_ring,${kit}_amulet
out=$(mktemp -d)
for miss in 0 0.2 0.4; do
  for s in $(seq $seeds); do
    (dotnet $dll --boss 600 $s --boss-id $boss --arena form --gear $gear --classes warrior,fire_mage --reaction 0.5 --level $level --build --roll-miss $miss > $out/$miss.$s.txt 2>&1) &
    while [ $(jobs -r | wc -l) -ge $(nproc) ]; do wait -n; done
  done
done
wait
for miss in 0 0.2 0.4; do
  for s in $(seq $seeds); do
    f=$out/$miss.$s.txt
    down=$(grep -oE '사망 [0-9]+' $f | head -1 | grep -oE '[0-9]+')
    time=$(grep -oE '처치: [0-9.]+초' $f | head -1 | grep -oE '[0-9.]+')
    hurt=$(grep -oE '받은 피해 [0-9]+' $f | head -1 | grep -oE '[0-9]+')
    life=$(grep -oE '생명력 [0-9]+' $f | head -1 | grep -oE '[0-9]+')
    echo "${time:--} ${down:--1} ${hurt:-0} ${life:-1}"
  done | awk -v m=$miss '{n++; if ($1 != "-" && $2 == 0) {w++; t += $1} h += $3 / $4}
    END {printf "구르기 놓침 %d%%: 첫 도전 처치 %d/%d, 평균 %d초, 받은 피해 생명력의 %.1f배\n", m * 100, w, n, w ? t / w : 0, h / n}'
done
rm -rf $out
