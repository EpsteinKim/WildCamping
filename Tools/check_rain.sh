#!/bin/zsh
# Builds a player with the rain in it and takes pictures of every weather, hidden. Report and pictures: Logs/rain. -s skips the build; further arguments limit the pictures by number, e.g. 05,07.
cd "${0:a:h}/.."; D=$PWD/Logs/rain; source Tools/outside.sh; rm -f $D/rain.txt
if [[ $1 == -s ]]; then shift; else Tools/unity.sh RainBuilder.BuildCheck 'RAIN PLAYER BUILT' || exit 1; fi
open -g -j -n -a "$PWD/Builds/RainCheck.app" --args -ApplePersistenceIgnoreState YES -raincheck $D $1 -logFile $PWD/Logs/rain-player.log -screen-fullscreen 0 -screen-width 320 -screen-height 180
for i in {1..500}; do [[ -f $D/rain.txt ]] && break; sleep 1; (( i > 20 )) && ! pgrep -f "$PWD/Builds/RainCheck.app" >/dev/null && break; done
cat $D/rain.txt || { tail -30 Logs/rain-player.log; pkill -f "$PWD/Builds/RainCheck.app"; exit 1 }
