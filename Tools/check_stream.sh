#!/bin/zsh
# Pictures of the stream and the fall and what they cost, hidden. Report and pictures: a new folder Logs/stream/run-NN each time, named at the end.
# -s skips the build, -a builds only the stream anew in the saved scene; without either the player is built from the saved scene.
# A further argument limits the pictures by number, e.g. 05,07 or gpu: at most about 18 in one run.
cd "${0:a:h}/.."
if [[ $1 == -s ]]; then shift; elif [[ $1 == -a ]]; then shift; Tools/unity.sh StreamBuilder.Again 'STREAM PLAYER BUILT' || exit 1; else Tools/unity.sh StreamBuilder.BuildCheck 'STREAM PLAYER BUILT' || exit 1; fi
n=1; while [[ -e Logs/stream/run-${(l:2::0:)n} ]]; do (( n++ )); done
D=$PWD/Logs/stream/run-${(l:2::0:)n}; source Tools/outside.sh
if [[ $1 == gpu ]]; then
  # Other checkouts rendering at the same time spoil the numbers, so hold both Unity turns, as bench.sh does.
  for n in 1 2; do
    lock=/tmp/wildcamping-unity-$n
    until mkdir $lock 2>/dev/null; do sleep 2; done
    echo $$ > $lock/pid
  done
  trap 'rm -rf /tmp/wildcamping-unity-1 /tmp/wildcamping-unity-2' EXIT INT TERM
fi
# Both turns taken means that somebody is measuring; and nobody can measure while this runs, so it ends after two and a half minutes at the latest.
while [[ $1 != gpu ]] && cmp -s /tmp/wildcamping-unity-1/pid /tmp/wildcamping-unity-2/pid; do sleep 2; done
open -g -j -n -a "$PWD/Builds/StreamCheck.app" --args -ApplePersistenceIgnoreState YES -streamcheck $D $1 -logFile $PWD/Logs/stream-player.log -screen-fullscreen 0 -screen-width 320 -screen-height 180
for i in {1..150}; do [[ -f $D/stream.txt ]] && break; sleep 1; (( i > 20 )) && ! pgrep -f "$PWD/Builds/StreamCheck.app" >/dev/null && break; done
cat $D/stream.txt || { tail -30 Logs/stream-player.log; pkill -f "$PWD/Builds/StreamCheck.app"; exit 1 }
echo "PICTURES $D"
