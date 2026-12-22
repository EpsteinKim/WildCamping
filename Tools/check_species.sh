#!/bin/zsh
# Catches one fish of each named kind where it lives, hidden, and takes pictures: crucian carp smelt mandarin masu lenok taimen eel, and notebook, signs; also moon, spawn, clues, follow, alive, fights, lean, moonlit (Assets/Scripts/Camp/NewFishPlay.cs), hands-bank, hands-boat, hands-dusk, hands-net, hands-rock, hands-brook (HandsPlay.cs). Into a new folder Logs/species/run-NN.
# Tools/check_species.sh <name...>, after Tools/unity.sh Builder.Mac 'PLAYER BUILT'. Each game ends by itself within three minutes.
cd "${0:a:h}/.."
n=1; while [[ -e Logs/species/run-${(l:2::0:)n} ]]; do (( n++ )); done
D=$PWD/Logs/species/run-${(l:2::0:)n}; source Tools/outside.sh
for name in "$@"; do
  mkdir -p $D/$name
  while cmp -s /tmp/wildcamping-unity-1/pid /tmp/wildcamping-unity-2/pid; do sleep 2; done
  open -g -j -n -W -a "${APP:-$PWD/Builds/WildCamping.app}" --args -ApplePersistenceIgnoreState YES -campcheck $D/$name fish-$name -logFile $D/$name/player.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720
  echo "== $name"; cat $D/$name/report-fish-$name.txt
  grep -q '^done$' $D/$name/report-fish-$name.txt || echo "WRONG $name did not reach its end"
done
echo "PICTURES $D"
