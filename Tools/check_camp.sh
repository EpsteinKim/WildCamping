#!/bin/zsh
# Builds a player from the scene CampLifeCheck.Dress made and plays the camp's chores in it, hidden. Report and pictures: Logs/campplay. -s skips the build.
cd "${0:a:h}/.."; D=$PWD/Logs/campplay; rm -rf $D; source Tools/outside.sh
[[ $1 == -s ]] || Tools/unity.sh CampLifeCheck.BuildPlay 'CAMP PLAYER BUILT' || exit 1
for stage in 1 2; do
  while cmp -s /tmp/wildcamping-unity-1/pid /tmp/wildcamping-unity-2/pid; do sleep 3; done # one run holds both: it is measuring
  # The game ends by itself after three minutes or at an exception; should it hang, this ends it.
  ( sleep 200; pkill -f -- "-campcheck $D $stage" ) & watch=$!
  open -g -j -n -W -a "$PWD/Builds/CampLife.app" --args -ApplePersistenceIgnoreState YES -campcheck $D $stage -logFile $PWD/Logs/camp-player-$stage.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720
  pkill -P $watch; kill $watch 2>/dev/null
  cat $D/report-$stage.txt
  grep -q '^done$' $D/report-$stage.txt || echo "WRONG $stage did not reach its end"
done
