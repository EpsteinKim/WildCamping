#!/bin/zsh
# Plays the tarn beyond the summit in the built game, hidden: Tools/check_tarn.sh <names>, after Tools/unity.sh Builder.Mac 'PLAYER BUILT'.
# <names>, parted by commas: walk, fish, signs, gpu, or numbers of pictures (see TarnPlay.cs). One of the four at a time: a run must stay under four minutes.
# Report and pictures go into a new folder Logs/tarn/run-NN each time, named at the end. APP=Trial plays Builds/Trial.app instead.
cd "${0:a:h}/.."; app="$PWD/Builds/${APP:-WildCamping}.app"
n=1; while [[ -e Logs/tarn/run-${(l:2::0:)n} ]]; do (( n++ )); done
D=$PWD/Logs/tarn/run-${(l:2::0:)n}; source Tools/outside.sh
# One run holding both turns is measuring.
while cmp -s /tmp/wildcamping-unity-1/pid /tmp/wildcamping-unity-2/pid; do sleep 2; done
open -g -j -n -a "$app" --args -ApplePersistenceIgnoreState YES -tarncheck $D $1 -logFile $D/player.log -screen-fullscreen 0 -screen-width 320 -screen-height 180
for i in {1..235}; do [[ -f $D/tarn.txt ]] && break; sleep 1; (( i > 20 )) && ! pgrep -f -- "-tarncheck $D" >/dev/null && break; done
[[ -f $D/tarn.txt ]] && cat $D/tarn.txt || { echo 'NO RESULT'; pkill -f -- "-tarncheck $D"; }
grep -E 'Exception' -A4 $D/player.log | head -20
echo "PICTURES $D"
[[ -f $D/tarn.txt ]] && ! grep -q WRONG $D/tarn.txt
