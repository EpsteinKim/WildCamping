#!/bin/zsh
# Pictures of the stream and the fall and what they cost, hidden. Report and pictures: a new folder Logs/stream/run-NN each time, named at the end.
# -s skips the build, -a builds only the stream anew in the saved scene; without either the player is built from the saved scene.
# Further arguments limit the pictures by number, e.g. 05,07 or gpu.
cd "${0:a:h}/.."
if [[ $1 == -s ]]; then shift; elif [[ $1 == -a ]]; then shift; Tools/unity.sh StreamBuilder.Again 'STREAM PLAYER BUILT' || exit 1; else Tools/unity.sh StreamBuilder.BuildCheck 'STREAM PLAYER BUILT' || exit 1; fi
n=1; while [[ -e Logs/stream/run-${(l:2::0:)n} ]]; do (( n++ )); done
D=$PWD/Logs/stream/run-${(l:2::0:)n}; mkdir -p $D
open -g -j -n -a "$PWD/Builds/StreamCheck.app" --args -streamcheck $D $1 -logFile $PWD/Logs/stream-player.log -screen-fullscreen 0 -screen-width 320 -screen-height 180
for i in {1..500}; do [[ -f $D/stream.txt ]] && break; sleep 1; (( i > 20 )) && ! pgrep -f "$PWD/Builds/StreamCheck.app" >/dev/null && break; done
cat $D/stream.txt || { tail -30 Logs/stream-player.log; pkill -f "$PWD/Builds/StreamCheck.app"; exit 1 }
echo "PICTURES $D"
