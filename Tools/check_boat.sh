#!/bin/zsh
# Plays the boat and the island in a built player, hidden, about ten minutes. Report and pictures: Logs/boat.
# -s skips making the scene and the player.
cd "${0:a:h}/.."; D=$PWD/Logs/boat; mkdir -p $D; rm -rf $D/save $D/*.jpg
[[ $1 == -s ]] || { Tools/unity.sh BoatBuilder.Try 'BOAT TRIED' && Tools/unity.sh BoatBuilder.BuildPlay 'BOAT PLAYER BUILT'; } || exit 1
for stage in 1 2; do
  open -g -j -n -W -a "$PWD/Builds/Boat.app" --args -boatcheck $D $stage -logFile $PWD/Logs/boat-player-$stage.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720
  cat $D/report-$stage.txt
done
