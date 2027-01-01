#!/bin/zsh
(( $(df -g /System/Volumes/Data | awk 'END{print $4}') < 20 )) && { echo "DISK NEARLY FULL: under 20 GB free, not starting Unity"; exit 1; }
# Tools/unity.sh <Class.Method> <success text>: runs an editor method hidden in this checkout. One at a time across all worktrees: 24 GB of memory swaps with two (2026-12-22). UNITY_TURNS="1 2" allows two again. Waiting and running times go to /tmp/wildcamping-times.log.
cd "${0:a:h}/.."; mkdir -p Logs
# The main session can hold one checkout: an agent in a long turn sees no messages, but it does read what Unity said.
hold=/Users/epstein/Desktop/Games/WildCamping/Logs/holds/${PWD:t}
[[ -s $hold ]] && { cat $hold; exit 1; }
main=$(git worktree list --porcelain | head -1 | cut -d' ' -f2-)
# A fresh worktree clones the imported library instead of importing for minutes.
[[ -d Library || $main == $PWD ]] || cp -Rc "$main/Library" Library
[[ $1 == (*Build|TestRun.All|Builder.*) ]] || TURN_AHEAD=${TURN_AHEAD:-420}
source Tools/turn.sh; asked=$EPOCHSECONDS; queue
while :; do
  Tools/playing.sh && { sleep 10; continue; } # never slow down the user's own game
  for n in ${=UNITY_TURNS:-1}; do
    lock=/tmp/wildcamping-unity-$n
    if mkdir $lock 2>/dev/null; then echo $$ > $lock/pid; break 2; fi
    kill -0 "$(cat $lock/pid 2>/dev/null || echo 0)" 2>/dev/null || { sleep 1; kill -0 "$(cat $lock/pid 2>/dev/null || echo 99999999)" 2>/dev/null || rm -rf $lock; }
  done
  sleep 3
done
served; began=$EPOCHSECONDS
trap "rm -rf $lock" EXIT INT TERM
log=$PWD/Logs/$1.log; rm -f $log
# A Unity that was killed leaves its lock file, and the next one here ends within a second without a word (fish-art, 2026-12-25).
[[ -e Temp/UnityLockfile ]] && ! pgrep -if "projectpath $PWD( |\$)" >/dev/null && mv -f Temp/UnityLockfile Logs/UnityLockfile.old
# An editor script that renders in a loop can eat all memory; stop it before the Mac starts swapping. One that never ends blocks everybody's queue (8 minutes, 2026-12-24):
# of 1985 runs none but a build took over 245 s. UNITY_LIMIT=<seconds> for one that really needs longer.
[[ $1 == (*Build|TestRun.*|Builder.*) ]] && limit=${UNITY_LIMIT:-1200} || limit=${UNITY_LIMIT:-300}
( while sleep 5; do
    for p in $(pgrep -f "Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath $PWD -execute"); do
      mb=$(top -l 1 -pid $p -stats mem | tail -1 | sed -E 's/([0-9]+)G.*/\1 1024/;s/([0-9]+)M.*/\1 1/' | awk '{print $1*$2}')
      (( ${mb:-0} > 12000 )) && { echo "STOPPED: Unity used ${mb} MB. Render fewer frames per run."; kill $p; }
      (( EPOCHSECONDS - began > limit )) && { echo "STOPPED: over $limit s. A loop that does not end? Split it, or set UNITY_LIMIT."; kill $p; sleep 10; kill -9 $p 2>/dev/null; pkill -P $$ -x open; } # half dead it kept `open -W` waiting, and everybody's queue with it (6 minutes, 2026-12-25)
    done
  done ) & guard=$!
trap "kill $guard 2>/dev/null; rm -rf $lock" EXIT INT TERM
# Awake only while it runs: the Mac slept in the middle of a run, three times 15 minutes lost (arms, 2027-01-01).
caffeinate -s open -g -j -n -W -a /Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app --args -batchmode -quit -projectPath "$PWD" -executeMethod $1 -logFile $log
echo "$(date +%m-%d\ %H:%M) $1 waited $(( began - asked )) s, ran $(( EPOCHSECONDS - began )) s, turns ${UNITY_TURNS:-1}, ${PWD:t}" >> /tmp/wildcamping-times.log
[[ -s $log ]] || echo "NO LOG: Unity ended before it began. Is another one open on $PWD?"
grep -E "error CS|Exception:|$2" $log | sort -u | head -30
grep -q "$2" $log
