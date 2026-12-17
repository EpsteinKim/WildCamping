#!/bin/zsh
# Plays ShallowsPlay.cs (plants) or HoldingPlay.cs (the fish one sees) in the built game, hidden. Tools/check_shallows.sh [shallows|holding], after a build at Builds/WildCamping.app (APP=<name> for another one). Pictures and report: a new folder Logs/shallows/run-NN.
cd "${0:a:h}/.."
n=1; while [[ -e Logs/shallows/run-${(l:2::0:)n} ]]; do (( n++ )); done
D=$PWD/Logs/shallows/run-${(l:2::0:)n}; mkdir -p $D
app=$PWD/Builds/${APP:-WildCamping}.app
# Both turns taken means that somebody is measuring.
while [[ -e /tmp/wildcamping-unity-1 && -e /tmp/wildcamping-unity-2 ]]; do sleep 2; done
open -g -j -n -a $app --args -${1:-shallows}check $D -logFile $D/player.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720
sleep 5
for i in {1..175}; do pgrep -f $app >/dev/null || break; sleep 1; done
pgrep -f $app >/dev/null && { echo "STOPPED after three minutes"; pkill -f $app; }
cat $D/report.txt; echo "PICTURES $D"
