#!/bin/zsh
# Build the Mac player and measure it at 1440p, hidden behind other windows. -s skips the build; further arguments go to the player:
#   -hour 23, -views wood,meadow, -try SSAO,no:Forest,HDShadowSettings.maxShadowDistance=400 (see Bench.cs).
# APP=Builds/Other.app measures another build, to alternate before and after.
cd "${0:a:h}"; B=$PWD/Logs/bench; rm -rf $B; mkdir -p $B
app=$PWD/${APP:-Builds/WildCamping.app}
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
trap 'rm -rf /tmp/wildcamping-unity-1 /tmp/wildcamping-unity-2' EXIT
trap 'exit 1' INT TERM
# Test players of other checkouts do not take turns; wait for them, and say so when one starts in the middle.
others() { ps -axo command | grep -E '^/[^ ]*/Builds/[^ ]*app/Contents/MacOS/' | grep -qv "^$PWD/Builds/" }
# Only test games under worktrees/ are waited for, and one older than five minutes hangs: end it. The user's own game (Builds/Play) is left alone.
while ps -axo pid,etime,command | grep -E '^ *[0-9]+ +[^ ]+ /[^ ]*/worktrees/[^ ]*/Builds/[^ ]*app/Contents/MacOS/' | grep -v " $PWD/Builds/" > /tmp/wildcamping-others; do
  while read -r pid age _; do [[ $age == *:*:* || ${age%%:*} -ge 5 ]] && { echo "ENDED a test game that hung for $age ($pid)"; kill $pid; }; done < /tmp/wildcamping-others
  sleep 2
done
open -g -j -n -a $app --args -bench $B -logFile $PWD/Logs/player.log -screen-fullscreen 0 -screen-width 640 -screen-height 360 "$@"
sleep 2
for i in {1..1200}; do [[ -f $B/bench.txt ]] && break; pgrep -f "$app" >/dev/null || break; others && crowd=1; sleep 1; done
[[ -n $crowd ]] && echo "DISTURBED: another game was running"
for i in {1..30}; do pgrep -f "$app" >/dev/null || break; sleep 0.5; done
cat $B/bench.txt || { echo 'NO RESULT'; tail -20 Logs/player.log; pkill -f "$app"; exit 1 }
