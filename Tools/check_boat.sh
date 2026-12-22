#!/bin/zsh
# Plays parts of the boat's round trip in a built player, hidden, each under three minutes: launch fish island rest home continue (after home) rebuild. All without names.
# Reports and pictures of each run: a new folder Logs/boat-runs/run-NN. -s skips making the scene and the player.
cd "${0:a:h}/.."; n=1; while [[ -e Logs/boat-runs/run-${(l:2::0:)n} ]]; do ((n++)); done; D=$PWD/Logs/boat-runs/run-${(l:2::0:)n}; source Tools/outside.sh
if [[ $1 == -s ]]; then shift; else Tools/unity.sh BoatBuilder.Try 'BOAT TRIED' && Tools/unity.sh BoatBuilder.BuildPlay 'BOAT PLAYER BUILT' || exit 1; fi
(( $# )) || set -- launch fish island rest home continue rebuild
for stage in "$@"; do
  while cmp -s /tmp/wildcamping-unity-1/pid /tmp/wildcamping-unity-2/pid; do sleep 3; done # one run holds both: it is measuring
  # The game ends by itself after three minutes; should it hang, this ends it.
  ( sleep 200; pkill -f -- "-boatcheck $D $stage" ) & watch=$!
  open -g -j -n -W -a "$PWD/Builds/Boat.app" --args -ApplePersistenceIgnoreState YES -boatcheck $D $stage -logFile $D/player-$stage.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720
  pkill -P $watch; kill $watch 2>/dev/null
  echo "--- $stage"; cat $D/report-$stage.txt
done
