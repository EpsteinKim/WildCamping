#!/bin/zsh
# Fishes with the fly, the lure or bait in a built game, hidden. Stages: fly (stream, noon), pool (plunge pool, evening), lure, bait (finds, baiting, float), rods (rest, Q, saves), boat (fly, trailing lure, fish under the hull, landing), snag (trunk, weeds, break, new lure), release (fly and lure), rises (every kind), reading (rises in a brook pool),
# first, nymph, ledger, tying, retrieves, mend, soft, glow (MethodPlay.cs: the newer ways, as a newcomer with only the words on screen; add -pad to any of them for the pad's words).
# APP=<full path of a built game> plays that one. Build first: Tools/unity.sh TackleBuilder.BuildCheck 'TACKLE PLAYER BUILT'. Pictures and report: a new folder Logs/tackle/<stage>-NN each time.
cd "${0:a:h}/.."
APP=${APP:-$PWD/Builds/TackleCheck.app}
for stage in "$@"; do
  n=1; while [[ -e Logs/tackle/$stage-${(l:2::0:)n} ]]; do (( n++ )); done
  D=$PWD/Logs/tackle/$stage-${(l:2::0:)n}; source Tools/outside.sh
  # One run holding both turns is measuring.
  while cmp -s /tmp/wildcamping-unity-1/pid /tmp/wildcamping-unity-2/pid; do sleep 2; done
  open -g -j -n -a "$APP" --args -ApplePersistenceIgnoreState YES -tacklecheck $D $stage -logFile $D/player.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720
  for i in {1..175}; do [[ -f $D/report.txt ]] && break; sleep 1; (( i > 20 )) && ! pgrep -f "$APP" >/dev/null && break; done
  cat $D/report.txt 2>/dev/null || { echo "WRONG $stage did not reach its end"; cat $D/progress.txt; grep -A6 Exception $D/player.log | head -20; pkill -f "$APP"; }
  echo "PICTURES $D"
done
