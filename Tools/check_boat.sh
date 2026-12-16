#!/bin/zsh
# Plays parts of the boat's round trip in a built player, hidden, each under three minutes: launch fish island rest home continue (after home). All without names.
# Reports and pictures of each run: a new folder Logs/boat-runs/run-NN. -s skips making the scene and the player.
cd "${0:a:h}/.."; n=1; while [[ -e Logs/boat-runs/run-${(l:2::0:)n} ]]; do ((n++)); done; D=$PWD/Logs/boat-runs/run-${(l:2::0:)n}; mkdir -p $D
if [[ $1 == -s ]]; then shift; else Tools/unity.sh BoatBuilder.Try 'BOAT TRIED' && Tools/unity.sh BoatBuilder.BuildPlay 'BOAT PLAYER BUILT' || exit 1; fi
(( $# )) || set -- launch fish island rest home continue
for stage in "$@"; do
  while [[ -e /tmp/wildcamping-unity-1 && -e /tmp/wildcamping-unity-2 ]]; do sleep 3; done # both taken: somebody is measuring
  open -g -j -n -W -a "$PWD/Builds/Boat.app" --args -boatcheck $D $stage -logFile $D/player-$stage.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720
  echo "--- $stage"; cat $D/report-$stage.txt
done
