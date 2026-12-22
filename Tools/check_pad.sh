#!/bin/zsh
# Plays with a made-up pad only, hidden: title, walk, look, run, pause menu, settings, controls page, cast and reel, rumble reaching the motors and stopping on pause.
# APP=<full path of a built game> plays that one. Build first: Tools/unity.sh PadCheck.Build 'PAD PLAYER BUILT'. Pictures and report: a new folder Logs/pad/play-NN each time.
cd "${0:a:h}/.."
APP=${APP:-$PWD/Builds/PadCheck.app}
n=1; while [[ -e Logs/pad/play-${(l:2::0:)n} ]]; do (( n++ )); done
D=$PWD/Logs/pad/play-${(l:2::0:)n}; source Tools/outside.sh
while cmp -s /tmp/wildcamping-unity-1/pid /tmp/wildcamping-unity-2/pid; do sleep 2; done
open -g -j -n -a "$APP" --args -ApplePersistenceIgnoreState YES -padcheck $D -logFile $D/player.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720
for i in {1..160}; do grep -q "^done" $D/report.txt 2>/dev/null && break; sleep 1; (( i > 20 )) && ! pgrep -f "$APP" >/dev/null && break; done
cat $D/report.txt 2>/dev/null || { grep -A6 Exception $D/player.log | head -20; pkill -f "$APP"; }
echo "PICTURES $D"
