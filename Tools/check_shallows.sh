#!/bin/zsh
# Plays Camp/ShallowsPlay.cs in the built game, hidden: shallows (plants, walker, boat) or holding (the fish one sees). Tools/check_shallows.sh <stage...>, after a build at Builds/WildCamping.app (APP=<name> for another one).
# Pictures and reports: a new folder Logs/shallows/run-NN. Ends with 1 when a line says WRONG or a report is missing its last picture.
cd "${0:a:h}/.."
n=1; while [[ -e Logs/shallows/run-${(l:2::0:)n} ]]; do (( n++ )); done
D=$PWD/Logs/shallows/run-${(l:2::0:)n}; source Tools/outside.sh; bad=0
for stage in "$@"; do
  mkdir -p $D/$stage
  # Both turns taken means that somebody is measuring.
  while [[ -e /tmp/wildcamping-unity-1 && -e /tmp/wildcamping-unity-2 ]]; do sleep 2; done
  open -g -j -n -W -a "$PWD/Builds/${APP:-WildCamping}.app" --args -ApplePersistenceIgnoreState YES -campcheck $D/$stage $stage -logFile $D/$stage/player.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720
  echo "== $stage"; cat $D/$stage/report-$stage.txt || bad=1
  grep -q WRONG $D/$stage/report-$stage.txt && bad=1
  [[ -n $(print $D/$stage/5-*.jpg(N)) ]] || { echo "WRONG it did not get to the end"; bad=1; }
done
echo "PICTURES $D"; exit $bad
