#!/bin/zsh
# Build the Mac player and measure it at 1440p, hidden behind other windows. -s skips the build; further arguments go to the player.
cd "${0:a:h}"; B=$PWD/Logs/bench; rm -rf $B; mkdir -p $B
if [[ $1 != -s ]]; then
  Tools/unity.sh Builder.Mac 'PLAYER BUILT' || exit 1
fi
[[ $1 == -s ]] && shift
# Other checkouts rendering at the same time spoil the numbers, so hold both Unity turns while measuring.
for n in 1 2; do
  lock=/tmp/wildcamping-unity-$n
  until mkdir $lock 2>/dev/null; do kill -0 "$(cat $lock/pid 2>/dev/null || echo $$)" 2>/dev/null || rm -rf $lock; sleep 2; done
  echo $$ > $lock/pid
done
# Test players of other checkouts do not take turns; wait for them, and say so when one starts in the middle.
while pgrep -f 'worktrees/.*/Builds/.*app/Contents/MacOS' >/dev/null; do sleep 2; done
trap 'rm -rf /tmp/wildcamping-unity-1 /tmp/wildcamping-unity-2' EXIT INT TERM
open -g -j -n -a "$PWD/Builds/WildCamping.app" --args -bench $B -logFile $PWD/Logs/player.log -screen-fullscreen 0 -screen-width 640 -screen-height 360 "$@"
for i in {1..330}; do [[ -f $B/bench.txt ]] && break; pgrep -f "worktrees/.*/Builds/.*app/Contents/MacOS" >/dev/null && crowd=1; sleep 1; done
[[ -n $crowd ]] && echo "DISTURBED: another game was running"
while pgrep -f "$PWD/Builds/WildCamping.app" >/dev/null; do sleep 0.5; done
cat $B/bench.txt || { echo 'NO RESULT'; tail -20 Logs/player.log; pkill -f "$PWD/Builds/WildCamping.app"; exit 1 }
