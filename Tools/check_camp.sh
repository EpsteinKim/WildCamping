#!/bin/zsh
# Builds a player from the scene CampLifeCheck.Dress made and plays the camp's chores in it, hidden. Report and pictures: Logs/campplay. -s skips the build.
cd "${0:a:h}/.."; D=$PWD/Logs/campplay; rm -rf $D; mkdir -p $D
[[ $1 == -s ]] || Tools/unity.sh CampLifeCheck.BuildPlay 'CAMP PLAYER BUILT' || exit 1
for stage in 1 2; do
  open -g -j -n -W -a "$PWD/Builds/CampLife.app" --args -campcheck $D $stage -logFile $PWD/Logs/camp-player-$stage.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720
  cat $D/report-$stage.txt
done
