#!/bin/zsh
# Build the Mac player and measure it at 1440p, hidden behind other windows. -s skips the build; further arguments go to the player.
cd "${0:a:h}"; B=$PWD/Logs/bench; rm -rf $B; mkdir -p $B
if [[ $1 != -s ]]; then
  open -g -j -n -W -a /Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app --args -batchmode -quit -projectPath "$PWD" -executeMethod Builder.Mac -logFile $PWD/Logs/player-build.log
  grep -E 'error CS|Shader error|PLAYER ' Logs/player-build.log | sort -u | head; grep -q 'PLAYER BUILT' Logs/player-build.log || exit 1
fi
[[ $1 == -s ]] && shift
open -g -j -n -a "$PWD/Builds/WildCamping.app" --args -bench $B -logFile $PWD/Logs/player.log -screen-fullscreen 0 -screen-width 640 -screen-height 360 "$@"
for i in {1..330}; do [[ -f $B/bench.txt ]] && break; sleep 1; done
while pgrep -f "$PWD/Builds/WildCamping.app" >/dev/null; do sleep 0.5; done
cat $B/bench.txt || { echo 'NO RESULT'; tail -20 Logs/player.log; pkill -f "$PWD/Builds/WildCamping.app"; exit 1 }
