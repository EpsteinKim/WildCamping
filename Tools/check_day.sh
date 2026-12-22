#!/bin/zsh
# Builds a player with the day in it and lets it run through one, hidden. Report and pictures: Logs/day. -s skips the build.
cd "${0:a:h}/.."; D=$PWD/Logs/day; rm -rf $D; source Tools/outside.sh
[[ $1 == -s ]] || Tools/unity.sh DayBuilder.BuildCheck 'DAY PLAYER BUILT' || exit 1
open -g -j -n -a "$PWD/Builds/DayCheck.app" --args -ApplePersistenceIgnoreState YES -daycheck $D -logFile $PWD/Logs/day-player.log -screen-fullscreen 0 -screen-width 320 -screen-height 180
for i in {1..300}; do [[ -f $D/day.txt ]] && break; sleep 1; (( i > 20 )) && ! pgrep -f "$PWD/Builds/DayCheck.app" >/dev/null && break; done
cat $D/day.txt || { tail -30 Logs/day-player.log; pkill -f "$PWD/Builds/DayCheck.app"; exit 1 }
