#!/bin/zsh
# Build the Mac player and measure it at 1440p, hidden behind other windows. -s skips the build; further arguments go to the player:
#   -hour 23, -views wood,meadow, -try SSAO,no:Forest,HDShadowSettings.maxShadowDistance=400 (see Bench.cs).
# APP=Builds/Other.app measures another build. APP=Builds/Before.app,Builds/After.app ROUNDS=3 alternates them without giving up the turn,
# into Logs/bench/<round>-<app>.
cd "${0:a:h}"
if [[ $1 != -s ]]; then
  Tools/unity.sh Builder.Mac 'PLAYER BUILT' || exit 1
fi
[[ $1 == -s ]] && shift
# Other checkouts rendering at the same time spoil the numbers, so hold both Unity turns while measuring.
source Tools/turn.sh; queue
for n in 1 2; do
  lock=/tmp/wildcamping-unity-$n
  until mkdir $lock 2>/dev/null; do kill -0 "$(cat $lock/pid 2>/dev/null || echo $$)" 2>/dev/null || rm -rf $lock; sleep 2; done
  echo $$ > $lock/pid
done
served
trap 'rm -rf /tmp/wildcamping-unity-1 /tmp/wildcamping-unity-2' EXIT
trap 'exit 1' INT TERM
# Test players of other checkouts do not take turns; wait for them, and say so when one starts in the middle.
others() { ps -axo command | grep -E '^/[^ ]*/Builds/[^ ]*app/Contents/MacOS/' | grep -qv "^$PWD/Builds/" }
# Only test games under worktrees/ are waited for, and one older than five minutes hangs: end it. The user's own game (Builds/Play) is left alone.
while ps -axo pid,etime,command | grep -E '^ *[0-9]+ +[^ ]+ /[^ ]*/worktrees/[^ ]*/Builds/[^ ]*app/Contents/MacOS/' | grep -v " $PWD/Builds/" > /tmp/wildcamping-others; do
  while read -r pid age _; do [[ $age == *:*:* || ${age%%:*} -ge 5 ]] && { echo "ENDED a test game that hung for $age ($pid)"; kill $pid; }; done < /tmp/wildcamping-others
  sleep 2
done
# Only now, or a waiting run would take the folder away from the one that is measuring.
mkdir -p Logs/old; [[ -d Logs/bench ]] && mv Logs/bench Logs/old/bench-$(date +%m%d-%H%M%S); mkdir -p Logs/bench
measure() {
app=$PWD/$1; B=$PWD/$2; shift 2; mkdir -p $B; crowd=
open -g -j -n -a $app --args -ApplePersistenceIgnoreState YES -bench $B -logFile $PWD/Logs/player.log -screen-fullscreen 0 -screen-width 640 -screen-height 360 "$@"
# How busy the GPU really is. Unity's gpu ms runs from the first work of a frame to the last, waiting included: on 2026-12-17 it doubled while the load stayed the same.
( while [[ ! -f $B/bench.txt ]]; do [[ -s $B/now.txt ]] && echo "$(<$B/now.txt) $(ioreg -r -d 1 -w 0 -c IOAccelerator | grep -o 'Device Utilization %"=[0-9]*' | cut -d= -f2)" >> $B/load.txt; sleep 0.5; done ) & load=$!
sleep 2
for i in {1..1200}; do [[ -f $B/bench.txt ]] && break; pgrep -f "$app" >/dev/null || break; others && crowd=1; sleep 1; done
[[ -n $crowd ]] && echo "DISTURBED: another game was running"
for i in {1..30}; do pgrep -f "$app" >/dev/null || break; sleep 0.5; done
kill $load 2>/dev/null; cp Logs/player.log $B/
[[ -f $B/load.txt ]] && awk '$2 != "" {if (seen[$1]++ > 1) {n[$1]++; t[$1] += $2}} END {for (v in n) printf "%-9s GPU busy %.0f %%, %.1f ms of each 16.7\n", v, t[v]/n[v], t[v]/n[v]*0.167}' $B/load.txt
cat $B/bench.txt || { echo 'NO RESULT'; tail -20 Logs/player.log; pkill -f "$app"; exit 1 }
}
apps=(${(s:,:)${APP:-Builds/WildCamping.app}})
if (( $#apps == 1 )); then measure $apps[1] Logs/bench "$@"; exit; fi
for r in {1..${ROUNDS:-2}}; do for a in $apps; do echo "== $r ${a:t:r}"; measure $a Logs/bench/$r-${a:t:r} "$@"; done; done
